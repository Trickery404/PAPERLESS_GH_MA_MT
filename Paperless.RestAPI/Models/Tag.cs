namespace Paperless.RestAPI.Models
{
    public class Tag
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Color { get; set; } // Hex-Code für die UI
        public ICollection<Document> Documents { get; set; } = new List<Document>();
    }
}
