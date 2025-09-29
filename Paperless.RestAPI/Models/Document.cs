namespace Paperless.RestAPI.Models
{
    public class Document
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public string? Content { get; set; } // Wird später durch OCR gefüllt
    public DateTime CreatedAt { get; set; }
    // Weitere Felder wie Summary, etc. kommen in späteren Sprints hinzu
}
}
