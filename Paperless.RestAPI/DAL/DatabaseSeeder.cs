namespace Paperless.RestAPI.DAL
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Logging;
    using Paperless.RestAPI.DAL;
    using Paperless.RestAPI.Models;

    public static class DatabaseSeeder
    {
        public static void SeedDatabase(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var scopedProvider = scope.ServiceProvider;

            var logger = scopedProvider.GetRequiredService<ILogger<Program>>();
            try
            {
                var db = scopedProvider.GetRequiredService<PaperlessDbContext>();
                // Apply migrations
                //db.Database.Migrate();

                if (!db.Documents.Any())
                {
                    db.Documents.AddRange(
                        new Document
                        {
                            Id = Guid.NewGuid(),
                            Title = "Jahresbericht 2025 – Müller & Partner GmbH",
                            Content = @"Das Geschäftsjahr 2025 war für die Müller & Partner GmbH geprägt von Stabilität, Innovation und gezieltem Wachstum in allen Unternehmensbereichen. Trotz der anhaltenden Herausforderungen durch volatile Lieferketten und steigende Energiekosten konnte das Unternehmen seine Marktposition weiter ausbauen. Der Gesamtumsatz stieg im Vergleich zum Vorjahr um 12 %, während die operative Marge auf 8,4 % zunahm.

Besonders erfolgreich entwickelte sich die neue Produktsparte „SmartTools“, deren Absatz im ersten Halbjahr die Erwartungen um mehr als das Doppelte übertraf. Durch Investitionen in nachhaltige Produktionsverfahren und eine modernisierte IT-Infrastruktur gelang es, die Energieeffizienz zu verbessern und gleichzeitig die Produktionszeiten zu verkürzen.

Im Personalbereich wurde ein Fokus auf Mitarbeiterbindung und Weiterbildung gelegt. Das interne Fortbildungsprogramm wurde um digitale Schulungsmodule erweitert, wodurch die Teilnahmequote auf über 90 % anstieg. Zudem wurde das neue hybride Arbeitsmodell positiv angenommen und trägt zu einer höheren Zufriedenheit bei den Beschäftigten bei.

Der Ausblick für das kommende Jahr ist vorsichtig optimistisch. Geplant sind weitere Investitionen in Forschung & Entwicklung sowie der Ausbau internationaler Partnerschaften. Ziel bleibt, langfristig nachhaltiges Wachstum zu sichern und die Innovationskraft des Unternehmens zu stärken.

Abschließend bedankt sich die Geschäftsführung bei allen Mitarbeiterinnen und Mitarbeitern, Kunden und Partnern für ihr Engagement und Vertrauen. Nur durch ihre Unterstützung konnte Müller & Partner GmbH die gesteckten Ziele erreichen und mit Zuversicht in die Zukunft blicken.",
                            CreatedAt = DateTime.UtcNow
                        },
                        new Document
                        {
                            Id = Guid.NewGuid(),
                            Title = "Benutzerhandbuch – Dokumentenverwaltungssystem „Paperless v2.0“",
                            Content = @"Dieses Handbuch beschreibt die Installation, Konfiguration und Nutzung des Dokumentenverwaltungssystems Paperless v2.0. Ziel der Software ist es, papierbasierte Prozesse zu digitalisieren und die Verwaltung von Dokumenten effizienter zu gestalten.

Nach erfolgreicher Installation über das Setup-Programm kann der Benutzer über den Webbrowser auf die Oberfläche zugreifen. Der Login erfolgt mittels Benutzername und Passwort, wobei Mehrfaktor-Authentifizierung optional aktiviert werden kann. Nach dem Login erscheint das Dashboard, das eine Übersicht aller hochgeladenen Dokumente, Suchfunktionen sowie einen Schnellzugriff auf zuletzt verwendete Dateien bietet.

Über die Schaltfläche „Dokument hochladen“ können Dateien im PDF-Format hinzugefügt werden. Dabei lassen sich optional Titel, Kategorien und Schlagwörter vergeben, um die spätere Suche zu erleichtern. Alle Dokumente werden automatisch indiziert, sodass Inhalte per Volltextsuche gefunden werden können.

Administratoren haben Zugriff auf erweiterte Funktionen, darunter die Benutzerverwaltung, Zugriffsrechte und automatisierte Workflows. Zudem kann das System mit externen Speicherdiensten wie OneDrive oder Google Drive verbunden werden.

Im Fehlerfall werden Meldungen protokolliert und können über das integrierte Log-Modul eingesehen werden. Für Support-Anfragen steht ein separater Diagnosemodus zur Verfügung, der Systeminformationen exportiert.

Durch regelmäßige Backups und verschlüsselte Datenübertragung stellt Paperless v2.0 sicher, dass vertrauliche Informationen jederzeit geschützt bleiben.",
                            CreatedAt = DateTime.UtcNow
                        }
                    );
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while migrating or seeding the database.");
                throw;
            }
        }
    }

}
