using Microsoft.EntityFrameworkCore;
using Paperless.RestAPI.Models; // Namespace zu deiner Document-Klasse

namespace Paperless.RestAPI.DAL
{
    public class PaperlessDbContext : DbContext
    {
        public PaperlessDbContext(DbContextOptions<PaperlessDbContext> options)
        : base(options)
        {
        }

        public DbSet<Document> Documents { get; set; }
    }
}
