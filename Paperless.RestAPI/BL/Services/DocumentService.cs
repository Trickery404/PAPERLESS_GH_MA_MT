using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Paperless.RestAPI.BL.Entities;
using Paperless.RestAPI.BL.Exceptions;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.DAL;
using Paperless.RestAPI.DAL.Repositories;

// Aliases for clarity between Business Logic (Bl) and Data Access Layer (Dal) models.
using Bl = Paperless.RestAPI.BL.Entities;
using Dal = Paperless.RestAPI.Models;

namespace Paperless.RestAPI.BL.Services
{
    // Implements the business logic for managing documents.
    public class DocumentService : IDocumentService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly PaperlessDbContext _context;
        private readonly IMapper _mapper;
        private readonly ILogger<DocumentService> _logger;
        private readonly MinioStorageService _storageService;
        private readonly ElasticSearchService _elasticSearchService;

        public DocumentService(IDocumentRepository documentRepository, PaperlessDbContext context, IMapper mapper, ILogger<DocumentService> logger, MinioStorageService storageService, ElasticSearchService elasticSearchService)
        {
            _documentRepository = documentRepository;
            _context = context;
            _mapper = mapper;
            _logger = logger;
            _storageService = storageService;
            _elasticSearchService = elasticSearchService;
        }

        public async Task<Bl.Document> CreateDocumentAsync(string? title, IFormFile file)
        {
            try
            {
                // If no title is provided, use the filename (without extension) as a fallback.
                var newBlDocument = new Bl.Document
                {
                    Id = Guid.NewGuid(),
                    Title = title ?? Path.GetFileNameWithoutExtension(file.FileName),
                    CreatedAt = DateTime.UtcNow,
                    Content = "" // Content is expected to be processed later by another service.
                };
                
                string objectName = $"{newBlDocument.Id}.pdf"; 
            
                using (var stream = file.OpenReadStream())
                {
                     await _storageService.UploadFileAsync(stream, objectName, file.ContentType);
                }

                var newDalDocument = _mapper.Map<Dal.Document>(newBlDocument);
                await _documentRepository.AddAsync(newDalDocument);

                _logger.LogInformation("Dokument '{DocumentTitle}' erfolgreich erstellt.", newBlDocument.Title);
                return newBlDocument;
            }
            catch (RepositoryException ex)
            {
                _logger.LogError(ex, "Fehler in der Repository-Schicht beim Erstellen des Dokuments.");
                // Wrap the repository exception to provide a clear separation of concerns.
                throw new BusinessLogicException("Fehler in der Geschäftslogik beim Erstellen des Dokuments.", ex);
            }
        }

        public async Task<Bl.Document?> GetDocumentByIdAsync(Guid id)
        {
            var document = await _documentRepository.GetByIdAsync(id);
            if (document == null)
            {
                _logger.LogInformation("Dokument mit ID {DocumentId} wurde nicht gefunden.", id);
            }
            return _mapper.Map<Bl.Document>(document);
        }

        public async Task<IEnumerable<Bl.Document>> GetDocumentsAsync()
        {
            _logger.LogInformation("Rufe alle Dokumente ab.");
            var dalDocuments = await _documentRepository.GetAllAsync();
            return _mapper.Map<IEnumerable<Bl.Document>>(dalDocuments);
        }

        public async Task<bool> DeleteDocumentAsync(Guid id)
        {
            try
            {
                var dalDocument = await _documentRepository.GetByIdAsync(id);
                if (dalDocument == null)
                {
                    _logger.LogWarning("Versuch, nicht existierendes Dokument mit ID {DocumentId} zu löschen.", id);
                    return false;
                }

                await _documentRepository.DeleteAsync(dalDocument);
                _logger.LogInformation("Dokument mit ID {DocumentId} erfolgreich gelöscht.", id);
                return true;
            }
            catch (RepositoryException ex)
            {
                _logger.LogError(ex, "Fehler in der Repository-Schicht beim Löschen des Dokuments mit ID {DocumentId}.", id);
                throw new BusinessLogicException("Fehler in der Geschäftslogik beim Löschen des Dokuments.", ex);
            }
        }
        public async Task UpdateDocumentAsync(Bl.Document document)
        {
            try
            {
                var dalDocument = _mapper.Map<Dal.Document>(document);
                var existingDoc = await _documentRepository.GetByIdAsync(document.Id);
                if (existingDoc != null)
                {
                    existingDoc.Title = document.Title;
                    existingDoc.Content = document.Content;
                    existingDoc.Summary = document.Summary;
                    existingDoc.AccessCount = document.AccessCount;
                    await _documentRepository.UpdateAsync(existingDoc);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Update des Dokuments");
                throw;
            }
        }

        // --- NEU: Get File ---
        public async Task<Stream?> GetDocumentFileAsync(Guid id)
        {
            // Wir nutzen den MinioStorageService, um den Stream zu holen
            // Dafür müssen wir den MinioService erweitern, um GetFile zu unterstützen
            return await _storageService.GetFileStreamAsync($"{id}.pdf");
        }

        public async Task<IEnumerable<Bl.Document>> SearchDocumentsAsync(string query)
        {
            var ids = await _elasticSearchService.SearchDocumentsAsync(query);

            if (!ids.Any()) return new List<Bl.Document>();

            // Wir laden die Dokumente inkl. Tags, damit das Frontend sie anzeigen kann
            var dalDocs = await _context.Documents
                .Include(d => d.Tags)
                .Where(d => ids.Contains(d.Id))
                .ToListAsync();

            return _mapper.Map<IEnumerable<Bl.Document>>(dalDocs);
        }

        public async Task UpdateMetadataAsync(Guid id, string summary, List<string> tags)
        {
            try
            {
                _logger.LogInformation("Update Metadaten für Dokument {Id}", id);

                // 1. Dokument inkl. Tags aus der Datenbank laden
                var dalDocument = await _context.Documents
                    .Include(d => d.Tags)
                    .FirstOrDefaultAsync(d => d.Id == id);

                if (dalDocument == null)
                {
                    throw new BusinessLogicException($"Dokument mit ID {id} nicht gefunden.", new Exception("Exception"));
                }

                // 2. Summary aktualisieren
                dalDocument.Summary = summary;

                // 3. Tags verarbeiten
                // Wir löschen die alten Verknüpfungen und setzen sie neu
                dalDocument.Tags.Clear();

                foreach (var tagName in tags)
                {
                    // Schauen, ob der Tag global in der DB existiert
                    var tag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == tagName);

                    if (tag == null)
                    {
                        // Tag existiert noch gar nicht -> neu anlegen
                        tag = new Dal.Tag { Name = tagName, Color = "#007bff" };
                        _context.Tags.Add(tag);
                    }

                    // Tag dem Dokument zuweisen
                    dalDocument.Tags.Add(tag);
                }

                // 4. Alles speichern
                await _context.SaveChangesAsync();

                _logger.LogInformation("Metadaten für Dokument {Id} erfolgreich gespeichert.", id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Update der Metadaten für Dokument {Id}", id);
                throw new BusinessLogicException("Metadaten konnten nicht gespeichert werden.", ex);
            }
        }
    }
}
