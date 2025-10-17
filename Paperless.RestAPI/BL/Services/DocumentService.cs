using AutoMapper;
using Microsoft.AspNetCore.Http;
using Paperless.RestAPI.BL.Entities;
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

        public DocumentService(IDocumentRepository documentRepository, IMapper mapper)
        {
            _documentRepository = documentRepository;
            _mapper = mapper;
        }

        public async Task<Bl.Document> CreateDocumentAsync(string? title, IFormFile file)
        {
            // 1. Geschäftslogik hier (z.B. Validierung)
            // if(file.ContentType != "application/pdf") { ... }

            // 2. Erstelle eine neue BL-Entität
            var newBlDocument = new Bl.Document
            {
                Id = Guid.NewGuid(),
                Title = title ?? Path.GetFileNameWithoutExtension(file.FileName),
                CreatedAt = DateTime.UtcNow,
                Content = "" // Bleibt vorerst leer
            };

            // 3. Mappe die BL-Entität zu einer DAL-Entität
            var newDalDocument = _mapper.Map<Dal.Document>(newBlDocument);

            // 4. Übergebe die DAL-Entität an das Repository
            await _documentRepository.AddAsync(newDalDocument);

            // 5. Gib die ursprüngliche BL-Entität zurück
            return newBlDocument;
        }

        public async Task<Bl.Document?> GetDocumentByIdAsync(Guid id)
        {
            // 1. Rufe die DAL-Entität aus dem Repository ab
            var dalDocument = await _documentRepository.GetByIdAsync(id);

            if (dalDocument == null)
            {
                return null; // Dokument nicht gefunden
            }

            // 2. Mappe die DAL-Entität zu einer BL-Entität
            var blDocument = _mapper.Map<Bl.Document>(dalDocument);

            // 3. Gib die BL-Entität zurück
            return blDocument;
        }

        public async Task<IEnumerable<Bl.Document>> GetDocumentsAsync()
        {
            var dalDocuments = await _documentRepository.GetAllAsync();
            return _mapper.Map<IEnumerable<Bl.Document>>(dalDocuments);
        }
    }
}
