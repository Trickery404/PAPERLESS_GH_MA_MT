using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Paperless.Worker;

namespace Paperless.Worker.Tests
{
    public class ElasticSearchTests
    {
        private Mock<IElasticClientAdapter> _adapterMock = null!;
        private Mock<ILogger<ElasticSearchService>> _loggerMock = null!;
        private ElasticSearchService _service = null!;

        [SetUp]
        public void Setup()
        {
            _adapterMock = new Mock<IElasticClientAdapter>(MockBehavior.Strict);
            _loggerMock = new Mock<ILogger<ElasticSearchService>>(MockBehavior.Strict);
            _service = new ElasticSearchService(_adapterMock.Object, _loggerMock.Object);
        }

        [Test]
        public async Task IndexDocumentAsync_IndexExists_IndexesWithoutCreatingIndex_AndLogsInformation()
        {
            // Arrange
            var id = Guid.NewGuid();
            var doc = new SearchIndexDto { Id = id };

            _adapterMock
                .Setup(a => a.IndexExistsAsync("documents"))
                .ReturnsAsync(true);
            _adapterMock
                .Setup(a => a.IndexAsync(doc, "documents"))
                .ReturnsAsync(new ElasticIndexResult(true, string.Empty));

            // Logger: expect an Information log that contains the document id (GUID)
            _loggerMock.Setup(l => l.Log(
                 LogLevel.Information,
                 It.IsAny<EventId>(),
                 It.Is<It.IsAnyType>((v, t) =>
                     v.ToString().Contains(id.ToString())),
                 It.IsAny<Exception>(),
                 It.IsAny<Func<It.IsAnyType, Exception, string>>()));


            // Act
            await _service.IndexDocumentAsync(doc);

            // Assert
            _adapterMock.Verify(a => a.CreateIndexAsync(It.IsAny<string>()), Times.Never);
            _adapterMock.Verify(a => a.IndexAsync(doc, "documents"), Times.Once);
            _loggerMock.VerifyAll();
        }

        [Test]
        public async Task IndexDocumentAsync_IndexMissing_CreatesIndex_ThenIndexes()
        {
            // Arrange
            var id = Guid.NewGuid();
            var doc = new SearchIndexDto { Id = id };

            _adapterMock
                .Setup(a => a.IndexExistsAsync("documents"))
                .ReturnsAsync(false);
            _adapterMock
                .Setup(a => a.CreateIndexAsync("documents"))
                .Returns(Task.CompletedTask);
            _adapterMock
                .Setup(a => a.IndexAsync(doc, "documents"))
                .ReturnsAsync(new ElasticIndexResult(true, string.Empty));

            // Logger expectation (GUID in log)
            _loggerMock.Setup(l => l.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) =>
                    v.ToString().Contains(id.ToString())),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception, string>>()));

            // Act
            await _service.IndexDocumentAsync(doc);

            // Assert
            _adapterMock.Verify(a => a.CreateIndexAsync("documents"), Times.Once);
            _adapterMock.Verify(a => a.IndexAsync(doc, "documents"), Times.Once);
            _loggerMock.VerifyAll();
        }

        [Test]
        public async Task IndexDocumentAsync_IndexFails_LogsError()
        {
            // Arrange
            var id = Guid.NewGuid();
            var doc = new SearchIndexDto { Id = id };
            const string debugInfo = "some debug info";

            _adapterMock
                .Setup(a => a.IndexExistsAsync("documents"))
                .ReturnsAsync(true);
            _adapterMock
                .Setup(a => a.IndexAsync(doc, "documents"))
                .ReturnsAsync(new ElasticIndexResult(false, debugInfo));

            // Expect an Error log containing the debug information
            _loggerMock.Setup(l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) =>
                    v.ToString().Contains(debugInfo)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception, string>>()));


            // Act
            await _service.IndexDocumentAsync(doc);

            // Assert
            _adapterMock.Verify(a => a.IndexAsync(doc, "documents"), Times.Once);
            _loggerMock.VerifyAll();
        }
    }
}