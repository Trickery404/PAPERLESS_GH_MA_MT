using AutoMapper;
using Microsoft.AspNetCore.Http;
using Paperless.RestAPI.BL.Entities;
using Paperless.RestAPI.BL.Exceptions;
using Paperless.RestAPI.BL.Interfaces;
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
        private readonly IMapper _mapper;
        private readonly ILogger<DocumentService> _logger;
        private readonly MinioStorageService _storageService;

        public DocumentService(IDocumentRepository documentRepository, IMapper mapper, ILogger<DocumentService> logger, MinioStorageService storageService)
        {
            _documentRepository = documentRepository;
            _mapper = mapper;
            _logger = logger;
            _storageService = storageService;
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
                // Achtung: EF Core braucht oft Tracking. Wir machen es hier einfach:
                // Wir laden das existierende DAL Objekt und updaten die Felder.
                var existingDoc = await _documentRepository.GetByIdAsync(document.Id);
                if (existingDoc != null)
                {
                    existingDoc.Title = document.Title;
                    existingDoc.Content = document.Content; // Hier kommt der OCR Text rein
                    // Update Methode im Repository fehlt noch, wir nutzen einen Workaround oder erweitern Repo
                    // Da wir Repository Pattern haben, sollten wir das Repo erweitern.
                    // Aber für jetzt hacken wir es kurz über das Repo-Interface oder Context.
                    // Sauberer Weg: Repo Update Methode.
                    await _documentRepository.UpdateAsync(existingDoc); // Das müssen wir im Repo hinzufügen!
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
    }
}
