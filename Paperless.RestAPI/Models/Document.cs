namespace Paperless.RestAPI.Models
{
    public class Document
    {
        public Guid Id { get; set; }
        public string? Title { get; set; }
        public string? Content { get; set; }
        public string? Summary { get; set; }
        public DateTime CreatedAt { get; set; }
        public int AccessCount { get; set; } = 0;
        public virtual ICollection<Tag> Tags { get; set; } = new List<Tag>();

    }
}
