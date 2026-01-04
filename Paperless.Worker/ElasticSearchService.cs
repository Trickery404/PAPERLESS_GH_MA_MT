using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace Paperless.Worker
{
    public class ElasticSearchService
    {
        private readonly IElasticClientAdapter _clientAdapter;
        private readonly ILogger<ElasticSearchService> _logger;
        private const string IndexName = "documents";

        public ElasticSearchService(IElasticClientAdapter clientAdapter, ILogger<ElasticSearchService> logger)
        {
            _clientAdapter = clientAdapter;
            _logger = logger;
        }

        public async Task IndexDocumentAsync(SearchIndexDto document)
        {
            // Ensure the index exists
            var exists = await _clientAdapter.IndexExistsAsync(IndexName);
            if (!exists)
            {
                await _clientAdapter.CreateIndexAsync(IndexName);
            }

            var response = await _clientAdapter.IndexAsync(document, IndexName);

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
