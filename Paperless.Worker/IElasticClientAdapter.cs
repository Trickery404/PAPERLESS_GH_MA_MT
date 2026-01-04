namespace Paperless.Worker
{
    public record ElasticIndexResult(bool IsValidResponse, string DebugInformation);

    public interface IElasticClientAdapter
    {
        Task<bool> IndexExistsAsync(string index);
        Task CreateIndexAsync(string index);
        Task<ElasticIndexResult> IndexAsync<T>(T document, string index);
    }
}