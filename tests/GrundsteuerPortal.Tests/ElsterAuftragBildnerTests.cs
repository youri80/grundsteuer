using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.ElsterApi;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Prüft den ELSTER-Auftrag, den das Portal an die API schickt - die Grundlage der JSON-Vorschau
/// im letzten Wizard-Schritt. Wenn hier etwas falsch ist, zeigt die Oberfläche etwas anderes an
/// als übertragen wird.
/// </summary>
public class ElsterAuftragBildnerTests
{
    [Fact]
    public void OrdnungskriteriumFolgtDemBundesland()
    {
        var hessen = ElsterAuftragBildner.Bilde(Meldung(Bundesland.Hessen));
        Assert.Equal("HE", hessen.Erklaerung.Bundesland);
        Assert.Equal("A", hessen.Erklaerung.Ordnungsbegriff.Art);
        Assert.Equal("11210815081500000", hessen.Erklaerung.Ordnungsbegriff.Wert);

        var hamburg = ElsterAuftragBildner.Bilde(Meldung(Bundesland.Hamburg));
        Assert.Equal("S", hamburg.Erklaerung.Ordnungsbegriff.Art);
        Assert.Equal("2216001600010", hamburg.Erklaerung.Ordnungsbegriff.Wert);
    }

    [Fact]
    public void EigentumsanteilWirdAlsBruchUebertragen()
    {
        var meldung = Meldung(Bundesland.Hessen);
        meldung.Eigentuemer[0].Anteil = 0.5m;
        meldung.Eigentuemer[1].Anteil = 0.5m;

        var auftrag = ElsterAuftragBildner.Bilde(meldung);

        Assert.Equal(1, auftrag.Eigentuemer[0].Anteil.Zaehler);
        Assert.Equal(2, auftrag.Eigentuemer[0].Anteil.Nenner);
    }

    [Fact]
    public void ExakterBruchHatVorrangVorDemDezimalwert()
    {
        var meldung = Meldung(Bundesland.Hessen);
        meldung.Eigentuemer[0].Anteil = 0.3333m;   // gerundeter Dezimalwert
        meldung.Eigentuemer[0].AnteilZaehler = 1;  // exakt bekannt
        meldung.Eigentuemer[0].AnteilNenner = 3;

        var auftrag = ElsterAuftragBildner.Bilde(meldung);

        Assert.Equal(1, auftrag.Eigentuemer[0].Anteil.Zaehler);
        Assert.Equal(3, auftrag.Eigentuemer[0].Anteil.Nenner);
    }

    [Fact]
    public void PlatzhalterIdNrWirdNichtUebertragen()
    {
        var meldung = Meldung(Bundesland.Hessen);
        meldung.Eigentuemer[0].IdNummer = "…471"; // so steht sie nach dem Speichern in der Datenbank

        var auftrag = ElsterAuftragBildner.Bilde(meldung);
        var json = ElsterAuftragJson.Serialisiere(auftrag);

        Assert.Null(auftrag.Eigentuemer[0].IdNr);
        Assert.DoesNotContain("…", json);
        // Der zweite Eigentümer behält seine echte Nummer.
        Assert.Equal("11234567890", auftrag.Eigentuemer[1].IdNr);
    }

    [Fact]
    public void DasZertifikatIstNichtTeilDerVorschau()
    {
        var json = ElsterAuftragJson.Serialisiere(ElsterAuftragBildner.Bilde(Meldung(Bundesland.Hessen)));

        Assert.Null(ElsterAuftragBildner.Bilde(Meldung(Bundesland.Hessen)).Zertifikat);
        Assert.DoesNotContain("zertifikat", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pfx", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pin", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void JsonIstCamelCaseUndOhneLeereFelder()
    {
        var json = ElsterAuftragJson.Serialisiere(ElsterAuftragBildner.Bilde(Meldung(Bundesland.Hessen)));

        Assert.Contains("\"schemaVersion\"", json);
        Assert.Contains("\"clientReferenz\"", json);
        Assert.Contains("\"flurstuecke\"", json);
        Assert.Contains("\"bundesland\": \"HE\"", json);
        // Straßennamen bleiben lesbar (kein \u00df/\\u00e4).
        Assert.Contains("Hauptstraße", json);
        // Leere Felder werden weggelassen, nicht als null serialisiert.
        Assert.DoesNotContain("\"steuernummer\": null", json);
    }

    [Fact]
    public void AuftragUeberlebtDenRoundtrip()
    {
        var auftrag = ElsterAuftragBildner.Bilde(Meldung(Bundesland.Bayern));
        var wieder = ElsterAuftragJson.Deserialisiere(ElsterAuftragJson.Serialisiere(auftrag));

        Assert.NotNull(wieder);
        Assert.Equal(auftrag.ClientReferenz, wieder!.ClientReferenz);
        Assert.Equal(auftrag.Erklaerung.Bundesland, wieder.Erklaerung.Bundesland);
        Assert.Equal(auftrag.Grundstueck.Flurstuecke.Count, wieder.Grundstueck.Flurstuecke.Count);
        Assert.Equal(auftrag.Eigentuemer.Count, wieder.Eigentuemer.Count);
        Assert.Equal(auftrag.Gebaeude!.Bodenrichtwert, wieder.Gebaeude!.Bodenrichtwert);
    }

    [Fact]
    public void FlurstueckeWerdenVollstaendigUebernommen()
    {
        var meldung = Meldung(Bundesland.Bayern);

        var auftrag = ElsterAuftragBildner.Bilde(meldung);

        Assert.Equal(2, auftrag.Grundstueck.Flurstuecke.Count);
        Assert.Equal(412m, auftrag.Grundstueck.Flurstuecke[0].FlaecheM2);
        Assert.Equal("143", auftrag.Grundstueck.Flurstuecke[1].Zaehler);
        Assert.Null(auftrag.Grundstueck.Flurstuecke[1].Nenner);
    }

    [Fact]
    public void GrundsteuerAWirdMitBetriebUndNutzungenUebertragen()
    {
        var meldung = Meldung(Bundesland.Hessen);
        meldung.Grundstuecksart = GrundsteuerPortal.Core.Domain.Grundstuecksart.LandForstwirtschaft;
        meldung.Landwirtschaft = new GrundsteuerPortal.Core.Api.LandwirtschaftDto
        {
            EigentumsflaecheM2 = 150_000m,
            VerpachteteFlaecheM2 = 20_000m,
            ZugepachteteFlaecheM2 = 5_000m,
            Tierbestand =
            {
                new GrundsteuerPortal.Core.Api.TierbestandDto
                {
                    Art = GrundsteuerPortal.Core.Domain.TierartLuF.Kuehe, Anzahl = 60
                }
            }
        };
        meldung.Flurstuecke[0].Nutzungen.Add(new GrundsteuerPortal.Core.Api.NutzungDto
        {
            Art = GrundsteuerPortal.Core.Domain.NutzungsartLuF.Landwirtschaft,
            FlaecheM2 = 100_000m,
            Ertragsmesszahl = 45
        });

        var auftrag = ElsterAuftragBildner.Bilde(meldung);
        var json = ElsterAuftragJson.Serialisiere(auftrag);

        Assert.Equal("LandForstwirtschaft", auftrag.Grundstueck.Art);
        Assert.NotNull(auftrag.Landwirtschaft);
        Assert.Equal(150_000m, auftrag.Landwirtschaft!.EigentumsflaecheM2);
        Assert.Single(auftrag.Landwirtschaft.Tierbestand);
        Assert.Single(auftrag.Grundstueck.Flurstuecke[0].Nutzungen);
        Assert.Contains("\"landwirtschaft\"", json);
        Assert.Contains("\"nutzungen\"", json);
    }

    [Fact]
    public void BeimGrundvermoegenGibtEsKeinenBetriebsblock()
    {
        var auftrag = ElsterAuftragBildner.Bilde(Meldung(Bundesland.Hessen));

        Assert.Null(auftrag.Landwirtschaft);
        Assert.DoesNotContain("landwirtschaft", ElsterAuftragJson.Serialisiere(auftrag));
    }

    private static GrundsteuerMeldungDto Meldung(Bundesland land) => new()
    {
        Id = Guid.Parse("3f1c9d2e-0000-4000-8000-000000000001"),
        Bundesland = land,
        Erklaerungsart = Erklaerungsart.Erstmalig,
        Hauptfeststellungszeitpunkt = 2022,
        Bundesfinanzamtsnummer = "2601",
        FinanzamtName = "Finanzamt Musterstadt",
        Aktenzeichen = "11210815081500000",
        Steuernummer = "2216001600010",
        Grundstuecksart = Grundstuecksart.Einfamilienhaus,
        Gemarkung = "Echzell",
        Flur = "7",
        Grundbuchblatt = "4711",
        Grundstuecksflaeche = 612m,
        Wohnflaeche = 128m,
        Nutzflaeche = 24m,
        Baujahr = 1978,
        Bodenrichtwert = 230m,
        Lage = new AdresseDto
        {
            Strasse = "Hauptstraße", Hausnummer = "12", Postleitzahl = "61209", Ort = "Echzell"
        },
        Flurstuecke =
        {
            new FlurstueckDto { Gemarkung = "Echzell", Flur = "7", Zaehler = "142", Nenner = "3", Flaeche = 412m },
            new FlurstueckDto { Gemarkung = "Echzell", Flur = "7", Zaehler = "143", Flaeche = 200m }
        },
        Eigentuemer =
        {
            new EigentuemerDto
            {
                Art = EigentuemerArt.NatuerlichePerson, Anrede = Anrede.Frau,
                Vorname = "Lyra", Name = "Lange", IdNummer = "02476291358",
                Geburtsdatum = new DateTime(1980, 5, 17), Anteil = 0.5m,
                Strasse = "Hauptstraße", Hausnummer = "12", Postleitzahl = "61209", Ort = "Echzell"
            },
            new EigentuemerDto
            {
                Art = EigentuemerArt.NatuerlichePerson, Anrede = Anrede.Herr,
                Vorname = "Jonas", Name = "Lange", IdNummer = "11234567890",
                Geburtsdatum = new DateTime(1979, 3, 2), Anteil = 0.5m,
                Strasse = "Hauptstraße", Hausnummer = "12", Postleitzahl = "61209", Ort = "Echzell"
            }
        }
    };
}
