namespace PdfGateway.Models
{
    public record UploadDocumentResponse(Guid DocumentId, string Status);

    public record DocumentListItem(Guid Id, string FileName, string Status, DateTime UploadedAt);

    public record DocumentContentResponse(Guid Id, string FileName, string Status, string? TextContent);
}
