using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Validation;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Hält die Modellzuordnung und die daraus abgeleitete Feldsteuerung fest.
///
/// Grundlage: Länderöffnungsklausel zum BewG. Eigene Modelle fahren Baden-Württemberg (modifiziertes
/// Bodenwertmodell), Bayern (wertunabhängiges Flächenmodell), Hamburg (Wohnlagenmodell), Hessen
/// (Flächen-Faktor-Verfahren) und Niedersachsen (Flächen-Lage-Modell). Alle übrigen Länder - auch
/// <b>Nordrhein-Westfalen</b> - rechnen nach dem Bundesmodell; Sachsen und das Saarland lediglich mit
/// eigenen Steuermesszahlen.
///
/// Die Feldsteuerung folgt daraus: Ein Feld darf nur dort Pflicht sein, wo es in die Erklärung
/// eingeht. Der Test schlägt fehl, sobald ein Land einem falschen Modell zugeordnet oder ein Feld
/// modellunabhängig verlangt wird.
/// </summary>
public class BundeslandKatalogTests
{
    private static readonly Dictionary<Bundesland, GrundsteuerModell> EigeneModelle = new()
    {
        [Bundesland.BadenWuerttemberg] = GrundsteuerModell.ModifiziertesBodenwertmodell,
        [Bundesland.Bayern] = GrundsteuerModell.WertunabhaengigesFlaechenmodell,
        [Bundesland.Hamburg] = GrundsteuerModell.Wohnlagenmodell,
        [Bundesland.Hessen] = GrundsteuerModell.FlaechenFaktorVerfahren,
        [Bundesland.Niedersachsen] = GrundsteuerModell.FlaechenLageModell
    };

    [Fact]
    public void AlleBundeslaender_HabenDasKorrekteModell()
    {
        foreach (var land in Enum.GetValues<Bundesland>())
        {
            var erwartet = EigeneModelle.TryGetValue(land, out var eigenes)
                ? eigenes
                : GrundsteuerModell.Bundesmodell;

            Assert.Equal(erwartet, BundeslandKatalog.Fuer(land).Modell);
        }

        // Der in der Prüfung genannte Fall: Nordrhein-Westfalen ist Bundesmodell.
        var nrw = BundeslandKatalog.Fuer(Bundesland.NordrheinWestfalen);
        Assert.Equal(GrundsteuerModell.Bundesmodell, nrw.Modell);
        Assert.True(nrw.BrauchtBodenrichtwert);
        Assert.True(nrw.BrauchtBaujahr);
    }

    [Fact]
    public void Feldsteuerung_FolgtDemModell()
    {
        foreach (var land in Enum.GetValues<Bundesland>())
        {
            var info = BundeslandKatalog.Fuer(land);
            var istBundesmodell = info.Modell == GrundsteuerModell.Bundesmodell;

            // Bodenrichtwert: Pflicht nur im Bundesmodell und in BW (dort einzige Bewertungsgrundlage).
            Assert.Equal(istBundesmodell || info.Modell == GrundsteuerModell.ModifiziertesBodenwertmodell,
                info.BrauchtBodenrichtwert);

            // Hessen/Niedersachsen: nur Vorschau des Lagefaktors, nicht Erklärungsinhalt.
            Assert.Equal(info.Modell is GrundsteuerModell.FlaechenFaktorVerfahren
                    or GrundsteuerModell.FlaechenLageModell,
                info.BrauchtBodenrichtwertFuerVorschau);

            // Baujahr und Vergünstigungen sind nur im Bundesmodell erklärungsrelevant.
            Assert.Equal(istBundesmodell, info.BrauchtBaujahr);
            Assert.Equal(istBundesmodell, info.BrauchtVerguenstigungen);

            // Gebäudeflächen: überall außer im reinen Bodenwertmodell.
            Assert.Equal(info.Modell != GrundsteuerModell.ModifiziertesBodenwertmodell,
                info.BrauchtGebaeudeflaechen);

            // Wohnlage: nur Hamburg.
            Assert.Equal(info.Modell == GrundsteuerModell.Wohnlagenmodell, info.BrauchtWohnlage);
        }
    }

    [Fact]
    public void Bundesmodell_VerlangtBodenrichtwert()
    {
        var meldung = Beispiel(Bundesland.NordrheinWestfalen, "40217", "Düsseldorf");

        var ohneBrw = MeldungsValidator.PruefeAlles(meldung);
        Assert.Contains(ohneBrw, h => h.Feld == nameof(meldung.Bodenrichtwert)
                                      && h.Schwere == HinweisSchwere.Fehler);

        meldung.Bodenrichtwert = 620m;
        var mitBrw = MeldungsValidator.PruefeAlles(meldung);
        Assert.DoesNotContain(mitBrw, h => h.Feld == nameof(meldung.Bodenrichtwert)
                                           && h.Schwere == HinweisSchwere.Fehler);
    }

    [Fact]
    public void Hessen_BodenrichtwertIstNurVorschau_KeinFehler()
    {
        var meldung = Beispiel(Bundesland.Hessen, "61209", "Echzell");

        var hinweise = MeldungsValidator.PruefeAlles(meldung);

        // Kein Fehler, aber eine Warnung: ohne Bodenrichtwert bleibt die Vorschau unbestimmt.
        Assert.DoesNotContain(hinweise, h => h.Feld == nameof(meldung.Bodenrichtwert)
                                             && h.Schwere == HinweisSchwere.Fehler);
        Assert.Contains(hinweise, h => h.Feld == nameof(meldung.Bodenrichtwert)
                                       && h.Schwere == HinweisSchwere.Warnung);
    }

    private static GrundsteuerMeldungDto Beispiel(Bundesland land, string plz, string ort) => new()
    {
        Bundesland = land,
        Grundstuecksart = Grundstuecksart.Einfamilienhaus,
        Grundstuecksflaeche = 500m,
        Wohnflaeche = 140m,
        Lage = new AdresseDto
        {
            Strasse = "Testweg",
            Hausnummer = "1",
            Postleitzahl = plz,
            Ort = ort
        },
        Eigentuemer =
        {
            new EigentuemerDto
            {
                Art = EigentuemerArt.NatuerlichePerson,
                Name = "Beispiel",
                Vorname = "Eva",
                Anteil = 1m
            }
        }
    };
}
