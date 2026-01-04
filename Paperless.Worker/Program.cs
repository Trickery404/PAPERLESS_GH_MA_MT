using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Paperless.Worker;

// Erstellt einen "Host", der unsere Anwendung verwaltet
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<ElasticSearchService>();
builder.Services.AddSingleton<IElasticClientAdapter, ElasticClientAdapter>();
// Hier registrieren wir unseren OCR Worker als Service, der im Hintergrund laufen soll
builder.Services.AddHostedService<OcrWorker>();

var host = builder.Build();
// Startet die Anwendung und hält sie am Laufen
host.Run();