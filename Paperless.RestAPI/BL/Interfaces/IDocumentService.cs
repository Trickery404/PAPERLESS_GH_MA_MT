using Microsoft.AspNetCore.Http;
using Paperless.RestAPI.BL.Entities;

namespace Paperless.RestAPI.BL.Interfaces
{
    public interface IDocumentService
    {
        Task<Document> CreateDocumentAsync(string? title, IFormFile file);
        Task<Document?> GetDocumentByIdAsync(Guid id);
        Task<IEnumerable<Document>> GetDocumentsAsync();
        Task<bool> DeleteDocumentAsync(Guid id);
    }
}
