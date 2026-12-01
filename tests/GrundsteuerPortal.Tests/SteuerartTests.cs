using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Elster;
using GrundsteuerPortal.Core.Validation;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Die Steuerart (Grundsteuer A/B) wird nicht getrennt erfasst, sondern aus der ELSTER-Grundstücksart
/// abgeleitet. Grundlage ist das Feld „Art der Einheit" (E7401310): 3 = Land- und Forstwirtschaft,
/// 1 = unbebaut, 2 = bebaut. So kann es keinen Widerspruch zwischen beiden Angaben geben.
/// </summary>
public class SteuerartTests
{
    [Theory]
    [InlineData(Grundstuecksart.LandForstwirtschaft, Grundsteuerart.A)]
    [InlineData(Grundstuecksart.Unbebaut, Grundsteuerart.B)]
    [InlineData(Grundstuecksart.Einfamilienhaus, Grundsteuerart.B)]
    [InlineData(Grundstuecksart.Zweifamilienhaus, Grundsteuerart.B)]
    [InlineData(Grundstuecksart.Mietwohngrundstueck, Grundsteuerart.B)]
    [InlineData(Grundstuecksart.Wohnungseigentum, Grundsteuerart.B)]
    [InlineData(Grundstuecksart.Teileigentum, Grundsteuerart.B)]
    [InlineData(Grundstuecksart.Geschaeftsgrundstueck, Grundsteuerart.B)]
    [InlineData(Grundstuecksart.GemischtGenutzt, Grundsteuerart.B)]
    [InlineData(Grundstuecksart.SonstigesBebautesGrundstueck, Grundsteuerart.B)]
    public void Steuerart_FolgtAusGrundstuecksart(Grundstuecksart art, Grundsteuerart erwartet)
    {
        var meldung = new GrundsteuerMeldungDto { Grundstuecksart = art };
        Assert.Equal(erwartet, meldung.Steuerart);
    }

    [Fact]
    public void NurLandUndForstwirtschaft_IstGrundsteuerA()
    {
        var a = Enum.GetValues<Grundstuecksart>()
            .Where(art => new GrundsteuerMeldungDto { Grundstuecksart = art }.Steuerart == Grundsteuerart.A)
            .ToList();

        Assert.Equal(new[] { Grundstuecksart.LandForstwirtschaft }, a);
    }

    [Theory]
    [InlineData(Grundstuecksart.Unbebaut, ArtDerWirtschaftlichenEinheit.Unbebaut)]
    [InlineData(Grundstuecksart.Einfamilienhaus, ArtDerWirtschaftlichenEinheit.Bebaut)]
    [InlineData(Grundstuecksart.Mietwohngrundstueck, ArtDerWirtschaftlichenEinheit.Bebaut)]
    [InlineData(Grundstuecksart.Geschaeftsgrundstueck, ArtDerWirtschaftlichenEinheit.Bebaut)]
    [InlineData(Grundstuecksart.LandForstwirtschaft, ArtDerWirtschaftlichenEinheit.LandForstwirtschaft)]
    public void ArtDerEinheit_FolgtAusGrundstuecksart(Grundstuecksart art, ArtDerWirtschaftlichenEinheit erwartet)
    {
        var meldung = new GrundsteuerMeldungDto { Grundstuecksart = art };
        Assert.Equal(erwartet, meldung.ArtDerEinheit);

        // Die ELSTER-Codes von GW1 sind 1/2/3 - genau die Enum-Werte.
        Assert.Equal((int)erwartet, (int)meldung.ArtDerEinheit);
    }

    [Fact]
    public void GrundsteuerA_VerlangtInHamburgKeineWohnlage()
    {
        // Die Wohnlage gehört zum Wohngrundvermögen (Wohnlagenmodell). Ein Betrieb der
        // Land- und Forstwirtschaft hat keine - der Validator darf sie nicht verlangen.
        var meldung = new GrundsteuerMeldungDto
        {
            Bundesland = Bundesland.Hamburg,
            Grundstuecksart = Grundstuecksart.LandForstwirtschaft
        };

        var hinweise = MeldungsValidator.PruefeGrundstuecksdaten(meldung);

        Assert.DoesNotContain(hinweise, h => h.Feld == nameof(GrundsteuerMeldungDto.Wohnlage));
    }

    [Fact]
    public void Gw2Codes_DeckenNurDieBebautenArten()
    {
        // E7401322: 1 unbebaut, 2-9 bebaute Arten; Land-/Forstwirtschaft ist GW1 (3), kein GW2-Wert.
        Assert.Equal("1", ElsterWerte.GrundstuecksartCode(Grundstuecksart.Unbebaut));
        Assert.Equal("2", ElsterWerte.GrundstuecksartCode(Grundstuecksart.Einfamilienhaus));
        Assert.Equal("9", ElsterWerte.GrundstuecksartCode(Grundstuecksart.SonstigesBebautesGrundstueck));
        Assert.Null(ElsterWerte.GrundstuecksartCode(Grundstuecksart.LandForstwirtschaft));
    }

    [Fact]
    public void ElsterArtDerEinheit_EntsprichtDerAbleitung()
    {
        // E7401310: 3 = Land-/Forstwirtschaft (A), 1 = unbebaut, 2 = bebaut (beides B).
        Assert.Equal("3", ElsterWerte.ArtDerEinheitCode(Grundstuecksart.LandForstwirtschaft));
        Assert.Equal("1", ElsterWerte.ArtDerEinheitCode(Grundstuecksart.Unbebaut));

        foreach (var art in Enum.GetValues<Grundstuecksart>().Where(a => a != Grundstuecksart.LandForstwirtschaft
                                                                        && a != Grundstuecksart.Unbebaut))
        {
            Assert.Equal("2", ElsterWerte.ArtDerEinheitCode(art));
        }
    }

    [Fact]
    public void GrundsteuerA_IstLandwirtschaftlich_OhneGrundvermoeensPflichtfelder()
    {
        var meldung = new GrundsteuerMeldungDto
        {
            Bundesland = Bundesland.Hessen,
            Grundstuecksart = Grundstuecksart.LandForstwirtschaft,
            Gemarkung = "Wald",
            Lage = new AdresseDto { Strasse = "Waldweg", Hausnummer = "1", Postleitzahl = "61209", Ort = "Echzell" },
            Eigentuemer =
            {
                new EigentuemerDto { Art = EigentuemerArt.NatuerlichePerson, Name = "Beispiel", Vorname = "Eva", Anteil = 1m }
            }
        };

        Assert.Equal(Grundsteuerart.A, meldung.Steuerart);

        // Für A gilt das Ertragswertverfahren: keine Pflichtprüfung auf Grundstücksfläche/Bodenrichtwert.
        var hinweise = MeldungsValidator.PruefeAlles(meldung);
        Assert.DoesNotContain(hinweise, h => h.Feld == nameof(meldung.Bodenrichtwert)
                                             && h.Schwere == HinweisSchwere.Fehler);
    }
}
