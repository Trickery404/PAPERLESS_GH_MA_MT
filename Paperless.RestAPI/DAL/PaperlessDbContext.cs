using Microsoft.EntityFrameworkCore;
using Paperless.RestAPI.Models;

namespace Paperless.RestAPI.DAL
{
    // The main database context for the application, configured for Entity Framework Core.
    public class PaperlessDbContext : DbContext
    {
        public PaperlessDbContext(DbContextOptions<PaperlessDbContext> options)
        : base(options)
        {
        }

        // Represents the 'Documents' table in the database.
        public DbSet<Document> Documents { get; set; }
        public DbSet<Tag> Tags { get; set; }
    }
}
