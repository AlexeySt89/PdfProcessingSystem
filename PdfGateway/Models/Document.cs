namespace PdfGateway.Models
{
    public class Document
    {
        public Guid Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string Status { get; set; } = "Uploaded"; // Uploaded, Processing, Completed, Failed
        public string? TextContent { get; set; }
        public DateTime UploadedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
    }
}
