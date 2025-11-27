using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
// NEU: Das Google SDK Namespace
using Google.GenAI;
using Google.GenAI.Types;
using System.Threading.Tasks;

namespace Paperless.GenAIWorker;

public class GeminiWorker : BackgroundService
{
    private readonly ILogger<GeminiWorker> _logger;
    private readonly IConfiguration _config;
    private readonly HttpClient _httpClient; // Nur noch für Kommunikation mit DEINER API
    private IConnection _connection;
    private IChannel _channel;

    private const string QueueName = "documents.to_process_ai";

    public GeminiWorker(ILogger<GeminiWorker> logger, IConfiguration config, HttpClient httpClient)
    {
        _logger = logger;
        _config = config;
        _httpClient = httpClient;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _config["RabbitMQ:Host"],
            UserName = _config["RabbitMQ:Username"],
            Password = _config["RabbitMQ:Password"]
        };

        while (_connection == null && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                _connection = await factory.CreateConnectionAsync();
                _channel = await _connection.CreateChannelAsync();
                await _channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false, autoDelete: false);
                _logger.LogInformation("GenAI Worker mit RabbitMQ verbunden.");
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
            
            try
            {
                var docInfo = JsonSerializer.Deserialize<JsonElement>(message);
                string docId = docInfo.GetProperty("DocumentId").GetString();

                _logger.LogInformation("KI-Anfrage erhalten für ID: {Id}", docId);

                // 1. Text von der eigenen API holen
                string fullText = await FetchDocumentContent(docId);

                if (!string.IsNullOrWhiteSpace(fullText))
                {
                    // 2. Gemini SDK nutzen
                    string summary = await CallGeminiSdk(fullText);
                    
                    // 3. Zusammenfassung in DB speichern
                    await UpdateDocumentSummary(docId, summary);
                    _logger.LogInformation("Zusammenfassung für {Id} erfolgreich gespeichert.", docId);
                }
                else
                {
                    _logger.LogWarning("Dokument hat keinen Textinhalt. Überspringe KI.");
                }

                await _channel.BasicAckAsync(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler im GenAI Worker.");
                // Nack ohne Requeue (um Endlosschleifen bei Fehlern zu vermeiden)
                await _channel.BasicNackAsync(ea.DeliveryTag, false, false); 
            }
        };

        await _channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer);

        while (!stoppingToken.IsCancellationRequested) await Task.Delay(1000, stoppingToken);
    }

    private async Task<string> FetchDocumentContent(string id)
    {
        try 
        {
            var url = $"http://rest-api:8081/api/Documents/{id}";
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode) return "";

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            
            // Versuche verschiedene Schreibweisen, da JSON Serializer manchmal Case-sensitive sind
            if(doc.RootElement.TryGetProperty("content", out var contentProp) || 
               doc.RootElement.TryGetProperty("Content", out contentProp))
            {
                return contentProp.GetString() ?? "";
            }
            return "";
        }
        catch (Exception ex)
        {
            _logger.LogError("Fehler beim Holen des Dokuments: {Msg}", ex.Message);
            return "";
        }
    }

    // --- HIER IST DIE NEUE SDK LOGIK ---
    private async Task<string> CallGeminiSdk(string text)
    {
        var apiKey = _config["Gemini:ApiKey"];
        if(string.IsNullOrEmpty(apiKey)) return "KI deaktiviert (kein Key).";

        try 
        {
            // Initialisiere den Client mit dem API Key aus der Config
            var client = new Client(apiKey: apiKey);
            
            // Text kürzen um Token-Limits zu beachten (Safety measure)
            string promptContent = text.Length > 30000 ? text.Substring(0, 30000) : text;

            // Anfrage senden
            // Wir nutzen "gemini-1.5-flash", da es sehr schnell und günstig/kostenlos ist
            var response = await client.Models.GenerateContentAsync(
                model: "gemini-2.5-flash", 
                contents: $"Fasse folgendes Dokument kurz und prägnant auf Deutsch zusammen (max 3 Sätze):\n\n{promptContent}"
            );

            // Antwort extrahieren (SDK macht das Parsen für uns)
            if (response?.Candidates != null && response.Candidates.Count > 0)
            {
                var part = response.Candidates[0].Content.Parts[0];
                return part.Text ?? "Keine Antwort generiert.";
            }
            
            return "Leere Antwort von Gemini.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini SDK Fehler");
            return "Fehler bei der KI-Generierung.";
        }
    }

    private async Task UpdateDocumentSummary(string id, string summary)
    {
        var url = $"http://rest-api:8081/api/Documents/{id}";
        // WICHTIG: Das DTO muss genau so heißen wie im Backend erwartet
        var payload = new { Summary = summary };
        var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        await _httpClient.PatchAsync(url, content);
    }
}