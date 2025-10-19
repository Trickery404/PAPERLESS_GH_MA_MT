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
        private Mock<IRabbitMqPublisher> _mockRabbitMqPublisher; 

        [SetUp]
        public void Setup()
        {
            // Erstelle Mocks für ALLE Abhängigkeiten des Controllers
            _mockDocumentService = new Mock<IDocumentService>();
            _mockLogger = new Mock<ILogger<DocumentsController>>();
            _mockRabbitMqPublisher = new Mock<IRabbitMqPublisher>();

            // Erstelle eine Instanz des Controllers mit den Mock-Objekten
            _controller = new DocumentsController(_mockDocumentService.Object, _mockLogger.Object, _mockRabbitMqPublisher.Object);
        }

        // Testfall 1: Upload erfolgreich (inkl. erfolgreichem Senden an RabbitMQ)
        [Test]
        public async Task UploadDocument_WithValidData_Returns201Created()
        {
            // Arrange
            var mockFile = new Mock<IFormFile>();
            var request = new DocumentUploadRequest { File = mockFile.Object, Title = "Test Title" };
            var createdDocument = new Document { Id = Guid.NewGuid(), Title = "Test Title" };

            _mockDocumentService
                .Setup(s => s.CreateDocumentAsync(It.IsAny<string>(), It.IsAny<IFormFile>()))
                .ReturnsAsync(createdDocument);
            
            // Mock-Setup für den RabbitMQ Publisher
            _mockRabbitMqPublisher
                .Setup(p => p.PublishDocumentForProcessingAsync(It.IsAny<object>()))
                .Returns(Task.CompletedTask); // Simuliere erfolgreiches Senden

            // Act
            var result = await _controller.UploadDocument(request);

            // Assert
            Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
            var createdResult = result as CreatedAtActionResult;
            Assert.That(createdResult.StatusCode, Is.EqualTo(201));
            Assert.That(createdResult.Value, Is.EqualTo(createdDocument));
            
            // Überprüfe, ob der Publisher aufgerufen wurde
            _mockRabbitMqPublisher.Verify(p => p.PublishDocumentForProcessingAsync(It.IsAny<object>()), Times.Once);
        }

        // Testfall 2: Upload schlägt fehl, weil der DocumentService einen Fehler wirft
        [Test]
        public async Task UploadDocument_WhenServiceThrowsException_Returns500InternalServerError()
        {
            // Arrange
            var mockFile = new Mock<IFormFile>();
            var request = new DocumentUploadRequest { File = mockFile.Object };

            _mockDocumentService
                .Setup(s => s.CreateDocumentAsync(It.IsAny<string>(), It.IsAny<IFormFile>()))
                .ThrowsAsync(new BusinessLogicException("DB Error", new Exception()));
            
            // Act
            var result = await _controller.UploadDocument(request);

            // Assert
            Assert.That(result, Is.InstanceOf<ObjectResult>());
            var objectResult = result as ObjectResult;
            Assert.That(objectResult.StatusCode, Is.EqualTo(500));
            
            // Stelle sicher, dass der Publisher NICHT aufgerufen wurde, da der Fehler vorher auftrat
            _mockRabbitMqPublisher.Verify(p => p.PublishDocumentForProcessingAsync(It.IsAny<object>()), Times.Never);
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