using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http.Headers;
using FluentAssertions;
using Xunit;

namespace Paperless.IntegrationTests
{
    public class DocumentWorkflowTests
    {
        private readonly HttpClient _client;

        public DocumentWorkflowTests()
        {
            // Wir gehen davon aus, dass docker-compose läuft
            _client = new HttpClient
            {
                BaseAddress = new Uri("http://localhost:8081") 
            };
        }

        [Fact]
        public async Task UploadDocument_ShouldReturn201_AndBeRetrievable()
        {
            // 1. Arrange: Echtes PDF von der Festplatte laden
            // BaseDirectory zeigt auf bin/Debug/net8.0, wo die Datei hin kopiert wurde
            var filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test.pdf");
            
            // Check ob Datei existiert (hilft beim Debuggen)
            if (!File.Exists(filePath)) 
            {
                throw new FileNotFoundException($"Test-PDF nicht gefunden unter: {filePath}");
            }

            var fileBytes = await File.ReadAllBytesAsync(filePath);
            var pdfContent = new ByteArrayContent(fileBytes);
            pdfContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");

            var multipartContent = new MultipartFormDataContent();
            multipartContent.Add(pdfContent, "File", "real-test.pdf"); 
            multipartContent.Add(new StringContent("Integration Test Real PDF"), "Title");

            // 2. Act: Upload
            var response = await _client.PostAsync("/api/Documents", multipartContent);

            // 3. Assert
            response.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);

            var createdDoc = await response.Content.ReadAsAsync<DocumentDto>();
            createdDoc.Should().NotBeNull();

            // Kurz warten, damit die DB sicher geschrieben ist
            await Task.Delay(500);

            var getResponse = await _client.GetAsync($"/api/Documents/{createdDoc.Id}");
            getResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        }
    }

    // Hilfsklasse für den Test (muss zu deiner API Antwort passen)
    public class DocumentDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
    }
}
