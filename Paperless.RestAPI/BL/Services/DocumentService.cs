using AutoMapper;
using Microsoft.AspNetCore.Http;
using Paperless.RestAPI.BL.Entities;
using Paperless.RestAPI.BL.Exceptions;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.DAL.Repositories;

// Aliasse für Klarheit
using Bl = Paperless.RestAPI.BL.Entities;
using Dal = Paperless.RestAPI.Models;

namespace Paperless.RestAPI.BL.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<DocumentService> _logger;

        public DocumentService(IDocumentRepository documentRepository, IMapper mapper, ILogger<DocumentService> logger)
        {
            _documentRepository = documentRepository;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<Bl.Document> CreateDocumentAsync(string? title, IFormFile file)
        {
            try
            {
                var newBlDocument = new Bl.Document
                {
                    Id = Guid.NewGuid(),
                    Title = title ?? Path.GetFileNameWithoutExtension(file.FileName),
                    CreatedAt = DateTime.UtcNow,
                    Content = ""
                };
                
                var newDalDocument = _mapper.Map<Dal.Document>(newBlDocument);
                await _documentRepository.AddAsync(newDalDocument);
                _logger.LogInformation("Dokument '{DocumentTitle}' erfolgreich erstellt.", newBlDocument.Title);
                return newBlDocument;
            }
            catch (RepositoryException ex)
            {
                _logger.LogError(ex, "Fehler in der Repository-Schicht beim Erstellen des Dokuments.");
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
    }
}
