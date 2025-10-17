using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Paperless.RestAPI.Models; // Passe den Namespace an dein Projekt an
using Paperless.RestAPI.BL.Interfaces;

namespace Paperless.RestAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {

        private readonly IDocumentService _documentService; // Abhängigkeit geändert!

        // Das Repository wird automatisch "injiziert"
        public DocumentsController(IDocumentService documentService) // Konstruktor angepasst
        {
            _documentService = documentService;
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
            if (request.File == null || request.File.Length == 0)
            {
                return BadRequest("Es wurde keine Datei hochgeladen.");
            }

            var newDocument = await _documentService.CreateDocumentAsync(request.Title, request.File);

            Console.WriteLine($"Dokument erstellt via Service: {newDocument.Title} (ID: {newDocument.Id})");

            // CreatedAtAction erwartet das Routen-Objekt (ID) und das Response-Objekt
            return CreatedAtAction(nameof(GetDocumentById), new { id = newDocument.Id }, newDocument);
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
    }
}
