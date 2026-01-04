using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Paperless.RestAPI.Models;
using Paperless.RestAPI.BL.Exceptions;

namespace Paperless.RestAPI.DAL.Repositories
{
    // Implements data access logic for documents using Entity Framework Core.
    public class DocumentRepository : IDocumentRepository
    {
        private readonly PaperlessDbContext _context;
        private readonly ILogger<DocumentRepository> _logger;

        public DocumentRepository(PaperlessDbContext context, ILogger<DocumentRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task AddAsync(Document document)
        {
            try
            {
                await _context.Documents.AddAsync(document);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Datenbankfehler beim Hinzufügen des Dokuments mit Titel '{DocumentTitle}'", document.Title);
                throw new RepositoryException("Fehler beim Speichern in der Datenbank.", ex);
            }
        }

        public async Task<Document?> GetByIdAsync(Guid id)
        {
            _logger.LogInformation("Fetching document with ID {DocumentId} from the database.", id);
            //return await _context.Documents.FindAsync(id);
            return await _context.Documents
                .Include(d => d.Tags) // <--- Lädt die Tags aus der Verknüpfungstabelle
                .FirstOrDefaultAsync(d => d.Id == id);
        }
        public async Task<IEnumerable<Document>> GetAllAsync()
        {
            _logger.LogInformation("Fetching all documents from the database.");
            return await _context.Documents.ToListAsync();
        }
        public async Task DeleteAsync(Document document)
        {
            try
            {
                _context.Documents.Remove(document);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Datenbankfehler beim Löschen des Dokuments mit ID {DocumentId}", document.Id);
                throw new RepositoryException("Fehler beim Löschen aus der Datenbank.", ex);
            }
        }
        public async Task UpdateAsync(Document document)
        {
            _context.Documents.Update(document);
            await _context.SaveChangesAsync();
        }
    }
}
