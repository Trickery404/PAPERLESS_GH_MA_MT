using Paperless.GenAIWorker;
using Paperless.Worker;


var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHttpClient(); // Wichtig für API Calls
builder.Services.AddHostedService<GeminiWorker>();
builder.Services.AddSingleton<ElasticSearchService>();
builder.Services.AddSingleton<IElasticClientAdapter, ElasticClientAdapter>();


var host = builder.Build();
host.Run();