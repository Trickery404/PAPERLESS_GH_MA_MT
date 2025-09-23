using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework; // NUnit-spezifisches Using
using Paperless.RestAPI.DAL;
using Paperless.RestAPI.DAL.Repositories;
using Paperless.RestAPI.Models;

namespace Paperless.RestAPI.Tests.RepositoryTests
{
    [TestFixture]
    public class DocumentRepositoryTests
    {
        private PaperlessDbContext _context;
        private DocumentRepository _repository;

        [SetUp] // NUnit's equivalent of [TestInitialize]. Wird vor jedem Test ausgeführt.
        public void Setup()
        {
            // 1. Erstelle Optionen für eine eindeutige In-Memory-Datenbank für jeden Test
            var options = new DbContextOptionsBuilder<PaperlessDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            // 2. Erstelle eine neue Instanz des DbContext
            _context = new PaperlessDbContext(options);

            // 3. Erstelle eine neue Instanz des Repositories
            _repository = new DocumentRepository(_context);
        }

        [TearDown] // Wird nach jedem Test ausgeführt
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test] // NUnit's equivalent of [TestMethod]
        public async Task AddAsync_ShouldAddDocumentToDatabase()
        {
            // Arrange
            var newDocument = new Document { Id = Guid.NewGuid(), Title = "Test Document" };

            // Act
            await _repository.AddAsync(newDocument);

            // Assert
            var documentInDb = await _context.Documents.FindAsync(newDocument.Id);

            // NUnit's "Constraint Model" Syntax - sehr lesbar!
            Assert.That(documentInDb, Is.Not.Null);
            Assert.That(documentInDb.Title, Is.EqualTo("Test Document"));
        }

        [Test]
        public async Task GetByIdAsync_ShouldReturnCorrectDocument_WhenDocumentExists()
        {
            // Arrange
            var existingDocumentId = Guid.NewGuid();
            var existingDocument = new Document { Id = existingDocumentId, Title = "Existing Document" };
            _context.Documents.Add(existingDocument);
            await _context.SaveChangesAsync();

            // Act
            var result = await _repository.GetByIdAsync(existingDocumentId);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(existingDocumentId));
        }

        [Test]
        public async Task GetByIdAsync_ShouldReturnNull_WhenDocumentDoesNotExist()
        {
            // Arrange
            var nonExistentId = Guid.NewGuid();

            // Act
            var result = await _repository.GetByIdAsync(nonExistentId);

            // Assert
            Assert.That(result, Is.Null);
        }
    }
}
