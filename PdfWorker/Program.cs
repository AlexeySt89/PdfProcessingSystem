using Microsoft.EntityFrameworkCore;
using PdfWorker.Services;
using PdfWorker.Data;

namespace PdfWorker
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddHostedService<PdfProcessingService>();

            var host = builder.Build();
            host.Run();
        }
    }
}