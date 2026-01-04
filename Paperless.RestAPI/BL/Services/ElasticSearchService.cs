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

            // Einstellungen für Kompatibilität
            var settings = new ElasticsearchClientSettings(uri)
                .DisableDirectStreaming(); // wir sehen den JSON Body im Fehlerfall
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
                            .Fields(new Field[] {
                                Infer.Field<SearchIndexDto>(f => f.Title),
                                Infer.Field<SearchIndexDto>(f => f.Content),
                                Infer.Field<SearchIndexDto>(f => f.Tags)
                            }) // Durchsucht Titel, Content und Tags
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
