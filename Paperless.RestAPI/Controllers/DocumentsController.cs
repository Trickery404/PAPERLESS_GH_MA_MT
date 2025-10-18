using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Paperless.RestAPI.Models;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.BL.Exceptions;
using Paperless.RestAPI.Infrastructure.RabbitMq;

namespace Paperless.RestAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {

        private readonly IDocumentService _documentService;
        private readonly ILogger<DocumentsController> _logger;
        private readonly RabbitMqPublisher _rabbitMqPublisher;

        // Das Repository wird automatisch "injiziert"
        public DocumentsController(IDocumentService documentService, ILogger<DocumentsController> logger, RabbitMqPublisher rabbitMqPublisher) // Konstruktor angepasst
        {
            _documentService = documentService;
            _logger = logger;
            _rabbitMqPublisher = rabbitMqPublisher;
        }

        /// <summary>
        /// Lädt ein neues Dokument hoch.
        /// </summary>
        /// <param name="file">Die hochzuladende PDF-Datei.</param>
        /// <param name="title">Ein optionaler Titel für das Dokument.</param>
        /// <returns>Das neu erstellte Dokument-Objekt.</returns>
        /// <response code="201">Gibt das neu erstellte Dokument zurück.</response>
        /// <response code="400">Wenn keine Datei hochgeladen wurde oder die Datei leer ist.</response>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Document))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task <IActionResult> UploadDocument([FromForm] DocumentUploadRequest request)
        {
            try
            {
                _logger.LogInformation("Upload-Anfrage für Datei '{FileName}' erhalten.", request.File.FileName);
                var newDocument = await _documentService.CreateDocumentAsync(request.Title, request.File);
                try
                {
                    await _rabbitMqPublisher.InitializeAsync(); // nur falls noch nicht initialisiert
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
                    _logger.LogError(ex, "Fehler beim Senden der RabbitMQ-Nachricht für Dokument {DocumentId}", newDocument.Id);
                }
                return CreatedAtAction(nameof(GetDocumentById), new { id = newDocument.Id }, newDocument);
            }
            catch (BusinessLogicException ex)
            {
                // Hier fangen wir den Fehler aus dem Service ab.
                _logger.LogError(ex, "Ein Fehler ist beim Upload-Prozess aufgetreten.");
                // Dem Client geben wir eine allgemeine Fehlermeldung.
                return StatusCode(500, "Ein interner Serverfehler ist aufgetreten.");
            }
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<BL.Entities.Document>))]
        public async Task<IActionResult> GetDocuments()
        {
            var documents = await _documentService.GetDocumentsAsync();
            return Ok(documents);
        }
        // Platzhalter für die Get-Methode, damit CreatedAtAction funktioniert.
        // Dieser Endpoint wird erst in späteren Sprints richtig implementiert.
        [HttpGet("{id}")]
        public async Task<IActionResult> GetDocumentById(Guid id)
        {
            // --- KORREKTUR HIER ---
            // Rufe den Service anstelle des Repositories auf
            var document = await _documentService.GetDocumentByIdAsync(id);

            if (document == null)
            {
                return NotFound();
            }

            return Ok(document);
        }

        /// <summary>
        /// Löscht ein Dokument anhand seiner ID.
        /// </summary>
        /// <param name="id">Die ID des zu löschenden Dokuments.</param>
        /// <response code="204">Wenn das Dokument erfolgreich gelöscht wurde.</response>
        /// <response code="404">Wenn kein Dokument mit dieser ID gefunden wurde.</response>
        /// <response code="500">Wenn ein interner Serverfehler auftritt.</response>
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
    }
}
