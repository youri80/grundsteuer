using System.Xml.Linq;
using System.Xml.Schema;
using GrundsteuerPortal.Elster.Api.Contracts;

namespace GrundsteuerPortal.Elster.Api.Services;

/// <summary>
/// Prüft das erzeugte XML gegen das amtliche ELSTER-Fachschema der jeweiligen Datenart.
///
/// Die XSD liegen als Betriebsmittel neben der Anwendung (<c>Schemas/</c>). Fehlt ein Schema, ist
/// das ein Konfigurationsfehler und kein Grund, ungeprüft zu senden - deshalb wird der Vorgang
/// abgelehnt, nicht durchgewunken.
/// </summary>
public sealed class ElsterSchemaPruefer
{
    private readonly Dictionary<string, XmlSchemaSet> _schemata = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<ElsterSchemaPruefer> _logger;

    public ElsterSchemaPruefer(ILogger<ElsterSchemaPruefer> logger, IConfiguration configuration)
    {
        _logger = logger;

        var verzeichnis = configuration["Elster:SchemaVerzeichnis"];
        if (string.IsNullOrWhiteSpace(verzeichnis))
            verzeichnis = Path.Combine(AppContext.BaseDirectory, "Schemas");

        if (!Directory.Exists(verzeichnis))
        {
            _logger.LogWarning("Schemaverzeichnis {Verzeichnis} fehlt - es kann nicht validiert werden.", verzeichnis);
            return;
        }

        foreach (var datei in Directory.EnumerateFiles(verzeichnis, "*.xsd"))
        {
            // Dateiname "GrundsteuerHE-2.xsd" → Datenart "GrundsteuerHE".
            var datenArt = Path.GetFileName(datei).Split('-')[0];

            try
            {
                var set = new XmlSchemaSet();
                set.Add(null, datei);
                set.Compile();
                _schemata[datenArt] = set;
            }
            catch (XmlSchemaException ex)
            {
                _logger.LogError(ex, "Schema {Datei} ist nicht verwendbar.", datei);
            }
        }

        _logger.LogInformation("ELSTER-Schemata geladen: {Datenarten}", string.Join(", ", _schemata.Keys.Order()));
    }

    public IReadOnlyCollection<string> Datenarten => _schemata.Keys;

    /// <summary>
    /// Validiert die Fachdaten (E88) eines vollständigen Umschlags. Geprüft wird bewusst nur der
    /// Fachdatenteil: der Umschlag hat ein eigenes Schema, das ERiC selbst prüft.
    /// </summary>
    public IReadOnlyList<ElsterFeldHinweis> Pruefe(string datenArt, string xml)
    {
        if (!_schemata.TryGetValue(datenArt, out var schemata))
        {
            return new List<ElsterFeldHinweis>
            {
                new()
                {
                    Meldung = $"Für die Datenart {datenArt} liegt kein Schema vor - die API kann das XML nicht prüfen.",
                    Schwere = "Fehler"
                }
            };
        }

        var dokument = XDocument.Parse(xml);
        var fachdaten = dokument.Descendants().FirstOrDefault(e => e.Name.LocalName == "E88");
        if (fachdaten is null)
        {
            return new List<ElsterFeldHinweis>
            {
                new() { Meldung = "Das erzeugte XML enthält keine Fachdaten (E88).", Schwere = "Fehler" }
            };
        }

        var fehler = new List<ElsterFeldHinweis>();
        new XDocument(new XElement(fachdaten)).Validate(schemata, (_, e) =>
            fehler.Add(new ElsterFeldHinweis
            {
                Meldung = e.Message,
                Schwere = e.Severity == XmlSeverityType.Error ? "Fehler" : "Warnung"
            }));

        return fehler;
    }
}
