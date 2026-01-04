using Microsoft.AspNetCore.Http;
using Paperless.RestAPI.BL.Entities;

namespace Paperless.RestAPI.BL.Interfaces
{
    // Defines the contract for the document management business logic.
    public interface IDocumentService
    {
        // Creates a new document from an uploaded file. Uses the filename if title is null.
        Task<Document> CreateDocumentAsync(string? title, IFormFile file);
        // Retrieves a single document by its unique identifier. Returns null if not found.
        Task<Document?> GetDocumentByIdAsync(Guid id);
        // Retrieves a collection of all documents.
        Task<IEnumerable<Document>> GetDocumentsAsync();
        // Deletes a document by its ID. Returns true on success, false if the document was not found.
        Task<bool> DeleteDocumentAsync(Guid id);
        Task UpdateDocumentAsync(Document document); // Um den OCR Text zu speichern
        Task<Stream?> GetDocumentFileAsync(Guid id); // Um das PDF zu laden
        Task<IEnumerable<Document>> SearchDocumentsAsync(string query); //Suche
        Task UpdateMetadataAsync(Guid id, string summary, List<string> tags); //Update Tags
    }
}
