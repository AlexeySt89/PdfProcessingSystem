using System.Text;
using System.Text.Json;
using PdfProcessing.Shared.Messages;
using PdfWorker.Data;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using UglyToad.PdfPig;

namespace PdfWorker.Services
{
    public class PdfProcessingService : BackgroundService
    {
        private IConnection _connection = null!;
        private IChannel _channel = null!;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private const string QueueName = "pdf-processing";

        public PdfProcessingService(IConfiguration configuration, IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMQ:Host"] ?? "localhost",
                UserName = _configuration["RabbitMQ:Username"] ?? "guest",
                Password = _configuration["RabbitMQ:Password"] ?? "guest"
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await _channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken
            );

            await _channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false,
                cancellationToken: cancellationToken
            );

            await base.StartAsync(cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var consumer = new AsyncEventingBasicConsumer(_channel);

            consumer.ReceivedAsync += async (_, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var json = Encoding.UTF8.GetString(body);
                    var message = JsonSerializer.Deserialize<PdfProcessingMessage>(json);

                    if (message != null)
                    {
                        await ProcessDocumentAsync(message, stoppingToken);
                    }

                    await _channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка обработки: {ex.Message}");
                    await _channel.BasicNackAsync(ea.DeliveryTag, false, true, stoppingToken);
                }
            };

            await _channel.BasicConsumeAsync(
                queue: QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken
            );

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }

        private async Task ProcessDocumentAsync(PdfProcessingMessage message, CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var document = await dbContext.Documents.FindAsync(new object[] { message.DocumentId }, ct);
            if (document == null) return;

            document.Status = "Processing";
            await dbContext.SaveChangesAsync(ct);

            try
            {
                using var pdfStream = new MemoryStream(message.FileContent);
                using var pdfDocument = PdfDocument.Open(pdfStream);

                var textBuilder = new StringBuilder();
                foreach (var page in pdfDocument.GetPages())
                {
                    textBuilder.AppendLine(page.Text);
                }

                document.TextContent = textBuilder.ToString();
                document.Status = "Completed";
                document.ProcessedAt = DateTime.UtcNow;
            }
            catch
            {
                document.Status = "Failed";
            }

            await dbContext.SaveChangesAsync(ct);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_channel is not null)
                await _channel.DisposeAsync();
            if (_connection is not null)
                await _connection.DisposeAsync();
            await base.StopAsync(cancellationToken);
        }
    }

}
