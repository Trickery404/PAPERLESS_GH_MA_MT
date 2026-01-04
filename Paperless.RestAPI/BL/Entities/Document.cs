namespace Paperless.RestAPI.BL.Entities
{
    // Represents a document within the business logic layer.
    public class Document
    {
        public Guid Id { get; set; }
        public string? Title { get; set; }
        public string? Content { get; set; }
        public string? Summary { get; set; }
        public int AccessCount { get; set; } = 0; 
        public DateTime CreatedAt { get; set; }
        public List<Tag> Tags { get; set; } = new();
    }
    public class Tag
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
