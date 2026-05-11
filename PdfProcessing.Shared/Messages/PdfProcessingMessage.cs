namespace PdfProcessing.Shared.Messages
{
    public class PdfProcessingMessage
    {
        public Guid DocumentId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public byte[] FileContent { get; set; } = Array.Empty<byte>();
        public DateTime UploadedAt { get; set; }
    }
}
