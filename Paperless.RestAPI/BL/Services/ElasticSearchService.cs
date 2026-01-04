using Elastic.Clients.Elasticsearch;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Paperless.RestAPI.Models;

namespace Paperless.RestAPI.BL.Services
{
    public class ElasticSearchService
    {
        private readonly ElasticsearchClient _client;
        private readonly ILogger<ElasticSearchService> _logger;
        private const string IndexName = "documents";

        public ElasticSearchService(IConfiguration config, ILogger<ElasticSearchService> logger)
        {
            _logger = logger;
            var uri = new Uri(config["ElasticSearch:Uri"] ?? "http://localhost:9200");

            // --- NEU: Einstellungen für Kompatibilität ---
            var settings = new ElasticsearchClientSettings(uri)
                .DisableDirectStreaming(); // Hilft beim Debuggen (wir sehen den JSON Body im Fehlerfall)

            // Falls du immer noch Fehler hast, könnte das hier nötig sein, 
            // aber versuche es erst mal ohne, der Fehler "found 9" deutet auf ein Client-Update hin.
            // Downgrade des NuGet Pakets auf 8.11.x wäre der sicherste Weg, wenn Code-Änderung nicht hilft.

            _client = new ElasticsearchClient(settings);
        }

        public async Task<List<Guid>> SearchDocumentsAsync(string searchTerm)
        {
            try
            {
                var response = await _client.SearchAsync<SearchIndexDto>(s => s
                    .Index(IndexName)
                    .Query(q => q
                        .MultiMatch(m => m
                            //.Fields(new[] { "title", "content" , "tags"})
                            .Fields(new Field[] {
                                Infer.Field<SearchIndexDto>(f => f.Title),
                                Infer.Field<SearchIndexDto>(f => f.Content),
                                Infer.Field<SearchIndexDto>(f => f.Tags)
                            })
                            .Query(searchTerm)
                            .Fuzziness(new Fuzziness("AUTO"))
                        )
                    )
                );

                if (!response.IsValidResponse)
                {
                    _logger.LogError("ElasticSearch Fehler: {DebugInfo}", response.DebugInformation);
                    return new List<Guid>();
                }

                // Wir geben die IDs der gefundenen Dokumente zurück
                return response.Documents.Select(d => d.Id).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception bei der Suche in ElasticSearch.");
                return new List<Guid>(); // Leere Liste bei Fehler, damit die API nicht crasht
            }
        }
    }
}
