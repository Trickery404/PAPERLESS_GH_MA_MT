using Elastic.Clients.Elasticsearch;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Paperless.Worker
{
    public class ElasticSearchService
    {
        private readonly ElasticsearchClient _client;
        private readonly ILogger<ElasticSearchService> _logger;
        private const string IndexName = "documents";

        public ElasticSearchService(IConfiguration config, ILogger<ElasticSearchService> logger)
        {
            _logger = logger; // (nur im Worker)

            var uri = new Uri(config["ElasticSearch:Uri"] ?? "http://localhost:9200");

            // --- NEU: Einstellungen für Kompatibilität ---
            var settings = new ElasticsearchClientSettings(uri)
                .DisableDirectStreaming(); // Hilft beim Debuggen (wir sehen den JSON Body im Fehlerfall)

            // Falls du immer noch Fehler hast, könnte das hier nötig sein, 
            // aber versuche es erst mal ohne, der Fehler "found 9" deutet auf ein Client-Update hin.
            // Downgrade des NuGet Pakets auf 8.11.x wäre der sicherste Weg, wenn Code-Änderung nicht hilft.

            _client = new ElasticsearchClient(settings);
        }

        public async Task IndexDocumentAsync(SearchIndexDto document)
        {
            // Sicherstellen, dass der Index existiert
            var existsResponse = await _client.Indices.ExistsAsync(IndexName);
            if (!existsResponse.Exists)
            {
                await _client.Indices.CreateAsync(IndexName);
            }

            var response = await _client.IndexAsync(document, idx => idx.Index(IndexName));

            if (!response.IsValidResponse)
            {
                _logger.LogError("Fehler beim Indexieren in ElasticSearch: {DebugAuditTrail}", response.DebugInformation);
            }
            else
            {
                _logger.LogInformation("Dokument {Id} erfolgreich in ElasticSearch indexiert.", document.Id);
            }
        }
    }
}
