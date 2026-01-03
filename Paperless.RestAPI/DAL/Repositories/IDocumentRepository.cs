using Paperless.RestAPI.Models;

namespace Paperless.RestAPI.DAL.Repositories
{
    // Defines the contract for data access operations related to documents.
    public interface IDocumentRepository
    {
        // Adds a new document to the data store.
        Task AddAsync(Document document);
        // Retrieves a document by its ID. Returns null if not found.
        Task<Document?> GetByIdAsync(Guid id);
        // Retrieves all documents from the data store.
        Task<IEnumerable<Document>> GetAllAsync();
        // Deletes a given document from the data store.
        Task DeleteAsync(Document document);
        Task UpdateAsync(Document document);
    }
}
