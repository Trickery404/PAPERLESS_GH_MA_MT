using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Paperless.RestAPI.DAL
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PaperlessDbContext>
    {
        public PaperlessDbContext CreateDbContext(string[] args)
        {
            // Dieser Weg ist notwendig, damit die EF Core Tools (z.B. für Migrationen)
            // den DbContext zur Design-Zeit korrekt instanziieren können.

            // Konfiguration aufbauen, um an den Connection String zu kommen
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.Development.json") // Wichtig: Stelle sicher, dass die Datei existiert
                .Build();

            var builder = new DbContextOptionsBuilder<PaperlessDbContext>();

            var connectionString = configuration.GetConnectionString("DefaultConnection");

            builder.UseNpgsql(connectionString);

            return new PaperlessDbContext(builder.Options);
        }
    }
}
