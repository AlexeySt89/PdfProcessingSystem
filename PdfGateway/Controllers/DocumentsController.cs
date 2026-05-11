using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PdfGateway.Data;
using PdfGateway.Models;
using PdfGateway.Services;
using PdfProcessing.Shared.Messages;

namespace PdfGateway.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentsController : ControllerBase
    {
        private readonly AppDbContext _dbContext;
        private readonly MessagePublisher _publisher;

        public DocumentsController(AppDbContext dbContext, MessagePublisher publisher)
        {
            _dbContext = dbContext;
            _publisher = publisher;
        }

        /// <summary>
        /// POST /api/documents — загрузка PDF
        /// </summary>
        [HttpPost]
        [RequestSizeLimit(50_000_000)] // 50 MB
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Файл не предоставлен");

            if (!file.ContentType.Equals("application/pdf"))
                return BadRequest("Поддерживаются только PDF-файлы");

            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            var fileContent = memoryStream.ToArray();

            var document = new Document
            {
                Id = Guid.NewGuid(),
                FileName = file.FileName,
                Status = "Uploaded",
                UploadedAt = DateTime.UtcNow
            };

            _dbContext.Documents.Add(document);
            await _dbContext.SaveChangesAsync();

            _publisher.PublishDocument(new PdfProcessingMessage
            {
                DocumentId = document.Id,
                FileName = document.FileName,
                FileContent = fileContent,
                UploadedAt = document.UploadedAt
            });

            return Ok(new UploadDocumentResponse(document.Id, document.Status));
        }

        /// <summary>
        /// GET /api/documents — список всех документов
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetList()
        {
            var documents = await _dbContext.Documents
                .OrderByDescending(d => d.UploadedAt)
                .Select(d => new DocumentListItem(d.Id, d.FileName, d.Status, d.UploadedAt))
                .ToListAsync();

            return Ok(documents);
        }

        /// <summary>
        /// GET /api/documents/{id} — текстовое содержимое
        /// </summary>
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetContent(Guid id)
        {
            var document = await _dbContext.Documents.FindAsync(id);

            if (document == null)
                return NotFound();

            return Ok(new DocumentContentResponse(
                document.Id,
                document.FileName,
                document.Status,
                document.TextContent
            ));
        }
    }
}
