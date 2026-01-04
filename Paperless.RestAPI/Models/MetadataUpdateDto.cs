namespace Paperless.RestAPI.Models
{
    public class MetadataUpdateDto
    {
        public string Summary { get; set; } = string.Empty;
        public List<string> Tags { get; set; } = new();
    }
}
