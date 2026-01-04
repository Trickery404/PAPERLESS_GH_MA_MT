using Paperless.ImportWorker;

var builder = Host.CreateApplicationBuilder(args);

// HTTP Client registrieren
builder.Services.AddHttpClient(); 
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();