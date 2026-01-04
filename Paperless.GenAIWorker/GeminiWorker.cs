using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Google.GenAI;
using Google.GenAI.Types;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Paperless.RestAPI.BL.Services; // WICHTIG: Namespace für den ElasticSearchService und SearchIndexDto
using Paperless.Worker;
using ElasticSearchService = Paperless.Worker.ElasticSearchService;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Paperless.GenAIWorker;

public class GeminiWorker : BackgroundService
{
    private readonly ILogger<GeminiWorker> _logger;
    private readonly IConfiguration _config;
    private readonly HttpClient _httpClient;
    private readonly ElasticSearchService _elasticService; // NEU
    private IConnection _connection;
    private IChannel _channel;

    private const string QueueName = "documents.to_process_ai";

    // Konstruktor erweitert um ElasticSearchService
    public GeminiWorker(ILogger<GeminiWorker> logger, IConfiguration config, HttpClient httpClient, ElasticSearchService elasticService)
    {
        _logger = logger;
        _config = config;
        _httpClient = httpClient;
        _elasticService = elasticService; // NEU
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _config["RabbitMQ:Host"],
            UserName = _config["RabbitMQ:Username"],
            Password = _config["RabbitMQ:Password"]
        };

        // Verbindung zu RabbitMQ (wie gehabt)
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

                // 1. Text von der API holen
                string fullText = await FetchDocumentContent(docId);

                if (!string.IsNullOrWhiteSpace(fullText))
                {
                    // 2. Gemini nutzen (Summary & Tags generieren)
                    GeminiResult aiResult = await CallGeminiSdk(fullText);

                    // 3. In PostgreSQL speichern (Zusammenfassung UND Tags)
                    // Wir nutzen die neue Methode, die beides an den neuen API-Endpunkt schickt
                    await UpdateDocumentMetadata(docId, aiResult.Summary, aiResult.Tags);
                    _logger.LogInformation("Metadaten (Summary & Tags) für {Id} in DB gespeichert.", docId);

                    // 4. ElasticSearch UPDATE (Variante A)
                    // Wir schreiben das Dokument einfach mit den neuen Tags drüber
                    await _elasticService.IndexDocumentAsync(new SearchIndexDto
                    {
                        Id = Guid.Parse(docId),
                        Content = fullText,
                        Tags = aiResult.Tags // JETZT sind die Tags in der Suche!
                        // Title sollte idealerweise auch mit, falls du ihn aus docInfo kriegst
                    });
                    _logger.LogInformation("ElasticSearch Index für {Id} mit Tags aktualisiert.", docId);
                }

                await _channel.BasicAckAsync(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler im GenAI Worker.");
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
            if (doc.RootElement.TryGetProperty("content", out var contentProp) || doc.RootElement.TryGetProperty("Content", out contentProp))
                return contentProp.GetString() ?? "";
            return "";
        }
        catch { return ""; }
    }

    private async Task<GeminiResult> CallGeminiSdk(string text)
    {
        var apiKey = _config["Gemini:ApiKey"];
        var client = new Client(apiKey: apiKey);
        string promptContent = text.Length > 20000 ? text.Substring(0, 20000) : text;

        var prompt = $$"""
        Analysiere den Text und gib mir ein JSON-Objekt zurück.
        Feld "summary": Zusammenfassung auf Deutsch (max 3 Sätze).
        Feld "tags": Liste von 3-5 Schlagworten.
        Antworte NUR im JSON Format:
        { "summary": "...", "tags": ["...", "..."] }

        TEXT: {{promptContent}}
        """;

        var response = await client.Models.GenerateContentAsync(model: "gemini-2.5-flash", contents: prompt);
        var rawJson = response.Candidates[0].Content.Parts[0].Text;
        var cleanJson = rawJson.Replace("```json", "").Replace("```", "").Trim();

        return JsonSerializer.Deserialize<GeminiResult>(cleanJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    }

    private async Task UpdateDocumentMetadata(string id, string summary, List<string> tags)
    {
        var url = $"http://rest-api:8081/api/Documents/{id}/metadata";
        var payload = new { Summary = summary, Tags = tags };
        var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        await _httpClient.PatchAsync(url, content);
    }
}

public class GeminiResult
{
    public string Summary { get; set; }
    public List<string> Tags { get; set; }
}