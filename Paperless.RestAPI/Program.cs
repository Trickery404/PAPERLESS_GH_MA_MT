using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Paperless.Messaging;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.BL.Services;
using Paperless.RestAPI.DAL;
using Paperless.RestAPI.DAL.Repositories;

var builder = WebApplication.CreateBuilder(args);

// --- 1. Service Configuration (Dependency Injection) ---

// Database and Repository Layer
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<PaperlessDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();

// Business Logic Layer
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<Paperless.RestAPI.BL.Mappers.MappingProfile>();
});

// API Controller Layer & Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Use custom schema IDs to prevent conflicts between types with the same name.
    // Example: BL.Entities.Document -> "BlDocument", Models.Document -> "DalDocument"
    options.CustomSchemaIds(type =>
    {
        // We only care about types in these specific namespaces
        if (type.Namespace == "Paperless.RestAPI.BL.Entities")
        {
            return $"Bl{type.Name}";
        }
        if (type.Namespace == "Paperless.RestAPI.Models")
        {
            return $"Dal{type.Name}";
        }

        // For all other types, use the default behavior
        return type.Name;
    });
});

// Messaging (RabbitMQ)
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>(); // Register the service via its interface
//builder.Services.AddHostedService<RabbitMqConsumer>();

builder.Services.AddScoped<Paperless.RestAPI.BL.Services.MinioStorageService>();
builder.Services.AddScoped<Paperless.RestAPI.BL.Services.ElasticSearchService>();

var app = builder.Build();

// --- 2. HTTP Request Pipeline Configuration ---

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    // In development, seed the database with initial data.
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try 
        {
            var context = services.GetRequiredService<PaperlessDbContext>();
            // Löscht die alte DB (um Konflikte zu vermeiden)
            //context.Database.EnsureDeleted();
            // Erstellt die DB neu basierend auf deinen C# Klassen (inkl. Summary Spalte!)
            context.Database.EnsureCreated();
        }
        catch (Exception ex)
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "Fehler beim Erstellen der Datenbank.");
        }
    }
    DatabaseSeeder.SeedDatabase(app.Services);
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// --- 3. Application Startup Tasks ---

// Initialize the RabbitMQ publisher on application startup.
try
{
    using var scope = app.Services.CreateScope();
    var publisher = scope.ServiceProvider.GetRequiredService<IRabbitMqPublisher>();
    
    // We need the concrete implementation to call InitializeAsync, so we cast it.
    if (publisher is RabbitMqPublisher concretePublisher)
    {
        await concretePublisher.InitializeAsync();
    }
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogCritical(ex, "Could not initialize RabbitMQ Publisher. The application might not be able to send messages.");
    throw; // Re-throw to fail fast if RabbitMQ is critical for startup.
}

app.Run();