using Microsoft.EntityFrameworkCore;
using Paperless.RestAPI.Models;

namespace Paperless.RestAPI.DAL.Repositories
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly PaperlessDbContext _context;

        public DocumentRepository(PaperlessDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Document document)
        {
            await _context.Documents.AddAsync(document);
            await _context.SaveChangesAsync(); // Speichert die Änderungen in der DB
        }

        public async Task<Document?> GetByIdAsync(Guid id)
        {
            //_logger.LogInformation("Fetching document with ID {DocumentId} from the database.", id);
            return await _context.Documents.FindAsync(id);
        }
        public async Task<IEnumerable<Document>> GetAllAsync()
        {
            //_logger.LogInformation("Fetching all documents from the database.");
            return await _context.Documents.ToListAsync();
        }
    }
}
