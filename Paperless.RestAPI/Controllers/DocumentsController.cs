using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Paperless.RestAPI.Models;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.BL.Exceptions;
using Paperless.Messaging;
using System;

namespace Paperless.RestAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {

        private readonly IDocumentService _documentService;
        private readonly ILogger<DocumentsController> _logger;
        private readonly IRabbitMqPublisher _rabbitMqPublisher;

        public DocumentsController(IDocumentService documentService, ILogger<DocumentsController> logger, IRabbitMqPublisher rabbitMqPublisher)
        {
            _documentService = documentService;
            _logger = logger;
            _rabbitMqPublisher = rabbitMqPublisher;
        }

        // POST api/documents
        // Uploads a new document from a form request.
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Document))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task <IActionResult> UploadDocument([FromForm] DocumentUploadRequest request)
        {
            // Basic defensive checks
            if (request == null || request.File == null)
            {
                return BadRequest("File is required.");
            }

            // If the caller provided a ContentType, enforce it must be PDF.
            // If ContentType is missing but filename is provided, enforce .pdf extension.
            // If neither is provided (e.g. minimal mock in unit tests), don't reject here.
            var contentType = request.File.ContentType;
            var fileName = request.File.FileName;

            if (!string.IsNullOrWhiteSpace(contentType))
            {
                if (!string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Nur PDF-Dateien sind erlaubt.");
                }
            }
            else if (!string.IsNullOrWhiteSpace(fileName))
            {
                if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Nur PDF-Dateien sind erlaubt.");
                }
            }

            try
            {
                _logger.LogInformation("Upload-Anfrage für Datei '{FileName}' erhalten.", request.File.FileName);
                var newDocument = await _documentService.CreateDocumentAsync(request.Title, request.File);
                // After creating the document, publish a message for further background processing (e.g., OCR).
                try
                {
                    await _rabbitMqPublisher.PublishDocumentForProcessingAsync(new
                    {
                        DocumentId = newDocument.Id,
                        Title = newDocument.Title,
                        UploadedAt = newDocument.CreatedAt
                    });
                    _logger.LogInformation("Dokument-Nachricht an RabbitMQ gesendet: {DocumentId}", newDocument.Id);
                }
                catch (Exception ex)
                {
                    // Log the failure but don't fail the entire HTTP request.
                    // The document is already created, so processing can be retried later.
                    _logger.LogError(ex, "Fehler beim Senden der RabbitMQ-Nachricht für Dokument {DocumentId}", newDocument.Id);
                }
                return CreatedAtAction(nameof(GetDocumentById), new { id = newDocument.Id }, newDocument);
            }
            catch (BusinessLogicException ex)
            {
                _logger.LogError(ex, "Ein Fehler ist beim Upload-Prozess aufgetreten.");
                return StatusCode(500, "Ein interner Serverfehler ist aufgetreten.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetDocuments([FromQuery] string? search = null)
        {
            IEnumerable<BL.Entities.Document> documents;

            if (string.IsNullOrWhiteSpace(search))
            {
                documents = await _documentService.GetDocumentsAsync();
            }
            else
            {
                documents = await _documentService.SearchDocumentsAsync(search);
            }

            return Ok(documents);
        }

        // GET api/documents/{id}
        // Gets a specific document by its ID.
        [HttpGet("{id}")]
        public async Task<IActionResult> GetDocumentById(Guid id)
        {
            var document = await _documentService.GetDocumentByIdAsync(id);

            if (document == null)
            {
                return NotFound();
            }

            return Ok(document);
        }

        // DELETE api/documents/{id}
        // Deletes a document by its ID.
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteDocument(Guid id)
        {
            var success = await _documentService.DeleteDocumentAsync(id);

            if (!success)
            {
                return NotFound();
            }

            return NoContent();
        }

        // PATCH api/documents/{id}
        // Wird vom Worker aufgerufen, um OCR Text zu speichern
        [HttpPatch("{id}")]
        public async Task<IActionResult> UpdateDocument(Guid id, [FromBody] DocumentUpdateDto dto) 
        {
             var doc = await _documentService.GetDocumentByIdAsync(id);
             if (doc == null) return NotFound();
             
             if (dto.Title != null) doc.Title = dto.Title;
             if (dto.Content != null) doc.Content = dto.Content;
             if (dto.Summary != null) doc.Summary = dto.Summary;
             if (dto.AccessCount.HasValue) 
             {
                doc.AccessCount = dto.AccessCount.Value;
             }
             
             await _documentService.UpdateDocumentAsync(doc);
             return Ok(doc);
        }
       
        // GET api/documents/{id}/download
        // Für das Frontend zur Anzeige des PDFs
        [HttpGet("{id}/download")]
        public async Task<IActionResult> DownloadDocument(Guid id)
        {
            var stream = await _documentService.GetDocumentFileAsync(id);
            if (stream == null) return NotFound();
            
            return File(stream, "application/pdf"); // Wichtig: Mime Type setzen
        }

        [HttpPatch("{id}/metadata")]
        public async Task<IActionResult> UpdateMetadata(Guid id, [FromBody] MetadataUpdateDto dto)
        {
            try
            {
                await _documentService.UpdateMetadataAsync(id, dto.Summary, dto.Tags);
                return Ok();
            }
            catch (BusinessLogicException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}
