using Microsoft.EntityFrameworkCore;
using PdfGateway.Data;
using PdfGateway.Services;

namespace PdfGateway
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddSingleton<MessagePublisher>(sp =>
            {
                var config = sp.GetRequiredService<IConfiguration>();
                return new MessagePublisher(config);
            });

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.MigrateAsync();
            }

            app.UseSwagger();
            app.UseSwaggerUI();
            app.MapControllers();

            await app.RunAsync(); 
        }
    }
}