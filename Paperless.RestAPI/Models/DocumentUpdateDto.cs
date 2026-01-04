namespace Paperless.RestAPI.Models
{
    public class DocumentUpdateDto
    {
        public string? Content { get; set; }
        public string? Title { get; set; }
        public string? Summary { get; set; }
        public int? AccessCount { get; set; }
    }
}