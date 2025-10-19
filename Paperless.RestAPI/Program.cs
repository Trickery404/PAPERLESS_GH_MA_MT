using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.BL.Services;
using Paperless.RestAPI.DAL;
using Paperless.RestAPI.DAL.Repositories;
using Paperless.Messaging;

var builder = WebApplication.CreateBuilder(args);


var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<PaperlessDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
// Add services to the container.

builder.Services.AddScoped<IDocumentService, DocumentService>();

builder.Services.AddAutoMapper(cfg =>
{
    // Here we register the mapping profile
    cfg.AddProfile<Paperless.RestAPI.BL.Mappers.MappingProfile>();
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Swagger reads XML comments with this line
    var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
    options.IncludeXmlComments(xmlPath);
});

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
builder.Services.AddHostedService<RabbitMqConsumer>();


//RabbitMq
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddHostedService<RabbitMqConsumer>();
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMq"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//Seed database
DatabaseSeeder.SeedDatabase(app.Services);

// --- Initialise RabbitMq ---
using (var scope = app.Services.CreateScope())
{
    var publisher = scope.ServiceProvider.GetRequiredService<RabbitMqPublisher>();
    await publisher.InitializeAsync(); //Start connection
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
try
{
    var rabbitMqPublisher = app.Services.GetRequiredService<IRabbitMqPublisher>();
    // Wir müssen die konkrete Implementierung anfordern, um InitializeAsync aufzurufen
    if (rabbitMqPublisher is RabbitMqPublisher publisher)
    {
        await publisher.InitializeAsync();
    }
}
catch (Exception ex)
{
    // Logge den Fehler und beende die Anwendung ggf., wenn RabbitMQ kritisch ist
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogCritical(ex, "Could not initialize RabbitMQ Publisher. The application will now stop.");
    // Environment.Exit(-1); // optional: Anwendung hart beenden
    throw; // Wirft die Exception, was den Startprozess abbricht
}
app.Run();