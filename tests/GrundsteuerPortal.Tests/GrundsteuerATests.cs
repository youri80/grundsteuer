using System.Xml.Linq;
using System.Xml.Schema;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Elster;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Grundsteuer A: Betrieb der Land- und Forstwirtschaft. Geprüft wird die Anlage GW3 (Flurstücke und
/// Nutzungen) und GW3A (Flächen, Tierbestand) - vor allem gegen das amtliche Schema, weil dort die
/// Reihenfolge der Tierarten nicht numerisch ist.
/// </summary>
public class GrundsteuerATests
{
    public static TheoryData<string, Bundesland> Laender => new()
    {
        { "Grundsteuerwert", Bundesland.NordrheinWestfalen },
        { "GrundsteuerBW", Bundesland.BadenWuerttemberg },
        { "GrundsteuerBY", Bundesland.Bayern },
        { "GrundsteuerHE", Bundesland.Hessen },
        { "GrundsteuerHH", Bundesland.Hamburg },
        { "GrundsteuerNI", Bundesland.Niedersachsen }
    };

    [Theory]
    [MemberData(nameof(Laender))]
    public void LandwirtschaftlicheErklaerungIstSchemaValide(string datenArt, Bundesland land)
    {
        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(Meldung(land), Optionen());

        Assert.Equal(datenArt, ergebnis.DatenArt);
        var fehler = Validiere(datenArt, ergebnis.Xml);
        Assert.True(fehler.Count == 0,
            $"{datenArt}:{Environment.NewLine}{string.Join(Environment.NewLine, fehler)}");
    }

    [Fact]
    public void StattGw2WirdGw3UndGw3aErklaert()
    {
        var xml = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.NordrheinWestfalen), Optionen()).Xml;

        Assert.Contains("<GW3>", xml);
        Assert.Contains("<GW3A>", xml);
        Assert.DoesNotContain("<GW2>", xml);       // kein Grundvermögen-Vordruck
        Assert.DoesNotContain("Ang_Grundstuecksart", xml);
    }

    [Fact]
    public void HauptvordruckFuehrtBeiGrundsteuerAKeineFlurstuecke()
    {
        var dokument = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.NordrheinWestfalen), Optionen()).Dokument;
        var gw1 = dokument.Descendants().First(e => e.Name.LocalName == "GW1");

        // Art der wirtschaftlichen Einheit = 3 (Betrieb der Land- und Forstwirtschaft)
        Assert.Contains(gw1.Elements(), e => e.Name.LocalName == "Ang_Feststellung"
                                             && e.Elements().Any(f => f.Name.LocalName == "E7401310" && f.Value == "3"));
        Assert.DoesNotContain(gw1.Elements(), e => e.Name.LocalName == "Gemarkungen");
    }

    [Fact]
    public void FlaechenStehenInDerElsterNotationHektarArQuadratmeter()
    {
        var xml = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.NordrheinWestfalen), Optionen()).Xml;

        // 12 ha 34 a 56 m² = 123456; amtliche Fläche des ersten Flurstücks
        Assert.Contains("<E7402115>123456</E7402115>", xml);
        // 8 ha 00 a 00 m² Ackerland
        Assert.Contains("<E7402122>80000</E7402122>", xml);
        // Eigentumsfläche des Betriebs: 15 ha
        Assert.Contains("<E7402211>150000</E7402211>", xml);
    }

    [Fact]
    public void ErtragsmesszahlNurBeiLandwirtschaftlicherNutzung()
    {
        var dokument = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.NordrheinWestfalen), Optionen()).Dokument;
        var nutzungen = dokument.Descendants().Where(e => e.Name.LocalName == "Nutzung").ToList();

        // Nutzung 1 = Landwirtschaft (mit EMZ), Nutzung 2 = Forstwirtschaft (ohne)
        var acker = nutzungen.First(n => n.Elements().Any(e => e.Name.LocalName == "E7402121" && e.Value == "1"));
        var forst = nutzungen.First(n => n.Elements().Any(e => e.Name.LocalName == "E7402121" && e.Value == "2"));

        Assert.Contains(acker.Elements(), e => e.Name.LocalName == "E7402123");
        Assert.DoesNotContain(forst.Elements(), e => e.Name.LocalName == "E7402123");
    }

    [Fact]
    public void TierbestandStehtInDerReihenfolgeDesSchemas()
    {
        var dokument = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.NordrheinWestfalen), Optionen()).Dokument;
        var durchschnitt = dokument.Descendants().First(e => e.Name.LocalName == "Tierarten_Durchschnitt");
        var felder = durchschnitt.Elements().Select(e => e.Name.LocalName).ToList();

        // E7402250 (Legehennen aus zugekauften Junghennen) steht im Schema zwischen E7402224 und E7402225.
        Assert.Equal(new[] { "E7402224", "E7402250", "E7402234" }, felder);
    }

    [Fact]
    public void ErzeugungUndZukaufLandenInIhrenBloecken()
    {
        var dokument = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.NordrheinWestfalen), Optionen()).Dokument;

        Assert.Single(dokument.Descendants().Where(e => e.Name.LocalName == "Tierarten_Erzeugung"));
        Assert.Contains(dokument.Descendants().Where(e => e.Name.LocalName == "Zukauf"),
            e => e.Elements().Any(f => f.Name.LocalName == "E7402281"));
    }

    [Fact]
    public void SelbstbewirtschafteteFlaecheWirdBerechnet()
    {
        var xml = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.NordrheinWestfalen), Optionen()).Xml;

        // 150.000 m² Eigentum - 20.000 m² verpachtet + 5.000 m² zugepachtet = 135.000 m²
        Assert.Contains("<E7450401>135000</E7450401>", xml);
    }

    /// <summary>
    /// Referenzdatei für Grundsteuer A: zeigt im Diff, was sich an einer landwirtschaftlichen
    /// Erklärung fachlich ändert. Neu erzeugen mit ELSTER_GOLDEN_NEU=1.
    /// </summary>
    [Fact]
    public void GoldenFileGrundsteuerAStimmt()
    {
        var xml = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.Hessen), Optionen()).Xml;
        var pfad = Path.Combine(AppContext.BaseDirectory, "Elster", "Golden", "GrundsteuerA_HE.xml");

        if (Environment.GetEnvironmentVariable("ELSTER_GOLDEN_NEU") == "1")
        {
            var ziel = Path.Combine(QuellVerzeichnis(), "Golden", "GrundsteuerA_HE.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
            File.WriteAllText(ziel, xml);
            return;
        }

        Assert.True(File.Exists(pfad), $"Golden File fehlt: {pfad}");
        Assert.Equal(Normalisiere(File.ReadAllText(pfad)), Normalisiere(xml));
    }

    private static string Normalisiere(string xml) => xml.Replace("\r\n", "\n").TrimEnd();

    private static string QuellVerzeichnis()
    {
        var verzeichnis = new DirectoryInfo(AppContext.BaseDirectory);
        while (verzeichnis is not null &&
               !Directory.Exists(Path.Combine(verzeichnis.FullName, "src", "GrundsteuerPortal.Core")))
            verzeichnis = verzeichnis.Parent;

        return verzeichnis is null
            ? Path.Combine(AppContext.BaseDirectory, "Elster")
            : Path.Combine(verzeichnis.FullName, "tests", "GrundsteuerPortal.Tests", "Elster");
    }

    // ---------------------------------------------------------------------------------------------
    private static ElsterXmlOptionen Optionen() => new() { NutzdatenTicket = "golden-ticket-0001" };

    private static GrundsteuerMeldungDto Meldung(Bundesland land)
    {
        var info = BundeslandKatalog.Fuer(land);
        var meldung = new GrundsteuerMeldungDto
        {
            Id = Guid.Parse("3f1c9d2e-0000-4000-8000-000000000001"),
            Bundesland = land,
            Erklaerungsart = Erklaerungsart.Erstmalig,
            Hauptfeststellungszeitpunkt = 2022,
            Bundesfinanzamtsnummer = "2601",
            FinanzamtName = "Finanzamt Musterstadt",
            Grundstuecksart = Grundstuecksart.LandForstwirtschaft,
            Gemarkung = "Echzell",
            Grundbuchblatt = "4711",
            Lage = new AdresseDto
            {
                Strasse = "Hofweg", Hausnummer = "3", Postleitzahl = "61209", Ort = "Echzell"
            },
            Landwirtschaft = new LandwirtschaftDto
            {
                EigentumsflaecheM2 = 150_000m,
                VerpachteteFlaecheM2 = 20_000m,
                ZugepachteteFlaecheM2 = 5_000m,
                Tierbestand =
                {
                    new TierbestandDto { Art = TierartLuF.Kuehe, Anzahl = 60 },
                    new TierbestandDto { Art = TierartLuF.Legehennen, Anzahl = 400 },
                    new TierbestandDto { Art = TierartLuF.LegehennenZugekauft, Anzahl = 200 },
                    new TierbestandDto { Art = TierartLuF.Mastschweine, Anzahl = 300 },
                    new TierbestandDto { Art = TierartLuF.ZukaufLeichteFerkel, Anzahl = 120 }
                }
            }
        };

        if (info.Ordnungskriterium == Ordnungskriterium.Steuernummer)
            meldung.Steuernummer = "2216001600010";
        else
            meldung.Aktenzeichen = "11210815081500000";

        meldung.Flurstuecke.Add(new FlurstueckDto
        {
            Gemarkung = "Echzell", Gemarkungsnummer = "075001", Flur = "7", Zaehler = "142", Nenner = "3",
            Flaeche = 123_456m,
            Nutzungen =
            {
                new NutzungDto { Art = NutzungsartLuF.Landwirtschaft, FlaecheM2 = 80_000m, Ertragsmesszahl = 45 },
                new NutzungDto { Art = NutzungsartLuF.Forstwirtschaft, FlaecheM2 = 30_000m }
            }
        });

        meldung.Eigentuemer.Add(new EigentuemerDto
        {
            Art = EigentuemerArt.NatuerlichePerson,
            Anrede = Anrede.Herr,
            Vorname = "Jonas",
            Name = "Lange",
            IdNummer = "02476291358",
            Strasse = "Hofweg",
            Hausnummer = "3",
            Postleitzahl = "61209",
            Ort = "Echzell",
            Anteil = 1m
        });

        return meldung;
    }

    private static IReadOnlyList<string> Validiere(string datenArt, string xml)
    {
        var schemata = new XmlSchemaSet();
        schemata.Add(null, Path.Combine(AppContext.BaseDirectory, "Elster", "Schemas", $"{datenArt}-2.xsd"));

        var dokument = XDocument.Parse(xml);
        var fachdaten = dokument.Descendants().First(e => e.Name.LocalName == "E88");

        var fehler = new List<string>();
        new XDocument(new XElement(fachdaten)).Validate(schemata,
            (_, e) => fehler.Add($"{e.Severity}: {e.Message}"));
        return fehler;
    }
}
