using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.BL.Services;
using Paperless.RestAPI.DAL;
using Paperless.RestAPI.DAL.Repositories;
using Paperless.Messaging;

var builder = WebApplication.CreateBuilder(args);

// --- Service Configuration ---

// 1. Database and Repository Layer
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<PaperlessDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();

// 2. Business Logic Layer
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<Paperless.RestAPI.BL.Mappers.MappingProfile>();
});

// 3. API Controller Layer & Swagger
builder.Services.AddControllers().AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
    options.IncludeXmlComments(xmlPath);
});

// 4. Messaging (RabbitMQ)
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>(); // Publisher as a singleton
builder.Services.AddHostedService<RabbitMqConsumer>(); // Consumer as a long-running background service


//builder.Services.AddSingleton<RabbitMqPublisher>();
//builder.Services.AddHostedService<RabbitMqConsumer>();
//builder.Services.Configure<RabbitMqOptions>(
//    builder.Configuration.GetSection("RabbitMq"));

var app = builder.Build();

// --- HTTP Request Pipeline Configuration ---

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    // In development, seed the database with initial data.
    DatabaseSeeder.SeedDatabase(app.Services);
}

using (var scope = app.Services.CreateScope())
{
    var publisher = scope.ServiceProvider.GetRequiredService<RabbitMqPublisher>();
    await publisher.InitializeAsync();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        if (context.Response.ContentType != null && context.Response.ContentType.StartsWith("application/json"))
        {
            context.Response.Headers.Append("Content-Type", "; charset=utf-8");
        }
        return Task.CompletedTask;
    });
    await next();
});
app.MapControllers();
// --- Application Startup Tasks ---

// Initialize the RabbitMQ publisher on application startup.
try
{
    var rabbitMqPublisher = app.Services.GetRequiredService<IRabbitMqPublisher>();
    if (rabbitMqPublisher is RabbitMqPublisher publisher)
    {
        await publisher.InitializeAsync();
    }
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogCritical(ex, "Could not initialize RabbitMQ Publisher. The application will now stop.");
    throw; // Re-throw to fail fast if RabbitMQ is critical for startup.
}
app.Run();