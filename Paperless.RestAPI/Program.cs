using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Paperless.RestAPI.BL.Interfaces;
using Paperless.RestAPI.BL.Services;
using Paperless.RestAPI.DAL; // Namespace zu deinem DbContext
using Paperless.RestAPI.DAL.Repositories;
using Paperless.RestAPI.Infrastructure.RabbitMq;
using Paperless.RestAPI.Models;

var builder = WebApplication.CreateBuilder(args);


var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<PaperlessDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
// Add services to the container.

builder.Services.AddScoped<IDocumentService, DocumentService>();

builder.Services.AddAutoMapper(cfg =>
{
    // Hier registrieren wir unser Mapping-Profil explizit.
    // Passe den Namespace an, falls deiner abweicht.
    cfg.AddProfile<Paperless.RestAPI.BL.Mappers.MappingProfile>();
});

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Diese Zeilen sorgen dafür, dass Swagger die XML-Kommentare aus dem Projekt liest
    var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
    options.IncludeXmlComments(xmlPath);
});
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddHostedService<RabbitMqConsumer>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<PaperlessDbContext>();
        // 1. ZUERST die Migration ausführen
        db.Database.Migrate();

        // 2. DANACH die Daten seeden (nur wenn die DB leer ist)
        if (!db.Documents.Any())
        {
            // Dein Code zum Hinzufügen von Beispieldaten...
            db.Documents.AddRange(
            new Document
            {
                Id = Guid.NewGuid(),
                Title = "Jahresbericht 2025 – Müller & Partner GmbH",
                Content = "Das Geschäftsjahr 2025 war für die Müller & Partner GmbH geprägt von Stabilität, Innovation und gezieltem Wachstum in allen Unternehmensbereichen. Trotz der anhaltenden Herausforderungen durch volatile Lieferketten und steigende Energiekosten konnte das Unternehmen seine Marktposition weiter ausbauen. Der Gesamtumsatz stieg im Vergleich zum Vorjahr um 12 %, während die operative Marge auf 8,4 % zunahm.\r\n\r\nBesonders erfolgreich entwickelte sich die neue Produktsparte „SmartTools“, deren Absatz im ersten Halbjahr die Erwartungen um mehr als das Doppelte übertraf. Durch Investitionen in nachhaltige Produktionsverfahren und eine modernisierte IT-Infrastruktur gelang es, die Energieeffizienz zu verbessern und gleichzeitig die Produktionszeiten zu verkürzen.\r\n\r\nIm Personalbereich wurde ein Fokus auf Mitarbeiterbindung und Weiterbildung gelegt. Das interne Fortbildungsprogramm wurde um digitale Schulungsmodule erweitert, wodurch die Teilnahmequote auf über 90 % anstieg. Zudem wurde das neue hybride Arbeitsmodell positiv angenommen und trägt zu einer höheren Zufriedenheit bei den Beschäftigten bei.\r\n\r\nDer Ausblick für das kommende Jahr ist vorsichtig optimistisch. Geplant sind weitere Investitionen in Forschung & Entwicklung sowie der Ausbau internationaler Partnerschaften. Ziel bleibt, langfristig nachhaltiges Wachstum zu sichern und die Innovationskraft des Unternehmens zu stärken.\r\n\r\nAbschließend bedankt sich die Geschäftsführung bei allen Mitarbeiterinnen und Mitarbeitern, Kunden und Partnern für ihr Engagement und Vertrauen. Nur durch ihre Unterstützung konnte Müller & Partner GmbH die gesteckten Ziele erreichen und mit Zuversicht in die Zukunft blicken.",
                CreatedAt = DateTime.UtcNow
            },
            new Document
            {
                Id = Guid.NewGuid(),
                Title = "Benutzerhandbuch – Dokumentenverwaltungssystem „Paperless v2.0“",
                Content = "Dieses Handbuch beschreibt die Installation, Konfiguration und Nutzung des Dokumentenverwaltungssystems Paperless v2.0. Ziel der Software ist es, papierbasierte Prozesse zu digitalisieren und die Verwaltung von Dokumenten effizienter zu gestalten.\r\n\r\nNach erfolgreicher Installation über das Setup-Programm kann der Benutzer über den Webbrowser auf die Oberfläche zugreifen. Der Login erfolgt mittels Benutzername und Passwort, wobei Mehrfaktor-Authentifizierung optional aktiviert werden kann. Nach dem Login erscheint das Dashboard, das eine Übersicht aller hochgeladenen Dokumente, Suchfunktionen sowie einen Schnellzugriff auf zuletzt verwendete Dateien bietet.\r\n\r\nÜber die Schaltfläche „Dokument hochladen“ können Dateien im PDF-Format hinzugefügt werden. Dabei lassen sich optional Titel, Kategorien und Schlagwörter vergeben, um die spätere Suche zu erleichtern. Alle Dokumente werden automatisch indiziert, sodass Inhalte per Volltextsuche gefunden werden können.\r\n\r\nAdministratoren haben Zugriff auf erweiterte Funktionen, darunter die Benutzerverwaltung, Zugriffsrechte und automatisierte Workflows. Zudem kann das System mit externen Speicherdiensten wie OneDrive oder Google Drive verbunden werden.\r\n\r\nIm Fehlerfall werden Meldungen protokolliert und können über das integrierte Log-Modul eingesehen werden. Für Support-Anfragen steht ein separater Diagnosemodus zur Verfügung, der Systeminformationen exportiert.\r\n\r\nDurch regelmäßige Backups und verschlüsselte Datenübertragung stellt Paperless v2.0 sicher, dass vertrauliche Informationen jederzeit geschützt bleiben.",
                CreatedAt = DateTime.UtcNow
            }
            );
            db.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        // Optional aber empfohlen: Loggen, falls Migration/Seeding fehlschlägt
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating or seeding the database.");
    }
}

/*
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaperlessDbContext>();

    // Prüfen, ob die Datenbank schon Daten enthält
    if (!db.Documents.Any())
    {
        db.Documents.AddRange(
            new Document
            {
                Id = Guid.NewGuid(),
                Title = "Jahresbericht 2025 – Müller & Partner GmbH",
                Content = "Das Geschäftsjahr 2025 war für die Müller & Partner GmbH geprägt von Stabilität, Innovation und gezieltem Wachstum in allen Unternehmensbereichen. Trotz der anhaltenden Herausforderungen durch volatile Lieferketten und steigende Energiekosten konnte das Unternehmen seine Marktposition weiter ausbauen. Der Gesamtumsatz stieg im Vergleich zum Vorjahr um 12 %, während die operative Marge auf 8,4 % zunahm.\r\n\r\nBesonders erfolgreich entwickelte sich die neue Produktsparte „SmartTools“, deren Absatz im ersten Halbjahr die Erwartungen um mehr als das Doppelte übertraf. Durch Investitionen in nachhaltige Produktionsverfahren und eine modernisierte IT-Infrastruktur gelang es, die Energieeffizienz zu verbessern und gleichzeitig die Produktionszeiten zu verkürzen.\r\n\r\nIm Personalbereich wurde ein Fokus auf Mitarbeiterbindung und Weiterbildung gelegt. Das interne Fortbildungsprogramm wurde um digitale Schulungsmodule erweitert, wodurch die Teilnahmequote auf über 90 % anstieg. Zudem wurde das neue hybride Arbeitsmodell positiv angenommen und trägt zu einer höheren Zufriedenheit bei den Beschäftigten bei.\r\n\r\nDer Ausblick für das kommende Jahr ist vorsichtig optimistisch. Geplant sind weitere Investitionen in Forschung & Entwicklung sowie der Ausbau internationaler Partnerschaften. Ziel bleibt, langfristig nachhaltiges Wachstum zu sichern und die Innovationskraft des Unternehmens zu stärken.\r\n\r\nAbschließend bedankt sich die Geschäftsführung bei allen Mitarbeiterinnen und Mitarbeitern, Kunden und Partnern für ihr Engagement und Vertrauen. Nur durch ihre Unterstützung konnte Müller & Partner GmbH die gesteckten Ziele erreichen und mit Zuversicht in die Zukunft blicken.",
                CreatedAt = DateTime.UtcNow
            },
            new Document
            {
                Id = Guid.NewGuid(),
                Title = "Benutzerhandbuch – Dokumentenverwaltungssystem „Paperless v2.0“",
                Content = "Dieses Handbuch beschreibt die Installation, Konfiguration und Nutzung des Dokumentenverwaltungssystems Paperless v2.0. Ziel der Software ist es, papierbasierte Prozesse zu digitalisieren und die Verwaltung von Dokumenten effizienter zu gestalten.\r\n\r\nNach erfolgreicher Installation über das Setup-Programm kann der Benutzer über den Webbrowser auf die Oberfläche zugreifen. Der Login erfolgt mittels Benutzername und Passwort, wobei Mehrfaktor-Authentifizierung optional aktiviert werden kann. Nach dem Login erscheint das Dashboard, das eine Übersicht aller hochgeladenen Dokumente, Suchfunktionen sowie einen Schnellzugriff auf zuletzt verwendete Dateien bietet.\r\n\r\nÜber die Schaltfläche „Dokument hochladen“ können Dateien im PDF-Format hinzugefügt werden. Dabei lassen sich optional Titel, Kategorien und Schlagwörter vergeben, um die spätere Suche zu erleichtern. Alle Dokumente werden automatisch indiziert, sodass Inhalte per Volltextsuche gefunden werden können.\r\n\r\nAdministratoren haben Zugriff auf erweiterte Funktionen, darunter die Benutzerverwaltung, Zugriffsrechte und automatisierte Workflows. Zudem kann das System mit externen Speicherdiensten wie OneDrive oder Google Drive verbunden werden.\r\n\r\nIm Fehlerfall werden Meldungen protokolliert und können über das integrierte Log-Modul eingesehen werden. Für Support-Anfragen steht ein separater Diagnosemodus zur Verfügung, der Systeminformationen exportiert.\r\n\r\nDurch regelmäßige Backups und verschlüsselte Datenübertragung stellt Paperless v2.0 sicher, dass vertrauliche Informationen jederzeit geschützt bleiben.",
                CreatedAt = DateTime.UtcNow
            }
        );

        db.SaveChanges();
    }
}
*/
// --- RABBITMQ INITIALISIEREN ---
using (var scope = app.Services.CreateScope())
{
    var publisher = scope.ServiceProvider.GetRequiredService<RabbitMqPublisher>();
    await publisher.InitializeAsync(); // <- hier wird die Verbindung aufgebaut
}
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

//using (var scope = app.Services.CreateScope())
//{
//    var db = scope.ServiceProvider.GetRequiredService<PaperlessDbContext>();
//    db.Database.Migrate();
//}

app.Run();
