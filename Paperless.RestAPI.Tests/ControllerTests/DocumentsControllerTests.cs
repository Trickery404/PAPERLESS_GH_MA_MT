using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Paperless.RestAPI.BL.Entities;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.Controllers;
using Paperless.RestAPI.Models;
using Paperless.Messaging;
using Paperless.RestAPI.BL.Exceptions;
using Document = Paperless.RestAPI.BL.Entities.Document;

namespace Paperless.RestAPI.Tests.ControllerTests
{
    [TestFixture]
    public class DocumentsControllerTests
    {
        private Mock<IDocumentService> _mockDocumentService;
        private Mock<ILogger<DocumentsController>> _mockLogger;
        private DocumentsController _controller;
        private Mock<RabbitMqPublisher> _mockRabbitMqPublisher;

        [SetUp]
        public void Setup()
        {
            // Erstelle Mocks für ALLE Abhängigkeiten des Controllers
            _mockDocumentService = new Mock<IDocumentService>();
            _mockLogger = new Mock<ILogger<DocumentsController>>();
            var mockRabbitMqOptions = new Mock<Microsoft.Extensions.Options.IOptions<RabbitMqOptions>>();
            var mockRabbitMqLogger = new Mock<ILogger<RabbitMqPublisher>>();
            // Wir erstellen den Mock DES PUBLISHERS und übergeben ihm seine eigenen (gemockten) Abhängigkeiten.
            _mockRabbitMqPublisher = new Mock<RabbitMqPublisher>(mockRabbitMqOptions.Object, mockRabbitMqLogger.Object);

            // Erstelle eine Instanz des Controllers mit den Mock-Objekten
            _controller = new DocumentsController(_mockDocumentService.Object, _mockLogger.Object, _mockRabbitMqPublisher.Object);
        }

        // Testfall 1: Upload mit gültigen Daten
        [Test]
        public async Task UploadDocument_WithValidData_Returns201Created()
        {
            // Arrange
            var mockFile = new Mock<IFormFile>();
            var request = new DocumentUploadRequest { File = mockFile.Object, Title = "Test Title" };
            var createdDocument = new Document { Id = Guid.NewGuid(), Title = "Test Title" };

            // Konfiguriere den Mock: Wenn CreateDocumentAsync aufgerufen wird, gib 'createdDocument' zurück.
            _mockDocumentService
                .Setup(s => s.CreateDocumentAsync(request.Title, request.File))
                .ReturnsAsync(createdDocument);

            // Act
            var result = await _controller.UploadDocument(request);

            // Assert
            // Überprüfe, ob das Ergebnis ein CreatedAtActionResult ist (Status 201)
            Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
            var createdResult = result as CreatedAtActionResult;
            Assert.That(createdResult.StatusCode, Is.EqualTo(201));
            Assert.That(createdResult.Value, Is.EqualTo(createdDocument));
        }

        // Testfall 2: GetDocuments gibt eine Liste zurück
        [Test]
        public async Task GetDocuments_ShouldReturn200OkWithListOfDocuments()
        {
            // Arrange
            var documents = new List<Document> { new Document(), new Document() };
            _mockDocumentService.Setup(s => s.GetDocumentsAsync()).ReturnsAsync(documents);

            // Act
            var result = await _controller.GetDocuments();

            // Assert
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            var okResult = result as OkObjectResult;
            Assert.That(okResult.StatusCode, Is.EqualTo(200));
            Assert.That(okResult.Value, Is.EqualTo(documents));
        }

        // Testfall 3: GetDocumentById mit existierender ID
        [Test]
        public async Task GetDocumentById_WhenDocumentExists_Returns200OkWithDocument()
        {
            // Arrange
            var docId = Guid.NewGuid();
            var document = new Document { Id = docId };
            _mockDocumentService.Setup(s => s.GetDocumentByIdAsync(docId)).ReturnsAsync(document);

            // Act
            var result = await _controller.GetDocumentById(docId);

            // Assert
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        // Testfall 4: GetDocumentById mit nicht-existierender ID
        [Test]
        public async Task GetDocumentById_WhenDocumentDoesNotExist_Returns404NotFound()
        {
            // Arrange
            var docId = Guid.NewGuid();
            // Konfiguriere den Mock, um null zurückzugeben
            _mockDocumentService.Setup(s => s.GetDocumentByIdAsync(docId)).ReturnsAsync((Document)null);

            // Act
            var result = await _controller.GetDocumentById(docId);

            // Assert
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // Testfall 5: Delete mit existierender ID
        [Test]
        public async Task DeleteDocument_WhenDeleteIsSuccessful_Returns204NoContent()
        {
            // Arrange
            var docId = Guid.NewGuid();
            _mockDocumentService.Setup(s => s.DeleteDocumentAsync(docId)).ReturnsAsync(true);

            // Act
            var result = await _controller.DeleteDocument(docId);

            // Assert
            Assert.That(result, Is.InstanceOf<NoContentResult>());
        }

        // Testfall 6: Delete mit nicht-existierender ID
        [Test]
        public async Task DeleteDocument_WhenDocumentDoesNotExist_Returns404NotFound()
        {
            // Arrange
            var docId = Guid.NewGuid();
            _mockDocumentService.Setup(s => s.DeleteDocumentAsync(docId)).ReturnsAsync(false);

            // Act
            var result = await _controller.DeleteDocument(docId);

            // Assert
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }
    }
}