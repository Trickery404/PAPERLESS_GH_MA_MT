using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Paperless.RestAPI.Models; // Passe den Namespace an dein Projekt an

namespace Paperless.RestAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {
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
        public IActionResult UploadDocument([FromForm] DocumentUploadRequest request)
        {
            if (request.File == null || request.File.Length == 0)
            {
                return BadRequest("Es wurde keine Datei hochgeladen.");
            }

            var newDocument = new Document
            {
                Id = Guid.NewGuid(),
                Title = request.Title ?? Path.GetFileNameWithoutExtension(request.File.FileName),
                CreatedAt = DateTime.UtcNow
            };
    
            Console.WriteLine($"Dokument empfangen: {newDocument.Title} (ID: {newDocument.Id})");
    
            return CreatedAtAction(nameof(GetDocumentById), new { id = newDocument.Id }, newDocument);
        }
    
        // Platzhalter für die Get-Methode, damit CreatedAtAction funktioniert.
        // Dieser Endpoint wird erst in späteren Sprints richtig implementiert.
        [HttpGet("{id}")]
        public IActionResult GetDocumentById(Guid id)
        {
            return Ok($"Platzhalter für Dokument mit ID: {id}");
        }
    }
}
