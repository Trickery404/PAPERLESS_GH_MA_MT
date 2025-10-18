using Paperless.RestAPI.Models;

namespace Paperless.RestAPI.DAL.Repositories
{
    public interface IDocumentRepository
    {
        Task AddAsync(Document document);
        Task<Document?> GetByIdAsync(Guid id);
        Task<IEnumerable<Document>> GetAllAsync();
        Task DeleteAsync(Document document);
    }
}
