using System.Net.Http.Headers; // <--- WICHTIG: Neu hinzufügen
using System.Xml.Linq;

namespace Paperless.ImportWorker;

public class Worker : BackgroundService
{
    // ... (Konstruktor und ExecuteAsync bleiben gleich) ...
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
        _logger.LogInformation("Verarbeite XML: {File}", Path.GetFileName(xmlFile));

        try
        {
            // 1. XML Parsen
            var doc = XDocument.Load(xmlFile);
            var root = doc.Element("DocumentImport");
            if (root == null) throw new Exception("Ungültiges XML Format (Root fehlt).");

            string? filename = root.Element("Filename")?.Value;
            string? title = root.Element("Title")?.Value ?? Path.GetFileNameWithoutExtension(filename);

            if (string.IsNullOrEmpty(filename)) throw new Exception("Dateiname fehlt im XML.");

            // 2. Das dazugehörige PDF finden
            string pdfPath = Path.Combine(Path.GetDirectoryName(xmlFile)!, filename);
            if (!File.Exists(pdfPath))
            {
                _logger.LogWarning("PDF nicht gefunden: {PdfPath}", pdfPath);
                return;
            }

            // 3. Upload an API
            using var form = new MultipartFormDataContent();
            using var fileStream = File.OpenRead(pdfPath);
            
            // --- FIX: Content-Type explizit setzen ---
            var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(streamContent, "File", filename);
            // -----------------------------------------

            if (!string.IsNullOrEmpty(title))
            {
                form.Add(new StringContent(title), "Title");
            }

            var response = await _httpClient.PostAsync(_apiUrl, form);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Import erfolgreich: {Title}", title);
                MoveToProcessed(xmlFile);
                MoveToProcessed(pdfPath);
            }
            else
            {
                // --- FIX: Fehlergrund auslesen ---
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogError("API Upload fehlgeschlagen: {Status} - Antwort: {Error}", response.StatusCode, errorBody);
                // ---------------------------------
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
}