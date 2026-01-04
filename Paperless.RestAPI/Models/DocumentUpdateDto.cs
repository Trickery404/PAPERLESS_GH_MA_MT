namespace Paperless.RestAPI.Models
{
    public class DocumentUpdateDto
    {
        // Wir erlauben das Update des Inhalts (für OCR)
        public string? Content { get; set; }

        // Optional: Falls du später auch den Titel im Frontend ändern willst
        public string? Title { get; set; }
        public string? Summary { get; set; }
        public int? AccessCount { get; set; }
    }
}