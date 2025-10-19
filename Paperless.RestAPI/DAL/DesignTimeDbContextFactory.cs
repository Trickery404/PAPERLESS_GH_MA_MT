using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Paperless.RestAPI.DAL
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PaperlessDbContext>
    {
        public PaperlessDbContext CreateDbContext(string[] args)
        {
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.Development.json")
                .Build();

            var builder = new DbContextOptionsBuilder<PaperlessDbContext>();

            var connectionString = configuration.GetConnectionString("DefaultConnection");

            builder.UseNpgsql(connectionString);

            return new PaperlessDbContext(builder.Options);
        }
    }
}
