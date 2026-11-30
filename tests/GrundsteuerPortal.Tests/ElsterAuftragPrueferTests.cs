using GrundsteuerPortal.Core.ElsterApi;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Prüft die Regel aus den Applikationsbedingungen von ERiC, die mit dem XSD allein nicht prüfbar
/// ist: Summe(Flurstücksfläche × Anteil) muss die erklärte Grundstücksfläche treffen.
/// </summary>
public class ElsterAuftragPrueferTests
{
    [Fact]
    public void StimmigeFlaechenWerdenNichtBeanstandet()
    {
        var auftrag = Auftrag("NW", grundstuecksflaeche: 612m,
            (412m, 1, 1), (200m, 1, 1));

        var ergebnis = ElsterAuftragPruefer.VergleicheBodenflaechen(auftrag);

        Assert.True(ergebnis.GiltFuerDiesenAuftrag);
        Assert.True(ergebnis.Stimmig);
        Assert.Equal(612m, ergebnis.SummeGewichtet);
    }

    [Fact]
    public void AnteiligeFlurstueckeWerdenGewichtet()
    {
        // 412 × 1/2 + 200 × 1 = 406 - bei 612 m² Grundstücksfläche unstimmig.
        var auftrag = Auftrag("NW", grundstuecksflaeche: 612m,
            (412m, 1, 2), (200m, 1, 1));

        var ergebnis = ElsterAuftragPruefer.VergleicheBodenflaechen(auftrag);

        Assert.Equal(406m, ergebnis.SummeGewichtet);
        Assert.False(ergebnis.Stimmig);
        Assert.Equal(206m, ergebnis.Abweichung);
    }

    [Fact]
    public void ToleranzVonEinemQuadratmeterGilt()
    {
        var knapp = Auftrag("NW", 612.8m, (412m, 1, 1), (200m, 1, 1));
        var deutlich = Auftrag("NW", 613.5m, (412m, 1, 1), (200m, 1, 1));

        Assert.True(ElsterAuftragPruefer.VergleicheBodenflaechen(knapp).Stimmig);
        Assert.False(ElsterAuftragPruefer.VergleicheBodenflaechen(deutlich).Stimmig);
    }

    [Fact]
    public void BadenWuerttembergKenntDieRegelEbenfalls()
    {
        var auftrag = Auftrag("BW", 612m, (412m, 1, 1), (200m, 1, 1));

        var ergebnis = ElsterAuftragPruefer.VergleicheBodenflaechen(auftrag);

        Assert.True(ergebnis.GiltFuerDiesenAuftrag);
        Assert.Equal("GrundsteuerBW", ergebnis.Datenart);
    }

    [Theory]
    [InlineData("BY")]
    [InlineData("HE")]
    [InlineData("HH")]
    [InlineData("NI")]
    public void AufstellungslaenderWerdenNichtGeprueft(string kuerzel)
    {
        // Dort steht die Fläche je Flurstück in GW2; eine abweichende Summe ist kein Fehler.
        var auftrag = Auftrag(kuerzel, 612m, (412m, 1, 2), (200m, 1, 1));

        var ergebnis = ElsterAuftragPruefer.VergleicheBodenflaechen(auftrag);

        Assert.False(ergebnis.GiltFuerDiesenAuftrag);
        Assert.True(ergebnis.Stimmig);
    }

    [Fact]
    public void OhneGrundstuecksflaecheGibtEsNichtsZuVergleichen()
    {
        var auftrag = Auftrag("NW", null, (412m, 1, 1));

        Assert.True(ElsterAuftragPruefer.VergleicheBodenflaechen(auftrag).Stimmig);
    }

    private static ElsterAuftrag Auftrag(string bundesland, decimal? grundstuecksflaeche,
        params (decimal Flaeche, int Zaehler, int Nenner)[] flurstuecke)
    {
        var auftrag = new ElsterAuftrag
        {
            Erklaerung = new ErklaerungAuftrag { Bundesland = bundesland },
            Grundstueck = new GrundstueckAuftrag { GrundstuecksflaecheM2 = grundstuecksflaeche }
        };

        foreach (var (flaeche, zaehler, nenner) in flurstuecke)
        {
            auftrag.Grundstueck.Flurstuecke.Add(new FlurstueckAuftrag
            {
                FlaecheM2 = flaeche,
                Anteil = new BruchAuftrag { Zaehler = zaehler, Nenner = nenner }
            });
        }

        return auftrag;
    }
}
