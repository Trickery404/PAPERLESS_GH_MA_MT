using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Minio;
using Minio.DataModel.Args;
using System.Diagnostics;
using Microsoft.Extensions.Hosting; // Wichtig für BackgroundService
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace Paperless.Worker;

public class OcrWorker : BackgroundService
{
    private readonly ILogger<OcrWorker> _logger;
    private readonly IConfiguration _config;
    private readonly IMinioClient _minioClient;
    private IConnection _connection;
    private IChannel _channel;
    private readonly ElasticSearchService _elasticService;

    public OcrWorker(ILogger<OcrWorker> logger, IConfiguration config, ElasticSearchService elasticService)
    {
        _logger = logger;
        _config = config;

        // MinIO Init
        _minioClient = new MinioClient()
            .WithEndpoint(_config["MinIO:Endpoint"])
            .WithCredentials(_config["MinIO:AccessKey"], _config["MinIO:SecretKey"])
            .Build();
        _elasticService = elasticService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _config["RabbitMQ:Host"],
            UserName = _config["RabbitMQ:Username"],
            Password = _config["RabbitMQ:Password"]
        };

        // Retry logic für RabbitMQ Connection beim Start
        while (_connection == null && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                _connection = await factory.CreateConnectionAsync();
                _channel = await _connection.CreateChannelAsync();
                
                // Sicherstellen, dass Queue existiert
                await _channel.QueueDeclareAsync(
                    queue: _config["RabbitMQ:Queue"], 
                    durable: true, 
                    exclusive: false, 
                    autoDelete: false);
                
                _logger.LogInformation("Verbindung zu RabbitMQ hergestellt.");
            }
            catch
            {
                _logger.LogWarning("Warte auf RabbitMQ...");
                await Task.Delay(3000, stoppingToken);
            }
        }

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            _logger.LogInformation("Nachricht empfangen: {Message}", message);

            try
            {
                var docInfo = JsonSerializer.Deserialize<JsonElement>(message);
                string docId = docInfo.GetProperty("DocumentId").GetString();

                // 1. Datei aus MinIO holen
                string objectName = $"{docId}.pdf";
                string tempFilePath = Path.GetTempFileName() + ".pdf";
                string bucketName = _config["MinIO:BucketName"];

                var getObjectArgs = new GetObjectArgs()
                    .WithBucket(bucketName)
                    .WithObject(objectName)
                    .WithFile(tempFilePath);

                await _minioClient.GetObjectAsync(getObjectArgs);
                _logger.LogInformation("PDF aus MinIO geladen: {Path}", tempFilePath);

                // 2. OCR Ausführen
                string textResult = RunTesseract(tempFilePath);

                using (var httpClient = new HttpClient())
                {
                    var updateUrl = $"http://rest-api:8081/api/Documents/{docId}";
                    var content = new StringContent(
                        JsonSerializer.Serialize(new { Content = textResult }), 
                        Encoding.UTF8, 
                        "application/json");
    
                    var response = await httpClient.PatchAsync(updateUrl, content);
                    if (!response.IsSuccessStatusCode) 
                        _logger.LogError("Konnte OCR Ergebnis nicht an API senden: {Code}", response.StatusCode);
                }
                
                // 3. Log Output
                _logger.LogInformation("OCR Ergebnis für {DocId}: {Result}", docId, textResult.Substring(0, Math.Min(100, textResult.Length)) + "...");

                try
                {
                    _logger.LogInformation("Indexiere Dokument in ElasticSearch...");
                    await _elasticService.IndexDocumentAsync(new SearchIndexDto
                    {
                        Id = Guid.Parse(docId),
                        Title = docInfo.GetProperty("Title").GetString() ?? "Unbekannt", // Titel müsste in der RabbitMQ Message sein!
                        Content = textResult,
                        Tags = new List<string>()
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fehler beim Indexieren.");
                }

                // 4. Leite an Gemini weiter
                _logger.LogInformation("Leite Dokument an GenAI Worker weiter...");

                // Wir nutzen denselben Channel und dieselbe Connection, das ist effizient
                var aiQueueName = "documents.to_process_ai";

                // Queue sicherstellen
                await _channel.QueueDeclareAsync(queue: aiQueueName, durable: true, exclusive: false, autoDelete: false);

                var aiMessage = JsonSerializer.Serialize(new { DocumentId = docId });
                var aiBody = Encoding.UTF8.GetBytes(aiMessage);

                var props = new BasicProperties { DeliveryMode = DeliveryModes.Persistent };

                await _channel.BasicPublishAsync(
                    exchange: "", // Default Exchange
                    routingKey: aiQueueName, // Direkt in die Queue
                    mandatory: false, 
                    basicProperties: props, 
                    body: aiBody
                );

                if (File.Exists(tempFilePath)) File.Delete(tempFilePath);

                await _channel.BasicAckAsync(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler bei OCR Verarbeitung.");
                await _channel.BasicNackAsync(ea.DeliveryTag, false, false);
            }
        };

        await _channel.BasicConsumeAsync(queue: _config["RabbitMQ:Queue"], autoAck: false, consumer: consumer);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private string RunTesseract(string inputPath)
    {
        string tempImagePath = inputPath + ".tif";
        string outputPath = inputPath + "_ocr"; // Tesseract hängt selbst .txt an
        
        try 
        {
            _logger.LogInformation("Konvertiere PDF in Bild...");

            // SCHRITT 1: PDF zu TIFF mit Ghostscript (gs)
            // -dNOPAUSE -dBATCH: Keine Interaktion
            // -sDEVICE=tiffg4: Schwarz-Weiß TIFF (gut für Text)
            // -r300: 300 DPI Auflösung (wichtig für OCR Qualität)
            var gsStartInfo = new ProcessStartInfo
            {
                FileName = "gs",
                Arguments = $"-dNOPAUSE -r300 -sDEVICE=tiffg4 -sOutputFile={tempImagePath} -dBATCH {inputPath}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (var gsProcess = Process.Start(gsStartInfo))
            {
                gsProcess.WaitForExit();
                if (gsProcess.ExitCode != 0)
                {
                    string error = gsProcess.StandardError.ReadToEnd();
                    _logger.LogError("Ghostscript Fehler: {Error}", error);
                    return "Conversion Failed";
                }
            }

            // SCHRITT 2: Tesseract auf das Bild anwenden
            _logger.LogInformation("Starte OCR auf Bild...");
            
            var tessStartInfo = new ProcessStartInfo
            {
                FileName = "tesseract",
                Arguments = $"{tempImagePath} {outputPath} -l eng",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (var tessProcess = Process.Start(tessStartInfo))
            {
                tessProcess.WaitForExit();
                if (tessProcess.ExitCode == 0)
                {
                    string resultFile = outputPath + ".txt";
                    if (File.Exists(resultFile))
                    {
                        return File.ReadAllText(resultFile);
                    }
                }
                else 
                {
                    string error = tessProcess.StandardError.ReadToEnd();
                    _logger.LogError("Tesseract Fehler: {Error}", error);
                }
            }
        }
        catch(Exception ex)
        {
             _logger.LogError(ex, "Konnte OCR Prozess nicht ausführen.");
        }
        finally
        {
            // Aufräumen
            if (File.Exists(tempImagePath)) File.Delete(tempImagePath);
            if (File.Exists(outputPath + ".txt")) File.Delete(outputPath + ".txt");
        }
        
        return "OCR Failed or Empty";
    }
}