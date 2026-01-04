using Elastic.Clients.Elasticsearch;
using Microsoft.Extensions.Configuration;
using System;
using System.Threading.Tasks;

namespace Paperless.Worker
{
    public class ElasticClientAdapter : IElasticClientAdapter
    {
        private readonly ElasticsearchClient _client;

        public ElasticClientAdapter(IConfiguration config)
        {
            var uri = new Uri(config["ElasticSearch:Uri"] ?? "http://localhost:9200");

            var settings = new ElasticsearchClientSettings(uri)
                .DisableDirectStreaming(); // helpful for debugging response body on errors

            _client = new ElasticsearchClient(settings);
        }

        public async Task<bool> IndexExistsAsync(string index)
        {
            var existsResponse = await _client.Indices.ExistsAsync(index);
            return existsResponse.Exists;
        }

        public async Task CreateIndexAsync(string index)
        {
            await _client.Indices.CreateAsync(index);
        }

        public async Task<ElasticIndexResult> IndexAsync<T>(T document, string index)
        {
            var response = await _client.IndexAsync(document, idx => idx.Index(index));
            return new ElasticIndexResult(response.IsValidResponse, response.DebugInformation ?? string.Empty);
        }
    }
}