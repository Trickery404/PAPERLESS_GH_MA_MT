using System.Net.Http.Headers; 
using System.Xml.Linq;

namespace Paperless.ImportWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private string _inputPath;
    private string _processedPath;
    private string _apiUrl;

    public Worker(ILogger<Worker> logger, HttpClient httpClient, IConfiguration config)
    {
        _logger = logger;
        _httpClient = httpClient;
        _config = config;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _inputPath = _config["Import:InputPath"] ?? "/data/in";
        _processedPath = _config["Import:ProcessedPath"] ?? "/data/processed";
        _apiUrl = _config["Import:ApiUrl"] ?? "http://rest-api:8081/api/Documents";

        Directory.CreateDirectory(_inputPath);
        Directory.CreateDirectory(_processedPath);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var xmlFiles = Directory.GetFiles(_inputPath, "*.xml");
                foreach (var xmlFile in xmlFiles)
                {
                    await ProcessFile(xmlFile);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Scan-Vorgang.");
            }
            
            await Task.Delay(10000, stoppingToken);
        }
    }

    private async Task ProcessFile(string xmlFile)
    {
        try
        {
            var doc = XDocument.Load(xmlFile);
            var rootName = doc.Root?.Name.LocalName;

            // --- FALL A: PDF IMPORT ---
            if (rootName == "DocumentImport")
            {
                _logger.LogInformation("Verarbeite PDF-Import XML: {File}", Path.GetFileName(xmlFile));
                var root = doc.Root;
                
                string? filename = root?.Element("Filename")?.Value;
                string? title = root?.Element("Title")?.Value ?? Path.GetFileNameWithoutExtension(filename);

                if (string.IsNullOrEmpty(filename)) throw new Exception("Dateiname fehlt im XML.");

                string pdfPath = Path.Combine(Path.GetDirectoryName(xmlFile)!, filename);
                if (!File.Exists(pdfPath))
                {
                    _logger.LogWarning("PDF nicht gefunden: {PdfPath}", pdfPath);
                    return;
                }

                using var form = new MultipartFormDataContent();
                using var fileStream = File.OpenRead(pdfPath);
                
                var streamContent = new StreamContent(fileStream);
                streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
                form.Add(streamContent, "File", filename);

                if (!string.IsNullOrEmpty(title)) form.Add(new StringContent(title), "Title");

                var response = await _httpClient.PostAsync(_apiUrl, form);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Import erfolgreich: {Title}", title);
                    MoveToProcessed(xmlFile);
                    MoveToProcessed(pdfPath);
                }
                else
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("API Upload fehlgeschlagen: {Status} - Antwort: {Error}", response.StatusCode, errorBody);
                }
            }
            // --- FALL B: STATISTIK IMPORT ---
            else if (rootName == "AccessLogs")
            {
                _logger.LogInformation("Verarbeite Access-Logs: {File}", Path.GetFileName(xmlFile));
                var entries = doc.Descendants("Entry");
                foreach (var entry in entries)
                {
                    string? docId = entry.Element("DocumentId")?.Value;
                    string? countStr = entry.Element("Count")?.Value;

                    if (!string.IsNullOrEmpty(docId) && int.TryParse(countStr, out int addCount))
                    {
                        await UpdateDocumentAccessCount(docId, addCount);
                    }
                }
                MoveToProcessed(xmlFile);
            }
            // --- FALL C: UNBEKANNT ---
            else
            {
                _logger.LogWarning("Unbekanntes XML Format in {File}. Root-Element war: {Root}", xmlFile, rootName);
                // Optional: Datei verschieben nach "error" Ordner, damit sie nicht ewig verarbeitet wird
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Verarbeiten von {File}", xmlFile);
        }
    }

    private void MoveToProcessed(string filePath)
    {
        try 
        {
            string fileName = Path.GetFileName(filePath);
            string destPath = Path.Combine(_processedPath, fileName);
            if(File.Exists(destPath)) File.Delete(destPath);
            File.Move(filePath, destPath);
        }
        catch(Exception ex)
        {
            _logger.LogError("Konnte Datei nicht verschieben: {Path}", filePath);
        }
    }

    private async Task UpdateDocumentAccessCount(string docId, int addCount)
    {
        try 
        {
            // 1. GET Current
            var getUrl = $"{_apiUrl}/{docId}";
            var getResponse = await _httpClient.GetAsync(getUrl);
            
            if(!getResponse.IsSuccessStatusCode) return;

            var jsonString = await getResponse.Content.ReadAsStringAsync();
            using var jsonDoc = System.Text.Json.JsonDocument.Parse(jsonString);
            
            int currentCount = 0;
            // Case-Insensitive Property Check
            if(jsonDoc.RootElement.TryGetProperty("accessCount", out var countProp) || 
               jsonDoc.RootElement.TryGetProperty("AccessCount", out countProp))
            {
                currentCount = countProp.GetInt32();
            }

            // 2. PATCH New
            int newCount = currentCount + addCount;
            var updateDto = new { AccessCount = newCount };
            var content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(updateDto), 
                System.Text.Encoding.UTF8, 
                "application/json");

            await _httpClient.PatchAsync(getUrl, content);
            _logger.LogInformation("Updated Doc {Id}: AccessCount {Old} -> {New}", docId, currentCount, newCount);
        }
        catch(Exception ex)
        {
            _logger.LogError("Fehler bei UpdateDocumentAccessCount: {Msg}", ex.Message);
        }
    }
}