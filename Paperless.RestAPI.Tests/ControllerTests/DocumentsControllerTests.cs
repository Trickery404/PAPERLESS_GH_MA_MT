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
            // Create mocks for all controller dependencies.
            _mockDocumentService = new Mock<IDocumentService>();
            _mockLogger = new Mock<ILogger<DocumentsController>>();
            _mockRabbitMqPublisher = new Mock<IRabbitMqPublisher>();

            // Instantiate the controller with the mocked dependencies.
            _controller = new DocumentsController(_mockDocumentService.Object, _mockLogger.Object, _mockRabbitMqPublisher.Object);
        }

        // Test naming convention: MethodName_StateUnderTest_ExpectedBehavior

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
            
            
            _mockRabbitMqPublisher
                .Setup(p => p.PublishDocumentForProcessingAsync(It.IsAny<object>()))
                .Returns(Task.CompletedTask); 

            // Act
            var result = await _controller.UploadDocument(request);

            // Assert
            Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
            var createdResult = result as CreatedAtActionResult;
            Assert.That(createdResult.StatusCode, Is.EqualTo(201));
            Assert.That(createdResult.Value, Is.EqualTo(createdDocument));
            
            // Verify that the message publisher was called exactly once.
            _mockRabbitMqPublisher.Verify(p => p.PublishDocumentForProcessingAsync(It.IsAny<object>()), Times.Once);
        }

        [Test]
        public async Task UploadDocument_WhenServiceThrowsException_Returns500InternalServerError()
        {
            // Arrange
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.ContentType).Returns("application/pdf");
            mockFile.Setup(f => f.FileName).Returns("test.pdf");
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
            
            
            _mockRabbitMqPublisher.Verify(p => p.PublishDocumentForProcessingAsync(It.IsAny<object>()), Times.Never);
        }

        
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

        
        [Test]
        public async Task GetDocumentById_WhenDocumentDoesNotExist_Returns404NotFound()
        {
            // Arrange
            var docId = Guid.NewGuid();
            
            _mockDocumentService.Setup(s => s.GetDocumentByIdAsync(docId)).ReturnsAsync((Document)null);

            // Act
            var result = await _controller.GetDocumentById(docId);

            // Assert
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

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