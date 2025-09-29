namespace Paperless.RestAPI.Models
{
    public class DocumentUploadRequest
    {
        public string? Title { get; set; }
        public IFormFile File { get; set; }
    }
}
