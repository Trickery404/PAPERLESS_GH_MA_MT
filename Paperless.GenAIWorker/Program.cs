using Paperless.GenAIWorker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHttpClient(); // Wichtig für API Calls
builder.Services.AddHostedService<GeminiWorker>();

var host = builder.Build();
host.Run();