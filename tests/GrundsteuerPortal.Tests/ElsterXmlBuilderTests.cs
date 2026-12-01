using System.Xml.Linq;
using System.Xml.Schema;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Elster;
using GrundsteuerPortal.Core.ElsterApi;
using GrundsteuerPortal.Elster.Api.Mapping;
using GrundsteuerPortal.Core.Testdaten;
using GrundsteuerPortal.Core.Validation;
using GrundsteuerPortal.Persistence.Entities;
using GrundsteuerPortal.Persistence.Mapping;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Prüft den ELSTER-XML-Aufbau gegen die amtlichen Fachschemata (XSD im Ordner Elster/Schemas).
/// Der wichtigste Test ist die Schemavalidierung: sie fängt jede vertauschte Elementreihenfolge,
/// jede falsche Feldkennung und jede fehlerhafte Zahlformatierung - Fehler, die man beim Blick
/// auf das XML nicht sieht.
/// </summary>
public class ElsterXmlBuilderTests
{
    private static readonly string Basis = AppContext.BaseDirectory;

    public static TheoryData<string> Datenarten => new()
    {
        "Grundsteuerwert", "GrundsteuerBW", "GrundsteuerBY", "GrundsteuerHE", "GrundsteuerHH", "GrundsteuerNI"
    };

    /// <summary>Jede Datenart wird von genau einem Bundesland vertreten.</summary>
    private static Bundesland LandFuer(string datenArt) => datenArt switch
    {
        "GrundsteuerBW" => Bundesland.BadenWuerttemberg,
        "GrundsteuerBY" => Bundesland.Bayern,
        "GrundsteuerHE" => Bundesland.Hessen,
        "GrundsteuerHH" => Bundesland.Hamburg,
        "GrundsteuerNI" => Bundesland.Niedersachsen,
        _ => Bundesland.NordrheinWestfalen
    };

    // =============================================================================================
    //  Schemavalidierung
    // =============================================================================================

    [Theory]
    [MemberData(nameof(Datenarten))]
    public void ErzeugtesXmlEntsprichtDemAmtlichenSchema(string datenArt)
    {
        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(Meldung(LandFuer(datenArt)), Optionen());

        Assert.Equal(datenArt, ergebnis.DatenArt);
        var fehler = Validiere(datenArt, ergebnis.Xml);
        Assert.True(fehler.Count == 0,
            $"{datenArt} verletzt das Schema:{Environment.NewLine}{string.Join(Environment.NewLine, fehler)}");
    }

    [Fact]
    public void SozialerWohnungsbau_WirdAlsVerguenstigungUebermittelt()
    {
        // Vorher wurde der Schalter in der Maske erfasst, aber nicht ins XML geschrieben.
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.IstSozialerWohnungsbau = true;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7441201>1</E7441201>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void JuristischePerson_UebernimmtWirtschaftsIdNr()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        var eigentuemer = meldung.Eigentuemer[0];
        eigentuemer.Art = EigentuemerArt.JuristischePerson;
        eigentuemer.Name = "Beispiel Verwaltungs GmbH";
        eigentuemer.Vorname = null;
        eigentuemer.WirtschaftsIdNr = "DE123456789";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.True(ergebnis.Xml.Contains("<E7404595>DE123456789</E7404595>"), ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Nichtwohngebaeude_WirdVollstaendigUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Grundstuecksart = Grundstuecksart.Geschaeftsgrundstueck;
        meldung.Zusatzangaben.IstNichtwohngebaeude = true;
        meldung.Zusatzangaben.Gebaeudeart = "3";
        meldung.Zusatzangaben.BaujahrNichtwohn = 1985;
        meldung.Zusatzangaben.Bruttogrundflaeche = 1200;
        meldung.Zusatzangaben.Zivilschutzflaeche = 40;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7403212>3</E7403212>", ergebnis.Xml);
        Assert.Contains("<E7403220>1985</E7403220>", ergebnis.Xml);
        Assert.Contains("<E7403230>1200</E7403230>", ergebnis.Xml);
        Assert.Contains("<E7403241>40</E7403241>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void WohnflaechenGroessenklassen_WerdenUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.Wohnflaechen.AnzahlUnter60 = 2;
        meldung.Zusatzangaben.Wohnflaechen.FlaecheUnter60 = 95;
        meldung.Zusatzangaben.Wohnflaechen.AnzahlAb100 = 1;
        meldung.Zusatzangaben.Wohnflaechen.FlaecheAb100 = 130;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7403131>2</E7403131>", ergebnis.Xml);
        Assert.Contains("<E7403132>95</E7403132>", ergebnis.Xml);
        Assert.Contains("<E7403151>1</E7403151>", ergebnis.Xml);
        Assert.Contains("<E7403152>130</E7403152>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Entwicklungszustand_BeiUnbebautemGrundstueck()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Grundstuecksart = Grundstuecksart.Unbebaut;
        meldung.Zusatzangaben.Entwicklungszustand = "1";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7403051>1</E7403051>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Befreiung_Und_Verguenstigung_WerdenUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.BefreiungArt = "8";
        meldung.Zusatzangaben.VerguenstigungArt = "2";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7401362>8</E7401362>", ergebnis.Xml);
        Assert.Contains("<E7441201>2</E7441201>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Erbbaurecht_Und_Miteigentumsanteil_WerdenUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.IstErbbaurecht = true;
        meldung.Zusatzangaben.ErbbauVerpflichteterName = "Stadt Düsseldorf";
        meldung.Zusatzangaben.ErbbauVerpflichteterStrasse = "Rathausufer 1";
        meldung.Zusatzangaben.ErbbauVerpflichteterOrt = "40213 Düsseldorf";
        meldung.Flurstuecke[0].Anteil = 0.5m;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7401323>1</E7401323>", ergebnis.Xml);
        Assert.Contains("<E7424001>Stadt Düsseldorf</E7424001>", ergebnis.Xml);
        // Im Bundesmodell steht der Flurstücksanteil in GW1/Gemarkungen (E7410702/03).
        Assert.Contains("<E7410702>1</E7410702>", ergebnis.Xml);
        Assert.Contains("<E7410703>2</E7410703>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Gemeinschaft_WirdInGw1Uebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.IstGemeinschaft = true;
        meldung.Zusatzangaben.GemeinschaftName = "Erbengemeinschaft Müller";
        meldung.Zusatzangaben.GemeinschaftName2 = "GbR Haus Nr. 5";
        meldung.Zusatzangaben.GemeinschaftStrasse = "Hauptstraße";
        meldung.Zusatzangaben.GemeinschaftHausnummer = "12";
        meldung.Zusatzangaben.GemeinschaftPostleitzahl = "40217";
        meldung.Zusatzangaben.GemeinschaftOrt = "Düsseldorf";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7404591>Erbengemeinschaft Müller</E7404591>", ergebnis.Xml);
        Assert.Contains("<E7404592>GbR Haus Nr. 5</E7404592>", ergebnis.Xml);
        Assert.Contains("<E7413501>Hauptstraße</E7413501>", ergebnis.Xml);
        Assert.Contains("<E7413701>40217</E7413701>", ergebnis.Xml);
        Assert.Contains("<E7413703>Düsseldorf</E7413703>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Neueintragung_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.AntragNeueintragungAm = new DateTime(2026, 5, 12);

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7423601>12.05.2026</E7423601>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Gw3Befreiung_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.Niedersachsen);
        meldung.Grundstuecksart = Grundstuecksart.LandForstwirtschaft;
        meldung.Zusatzangaben.BefreiungArtGw3 = "16";
        meldung.Flurstuecke[0].Nutzungen.Add(new NutzungDto
        {
            Art = NutzungsartLuF.Landwirtschaft,
            FlaecheM2 = 48000
        });
        meldung.Landwirtschaft = new LandwirtschaftDto { EigentumsflaecheM2 = 48000 };

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7431362>16</E7431362>", ergebnis.Xml);
        Assert.Empty(Validiere("GrundsteuerNI", ergebnis.Xml));
    }

    [Fact]
    public void Wohnraumfoerderung_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.Bayern);
        meldung.Zusatzangaben.FoerderungAblaufZuerst = new DateTime(2027, 12, 31);
        meldung.Zusatzangaben.FoerderungAblaufZuletzt = new DateTime(2030, 12, 31);
        meldung.Zusatzangaben.WohnbaugesellschaftArt = "3";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7443501>31.12.2027</E7443501>", ergebnis.Xml);
        Assert.Contains("<E7443601>31.12.2030</E7443601>", ergebnis.Xml);
        Assert.Contains("<E7443701>3</E7443701>", ergebnis.Xml);
        Assert.Empty(Validiere("GrundsteuerBY", ergebnis.Xml));
    }

    [Fact]
    public void HerrichtungUndZivilschutz_WerdenUebermittelt()
    {
        var meldung = Meldung(Bundesland.Bayern);
        meldung.Zusatzangaben.HerrichtungProzent = 40;
        meldung.Zusatzangaben.HerrichtungBefreiung = "8";
        meldung.Zusatzangaben.ZivilschutzflaecheLand = 120;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7441701>40</E7441701>", ergebnis.Xml);
        Assert.Contains("<E7441801>08</E7441801>", ergebnis.Xml);
        Assert.Contains("<E7422371>120</E7422371>", ergebnis.Xml);
        Assert.Empty(Validiere("GrundsteuerBY", ergebnis.Xml));
    }

    [Fact]
    public void GesetzlicherVertreter_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.VertreterVorname = "Hans";
        meldung.Zusatzangaben.VertreterTitel = "Dr.";
        meldung.Zusatzangaben.VertreterTelefon = "0211 123456";
        meldung.Zusatzangaben.VertreterName = "Müller";
        meldung.Zusatzangaben.VertreterStrasse = "Hauptstraße";
        meldung.Zusatzangaben.VertreterHausnummer = "5";
        meldung.Zusatzangaben.VertreterPostleitzahl = "40217";
        meldung.Zusatzangaben.VertreterOrt = "Düsseldorf";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7415301>Müller</E7415301>", ergebnis.Xml);
        Assert.Contains("<E7415401>Hauptstraße</E7415401>", ergebnis.Xml);
        Assert.Contains("<E7415501>5</E7415501>", ergebnis.Xml);
        Assert.Contains("<E7415102>Dr.</E7415102>", ergebnis.Xml);
        Assert.Contains("<E7415604>0211 123456</E7415604>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void MehrereGemeinden_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.BetriebInMehrerenGemeinden = true;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7401190>1</E7401190>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Gw4_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.BadenWuerttemberg);
        meldung.Zusatzangaben.Gw4BefreiungArt = "6";
        meldung.Zusatzangaben.Gw4VerguenstigungArt = "3";
        meldung.Zusatzangaben.Gw4Baudenkmal = true;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7401362>6</E7401362>", ergebnis.Xml);
        Assert.Contains("<E7440401>3</E7440401>", ergebnis.Xml);
        Assert.Contains("<E7421365>1</E7421365>", ergebnis.Xml);
        Assert.Empty(Validiere("GrundsteuerBW", ergebnis.Xml));
    }

    [Fact]
    public void BefreiungNichtAbgrenzbar_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.BefreiungNichtAbgrenzbarArt = "6";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<Nicht_abgrenzbar>", ergebnis.Xml);
        Assert.Contains("<E7441101>6</E7441101>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Gw4AbgrenzbareBefreiung_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.BadenWuerttemberg);
        meldung.Zusatzangaben.Befreiungsflaechen.Add(new BefreiungsflaecheDto
        {
            Bezeichnung = "Kapelle Südflügel",
            Flaeche = 85,
            Nutzungsart = "7"
        });

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7440202>Kapelle Südflügel</E7440202>", ergebnis.Xml);
        Assert.Contains("<E7403164>85</E7403164>", ergebnis.Xml);
        Assert.Contains("<E7403163>7</E7403163>", ergebnis.Xml);
        Assert.Empty(Validiere("GrundsteuerBW", ergebnis.Xml));
    }

    [Fact]
    public void Gw4NichtAbgrenzbar_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.BadenWuerttemberg);
        meldung.Zusatzangaben.Gw4BefreiungNichtAbgrenzbarArt = "9";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7440301>9</E7440301>", ergebnis.Xml);
        Assert.Empty(Validiere("GrundsteuerBW", ergebnis.Xml));
    }

    [Fact]
    public void Gw4VerguenstigungTeil_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.BadenWuerttemberg);
        meldung.Zusatzangaben.Gw4VerguenstigungTeile.Add(new VerguenstigungTeilDto
        {
            Bezeichnung = "Anbau Nord",
            Art = "2",
            Flaeche = 42
        });

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7440502>Anbau Nord</E7440502>", ergebnis.Xml);
        Assert.Contains("<E7403165>2</E7403165>", ergebnis.Xml);
        Assert.Contains("<E7403166>42</E7403166>", ergebnis.Xml);
        Assert.Empty(Validiere("GrundsteuerBW", ergebnis.Xml));
    }

    [Fact]
    public void AbgrenzbareBefreiungBy_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.Bayern);
        meldung.Zusatzangaben.WohnAbgrenzbar.Add(new AbgrenzbarDto
        {
            Bezeichnung = "Kapelle im Erdgeschoss",
            Wohnflaeche = 60,
            Nutzflaeche = 25,
            Befreiung = "7"
        });

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7440801>Kapelle im Erdgeschoss</E7440801>", ergebnis.Xml);
        Assert.Contains("<E7440802>60</E7440802>", ergebnis.Xml);
        Assert.Contains("<E7440803>25</E7440803>", ergebnis.Xml);
        Assert.Contains("<E7440404>07</E7440404>", ergebnis.Xml);
        Assert.Empty(Validiere("GrundsteuerBY", ergebnis.Xml));
    }

    [Fact]
    public void Erbbauverpflichteter_WirdVollstaendigUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.IstErbbaurecht = true;
        meldung.Zusatzangaben.ErbbauVerpflichteterVorname = "Klara";
        meldung.Zusatzangaben.ErbbauVerpflichteterName = "Schulz";
        meldung.Zusatzangaben.ErbbauVerpflichteterStrasse = "Ringstraße";
        meldung.Zusatzangaben.ErbbauVerpflichteterHausnummer = "12";
        meldung.Zusatzangaben.ErbbauVerpflichteterPostleitzahl = "40213";
        meldung.Zusatzangaben.ErbbauVerpflichteterOrt = "Düsseldorf";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7423901>Klara</E7423901>", ergebnis.Xml);
        Assert.Contains("<E7424001>Schulz</E7424001>", ergebnis.Xml);
        Assert.Contains("<E7424201>12</E7424201>", ergebnis.Xml);
        Assert.Contains("<E7424301>40213</E7424301>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void KlassenBefreiung_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.KlassenAngaben.Add(new KlassenAngabeDto
        {
            Klasse = "2",
            BefreiungBezeichnung = "Kapelle",
            BefreiungFlaeche = 40,
            BefreiungArt = "7",
            VerguenstigungArt = "1"
        });

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7421101>Kapelle</E7421101>", ergebnis.Xml);
        Assert.Contains("<E7421102>40</E7421102>", ergebnis.Xml);
        Assert.Contains("<E7421103>7</E7421103>", ergebnis.Xml);
        Assert.Contains("<E7421106>1</E7421106>", ergebnis.Xml);
        var fehler = Validiere("Grundsteuerwert", ergebnis.Xml);
        Assert.True(fehler.Count == 0, string.Join(" | ", fehler));
    }

    [Fact]
    public void VertreterAuslandsanschrift_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.VertreterImAusland = true;
        meldung.Zusatzangaben.VertreterName = "Dupont";
        meldung.Zusatzangaben.VertreterStrasse = "Rue de Rivoli";
        meldung.Zusatzangaben.VertreterAuslandsPlz = "75001";
        meldung.Zusatzangaben.VertreterOrt = "Paris";
        meldung.Zusatzangaben.VertreterLand = "001"; // Frankreich

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7415701>001</E7415701>", ergebnis.Xml);
        Assert.Contains("<E7415702>75001</E7415702>", ergebnis.Xml);
        Assert.DoesNotContain("<E7415601>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void EigentuemerAuslandsanschrift_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        foreach (var eigentuemer in meldung.Eigentuemer)
        {
            eigentuemer.ImAusland = true;
            eigentuemer.AuslandsPostleitzahl = "75001";
        }

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7404520>75001</E7404520>", ergebnis.Xml);
        Assert.DoesNotContain("<E7404540>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void GemeinschaftAusland_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.IstGemeinschaft = true;
        meldung.Zusatzangaben.GemeinschaftName = "Erbengemeinschaft Dupont";
        meldung.Zusatzangaben.GemeinschaftImAusland = true;
        meldung.Zusatzangaben.GemeinschaftAuslandsPlz = "75001";
        meldung.Zusatzangaben.GemeinschaftOrt = "Paris";
        meldung.Zusatzangaben.GemeinschaftLand = "001";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7403901>75001</E7403901>", ergebnis.Xml);
        Assert.Contains("<E7413801>001</E7413801>", ergebnis.Xml);
        Assert.DoesNotContain("<E7413701>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void ErbbauverpflichteterAusland_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.IstErbbaurecht = true;
        meldung.Zusatzangaben.ErbbauVerpflichteterName = "Dupont";
        meldung.Zusatzangaben.ErbbauImAusland = true;
        meldung.Zusatzangaben.ErbbauAuslandsPlz = "75001";
        meldung.Zusatzangaben.ErbbauVerpflichteterOrt = "Paris";
        meldung.Zusatzangaben.ErbbauLand = "001";
        meldung.Zusatzangaben.ErbbauPostfach = "12345";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7434401>75001</E7434401>", ergebnis.Xml);
        Assert.Contains("<E7424302>12345</E7424302>", ergebnis.Xml);
        Assert.Contains("<E7434402>001</E7434402>", ergebnis.Xml);
        Assert.DoesNotContain("<E7424301>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void Postfach_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Eigentuemer[0].Postfach = "12345";
        meldung.Zusatzangaben.IstGemeinschaft = true;
        meldung.Zusatzangaben.GemeinschaftName = "Erbengemeinschaft Test";
        meldung.Zusatzangaben.GemeinschaftPostfach = "54321";
        meldung.Zusatzangaben.GemeinschaftHausnummerZusatz = "a";
        meldung.Zusatzangaben.GemeinschaftAnrede = "08";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7404527>12345</E7404527>", ergebnis.Xml);
        Assert.Contains("<E7413702>54321</E7413702>", ergebnis.Xml);
        Assert.Contains("<E7414526>a</E7414526>", ergebnis.Xml);
        Assert.Contains("<E7403301>08</E7403301>", ergebnis.Xml);
        var fehler = Validiere("Grundsteuerwert", ergebnis.Xml);
        Assert.True(fehler.Count == 0, string.Join(" | ", fehler));
    }

    [Fact]
    public void NutzflaecheBefreiung_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Nutzflaeche = 120;
        meldung.Zusatzangaben.NutzflaecheBefreitFlaeche = 40;
        meldung.Zusatzangaben.NutzflaecheBefreiungArt = "7";
        meldung.Zusatzangaben.NutzflaecheVerguenstigtFlaeche = 20;
        meldung.Zusatzangaben.NutzflaecheVerguenstigungArt = "1";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7421505>40</E7421505>", ergebnis.Xml);
        Assert.Contains("<E7421506>7</E7421506>", ergebnis.Xml);
        Assert.Contains("<E7421507>20</E7421507>", ergebnis.Xml);
        Assert.Contains("<E7421508>1</E7421508>", ergebnis.Xml);
        var fehler = Validiere("Grundsteuerwert", ergebnis.Xml);
        Assert.True(fehler.Count == 0, string.Join(" | ", fehler));
    }

    [Theory]
    [InlineData(Bundesland.NordrheinWestfalen)]
    [InlineData(Bundesland.BadenWuerttemberg)]
    [InlineData(Bundesland.Bayern)]
    [InlineData(Bundesland.Hessen)]
    [InlineData(Bundesland.Hamburg)]
    [InlineData(Bundesland.Niedersachsen)]
    public void AlleZusatzangaben_SindJeModellSchemaValide(Bundesland land)
    {
        var meldung = Meldung(land);

        meldung.Zusatzangaben.IstGemeinschaft = true;
        meldung.Zusatzangaben.GemeinschaftName = "Erbengemeinschaft Test";
        meldung.Zusatzangaben.GemeinschaftStrasse = "Hauptstraße";
        meldung.Zusatzangaben.GemeinschaftHausnummer = "1";
        meldung.Zusatzangaben.GemeinschaftPostleitzahl = "40217";
        meldung.Zusatzangaben.GemeinschaftOrt = "Düsseldorf";

        meldung.Zusatzangaben.VertreterName = "Müller";
        meldung.Zusatzangaben.VertreterVorname = "Hans";
        meldung.Zusatzangaben.VertreterStrasse = "Ringstraße";
        meldung.Zusatzangaben.VertreterHausnummer = "2";
        meldung.Zusatzangaben.VertreterPostleitzahl = "40213";
        meldung.Zusatzangaben.VertreterOrt = "Düsseldorf";
        meldung.Zusatzangaben.VertreterPostfach = "12345";

        meldung.Zusatzangaben.IstErbbaurecht = true;
        meldung.Zusatzangaben.ErbbauVerpflichteterName = "Schulz";
        meldung.Zusatzangaben.ErbbauVerpflichteterVorname = "Klara";
        meldung.Zusatzangaben.ErbbauVerpflichteterStrasse = "Ringstraße";
        meldung.Zusatzangaben.ErbbauVerpflichteterHausnummer = "12";
        meldung.Zusatzangaben.ErbbauVerpflichteterPostleitzahl = "40213";
        meldung.Zusatzangaben.ErbbauVerpflichteterOrt = "Düsseldorf";
        meldung.Zusatzangaben.ErbbauPostfach = "54321";

        meldung.Zusatzangaben.VertreterImAusland = true;
        meldung.Zusatzangaben.VertreterLand = "001";
        meldung.Zusatzangaben.VertreterAuslandsPlz = "75001";
        meldung.Zusatzangaben.GemeinschaftImAusland = true;
        meldung.Zusatzangaben.GemeinschaftLand = "001";
        meldung.Zusatzangaben.GemeinschaftAuslandsPlz = "75001";
        meldung.Zusatzangaben.ErbbauImAusland = true;
        meldung.Zusatzangaben.ErbbauLand = "001";
        meldung.Zusatzangaben.ErbbauAuslandsPlz = "75001";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());
        var fehler = Validiere(meldung.BundeslandInfo.Datenart, ergebnis.Xml);

        Assert.True(fehler.Count == 0, $"{land}: {string.Join(" | ", fehler)}");
    }

    [Theory]
    [InlineData(Bundesland.NordrheinWestfalen)]
    [InlineData(Bundesland.BadenWuerttemberg)]
    [InlineData(Bundesland.Bayern)]
    [InlineData(Bundesland.Hessen)]
    [InlineData(Bundesland.Hamburg)]
    [InlineData(Bundesland.Niedersachsen)]
    [InlineData(Bundesland.Bremen)]
    public void Beispieldaten_ErzeugenSchemaValideMeldung(Bundesland land)
    {
        var meldung = Meldung(land);
        new BeispieldatenDienst(true).Ausfuellen(meldung);

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());
        var fehler = Validiere(meldung.BundeslandInfo.Datenart, ergebnis.Xml);

        Assert.True(fehler.Count == 0, $"{land}: {string.Join(" | ", fehler)}");
    }

    [Fact]
    public void Beispieldaten_SchaltenSichUeberDieUmgebungsvariableAb()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        var vorher = meldung.Gemarkung;

        new BeispieldatenDienst(false).Ausfuellen(meldung);

        Assert.Equal(vorher, meldung.Gemarkung);
        Assert.False(new BeispieldatenDienst(false).Aktiv);
        Assert.True(new BeispieldatenDienst(true).Aktiv);
    }

    [Fact]
    public void MehrereNichtwohngebaeude_WerdenUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.IstNichtwohngebaeude = true;
        meldung.Zusatzangaben.Nichtwohngebaeude.Add(new NichtwohngebaeudeDto
        {
            Gebaeudeart = "3",
            LageplanNummer = "1985",
            Baujahr = 1985,
            Bruttogrundflaeche = 1200
        });
        meldung.Zusatzangaben.Nichtwohngebaeude.Add(new NichtwohngebaeudeDto
        {
            Gebaeudeart = "14",
            Baujahr = 2005,
            Bruttogrundflaeche = 800,
            Zivilschutzflaeche = 50
        });

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(
            ergebnis.Xml, "<AngabenNichtwohn>").Count);
        Assert.Contains("<E7403212>14</E7403212>", ergebnis.Xml);
        Assert.Contains("<E7403230>800</E7403230>", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void ErgaenzendeAngaben_WerdenJeModellUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Zusatzangaben.ErgAngabenGrund = "2";
        meldung.Zusatzangaben.ErgAngabenText = "Abweichende Auffassung zur Wohnflächenermittlung.";

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen());

        Assert.Contains("<E7486500>2</E7486500>", ergebnis.Xml);
        Assert.Contains("Abweichende Auffassung zur Wohnflächenermittlung.", ergebnis.Xml);
        Assert.Empty(Validiere("Grundsteuerwert", ergebnis.Xml));
    }

    [Fact]
    public void ErgaenzendeAngabenBwUndHe_NutzenEigeneKennung()
    {
        var bw = Meldung(Bundesland.BadenWuerttemberg);
        bw.Zusatzangaben.ErgAngabenAbweichend = true;
        bw.Zusatzangaben.ErgAngabenText = "Abweichende Angaben.";
        var bwXml = GrundsteuerXmlBuilder.Erzeuge(bw, Optionen()).Xml;
        Assert.Contains("<E7411707>1</E7411707>", bwXml);
        Assert.Empty(Validiere("GrundsteuerBW", bwXml));

        var he = Meldung(Bundesland.Hessen);
        he.Zusatzangaben.ErgAngabenAbweichend = true;
        he.Zusatzangaben.ErgAngabenText = "Abweichende Angaben.";
        var heXml = GrundsteuerXmlBuilder.Erzeuge(he, Optionen()).Xml;
        Assert.Contains("<E7413001>1</E7413001>", heXml);
        Assert.Empty(Validiere("GrundsteuerHE", heXml));
    }

    /// <summary>
    /// Nimmt eine vollständige Meldung und ergänzt die Felder, die im Einzeltest sonst nicht
    /// vorkommen (ergänzende Angaben, Nichtwohngebäude im Bundesmodell).
    /// </summary>
    private static GrundsteuerMeldungDto VolleMeldung(Bundesland land)
    {
        var meldung = Meldung(land);
        var zusatz = meldung.Zusatzangaben;

        zusatz.ErgAngabenGrund = "2";
        zusatz.ErgAngabenAbweichend = true;
        zusatz.ErgAngabenText = "Ergänzende Angabe aus dem Roundtrip-Test.";

        if (meldung.BundeslandInfo.Datenart == "Grundsteuerwert" && zusatz.Nichtwohngebaeude.Count == 0)
        {
            zusatz.IstNichtwohngebaeude = true;
            zusatz.Nichtwohngebaeude.Add(new NichtwohngebaeudeDto
            {
                Gebaeudeart = "1",
                LageplanNummer = "7",
                Baujahr = 1990,
                Bruttogrundflaeche = 500
            });
        }

        return meldung;
    }

    /// <summary>
    /// Prüft die Kette Eingabe → JSON → Persistenz → XML: Was der Wizard erfasst, muss die
    /// Serialisierung und den Mapper unverändert überstehen und im XML identisch ankommen.
    /// </summary>
    [Theory]
    [InlineData(Bundesland.NordrheinWestfalen)]
    [InlineData(Bundesland.BadenWuerttemberg)]
    [InlineData(Bundesland.Bayern)]
    [InlineData(Bundesland.Hessen)]
    [InlineData(Bundesland.Hamburg)]
    [InlineData(Bundesland.Niedersachsen)]
    public void JsonUndPersistenzRoundtrip_ErhaltenAlleEingaben(Bundesland land)
    {
        var original = VolleMeldung(land);
        var jsonOptionen = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);

        // 1) JSON: jede Eigenschaft überlebt Serialisierung und Deserialisierung.
        var json = System.Text.Json.JsonSerializer.Serialize(original, jsonOptionen);
        var ausJson = System.Text.Json.JsonSerializer.Deserialize<GrundsteuerMeldungDto>(json, jsonOptionen)!;
        Assert.Equal(json, System.Text.Json.JsonSerializer.Serialize(ausJson, jsonOptionen));

        // 2) Persistenz: DTO -> Entity -> DTO. Die IdNr wird bewusst nur als Hash und letzte drei
        //    Stellen gespeichert (Sicherheitsentscheidung); sie kommt als Platzhalter zurück und
        //    wird deshalb separat geprüft, nicht im Gleichheitsvergleich.
        var entity = new GrundsteuerMeldungEntity();
        MeldungMapper.Uebernehme(original, entity);
        var ausEntity = MeldungMapper.ZuDto(entity);

        Assert.Equal(
            System.Text.Json.JsonSerializer.Serialize(original.Zusatzangaben, jsonOptionen),
            System.Text.Json.JsonSerializer.Serialize(ausEntity.Zusatzangaben, jsonOptionen));
        Assert.Equal(original.Lage.Strasse, ausEntity.Lage.Strasse);
        Assert.Equal(original.Flurstuecke.Count, ausEntity.Flurstuecke.Count);
        Assert.Equal(original.Eigentuemer.Count, ausEntity.Eigentuemer.Count);
        Assert.All(ausEntity.Eigentuemer, e => Assert.StartsWith("…", e.IdNummer ?? "…"));

        // 3) API: XML aus dem JSON ist identisch zum Original und schema-valide. Aus der
        //    gespeicherten Meldung fehlt die IdNr (nur Hash) - das XML ist dort unvollständig.
        var erwartet = GrundsteuerXmlBuilder.Erzeuge(original, Optionen());
        Assert.Equal(erwartet.Xml, GrundsteuerXmlBuilder.Erzeuge(ausJson, Optionen()).Xml);
        var fehler = Validiere(original.BundeslandInfo.Datenart, erwartet.Xml);
        Assert.True(fehler.Count == 0, $"{land}: {string.Join(" | ", fehler)}");

        var ausSpeicher = GrundsteuerXmlBuilder.Erzeuge(ausEntity, Optionen()).Xml;
        Assert.DoesNotContain("<E7404519>", ausSpeicher);
        Assert.False(string.IsNullOrWhiteSpace(entity.Eigentuemer.First().IdNrHash));
    }

    [Theory]
    [InlineData(Bundesland.NordrheinWestfalen, "Grundsteuerwert", "E7486500")]
    [InlineData(Bundesland.BadenWuerttemberg, "GrundsteuerBW", "E7411707")]
    [InlineData(Bundesland.Bayern, "GrundsteuerBY", "E7486500")]
    [InlineData(Bundesland.Hessen, "GrundsteuerHE", "E7413001")]
    [InlineData(Bundesland.Hamburg, "GrundsteuerHH", "E7411707")]
    [InlineData(Bundesland.Niedersachsen, "GrundsteuerNI", "E7486500")]
    public void ErgaenzendeAngaben_SindInAllenModellenSchemaValide(
        Bundesland land, string datenart, string kopfKennung)
    {
        var meldung = Meldung(land);
        meldung.Zusatzangaben.ErgAngabenGrund = "2";
        meldung.Zusatzangaben.ErgAngabenAbweichend = true;
        meldung.Zusatzangaben.ErgAngabenText = "Abweichende Angaben.";

        var xml = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen()).Xml;

        Assert.Contains($"<{kopfKennung}>", xml);
        Assert.Contains("<E7411702>Abweichende Angaben.</E7411702>", xml);
        var fehler = Validiere(datenart, xml);
        Assert.True(fehler.Count == 0, $"{land}: {string.Join(" | ", fehler)}");
    }

    [Fact]
    public void JuristischePerson_WirdOhneIdNrUndMitFirmaUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        foreach (var eigentuemer in meldung.Eigentuemer)
        {
            eigentuemer.Art = EigentuemerArt.JuristischePerson;
            eigentuemer.Anrede = Anrede.Firma;
            eigentuemer.Vorname = null;
            eigentuemer.Name = "Beispiel Grundbesitz GmbH";
            eigentuemer.IdNummer = "02476291358"; // absichtlich gesetzt - darf nicht ins XML
            eigentuemer.WirtschaftsIdNr = "DE123456789";
        }

        var xml = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen()).Xml;

        Assert.Contains("<E7404510>07</E7404510>", xml);
        Assert.Contains("<E7404513>Beispiel Grundbesitz GmbH</E7404513>", xml);
        Assert.Contains("<E7404595>DE123456789</E7404595>", xml);
        Assert.DoesNotContain("<E7404519>", xml);
        var fehler = Validiere("Grundsteuerwert", xml);
        Assert.True(fehler.Count == 0, string.Join(" | ", fehler));
    }

    [Theory]
    [InlineData(Bundesland.NordrheinWestfalen, false)]
    [InlineData(Bundesland.BadenWuerttemberg, false)]
    [InlineData(Bundesland.Bayern, false)]
    [InlineData(Bundesland.Hessen, true)]
    [InlineData(Bundesland.Hamburg, false)]
    [InlineData(Bundesland.Niedersachsen, false)]
    public void Empfangsvollmacht_WirdJeModellUebermittelt(Bundesland land, bool hessen)
    {
        var meldung = Meldung(land);
        meldung.Empfangsbevollmaechtigter = new EmpfangsbevollmaechtigterDto
        {
            Vorhanden = true,
            Art = EigentuemerArt.JuristischePerson,
            Anrede = Anrede.Firma,
            Name = "Muster Verwaltung GmbH",
            Strasse = "Hauptstraße",
            Hausnummer = "12",
            Postleitzahl = "61209",
            Ort = "Echzell",
            Telefon = "06001 123456"
        };

        var xml = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen()).Xml;

        Assert.Contains("<Empfangsv>", xml);
        Assert.Contains("Muster Verwaltung GmbH", xml);
        Assert.Contains("<E7404610>07</E7404610>", xml);
        Assert.Contains("<E7404624>Hauptstraße</E7404624>", xml);
        if (hessen)
        {
            Assert.Contains("<Bescheidadresse>", xml);
            Assert.Contains("<E7404640>61209</E7404640>", xml);
        }
        else
        {
            Assert.Contains("<E7404622>Echzell</E7404622>", xml);
            Assert.Contains("<E7412201>06001 123456</E7412201>", xml);
        }

        var fehler = Validiere(meldung.BundeslandInfo.Datenart, xml);
        Assert.True(fehler.Count == 0, $"{land}: {string.Join(" | ", fehler)}");
    }

    [Fact]
    public void OhneEmpfangsvollmacht_KeinEmpfangsvBlock()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);

        var xml = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen()).Xml;

        Assert.DoesNotContain("<Empfangsv>", xml);
    }

    [Fact]
    public void UnvollstaendigeEmpfangsvollmacht_ErzeugtFehler()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Empfangsbevollmaechtigter = new EmpfangsbevollmaechtigterDto
        {
            Vorhanden = true,
            Name = "Muster Verwaltung GmbH"
        };

        var hinweise = MeldungsValidator.PruefeAlles(meldung);

        Assert.Contains(hinweise, h => h.Schwere == HinweisSchwere.Fehler
                                      && h.Feld == nameof(GrundsteuerMeldungDto.Empfangsbevollmaechtigter));
    }

    [Fact]
    public void Empfangsvollmacht_UeberlebtJsonUndPersistenz()
    {
        var meldung = VolleMeldung(Bundesland.NordrheinWestfalen);
        meldung.Empfangsbevollmaechtigter = new EmpfangsbevollmaechtigterDto
        {
            Vorhanden = true,
            Art = EigentuemerArt.JuristischePerson,
            Anrede = Anrede.Firma,
            Name = "Muster Verwaltung GmbH",
            Strasse = "Hauptstraße",
            Hausnummer = "12",
            Postleitzahl = "61209",
            Ort = "Echzell"
        };

        var optionen = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        var json = System.Text.Json.JsonSerializer.Serialize(meldung, optionen);
        var ausJson = System.Text.Json.JsonSerializer.Deserialize<GrundsteuerMeldungDto>(json, optionen)!;

        Assert.True(ausJson.Empfangsbevollmaechtigter.Vorhanden);
        Assert.Equal("Muster Verwaltung GmbH", ausJson.Empfangsbevollmaechtigter.Name);
        Assert.Equal("Echzell", ausJson.Empfangsbevollmaechtigter.Ort);

        var entity = new GrundsteuerMeldungEntity();
        MeldungMapper.Uebernehme(meldung, entity);
        var ausEntity = MeldungMapper.ZuDto(entity);

        Assert.True(ausEntity.Empfangsbevollmaechtigter.Vorhanden);
        Assert.Equal("61209", ausEntity.Empfangsbevollmaechtigter.Postleitzahl);
        Assert.Equal("Hauptstraße", ausEntity.Empfangsbevollmaechtigter.Strasse);
    }

    [Fact]
    public void StandardPerson_WirdInDenEmpfangsvBlockUebernommen()
    {
        var person = new PersonDto
        {
            Art = EigentuemerArt.JuristischePerson,
            Anrede = Anrede.Firma,
            Name = "Muster Verwaltung GmbH",
            Strasse = "Hauptstraße",
            Hausnummer = "12",
            Postleitzahl = "61209",
            Ort = "Echzell"
        };

        var block = EmpfangsvollmachtRegeln.AusPerson(person);

        Assert.True(block.Vorhanden);
        Assert.Equal("Muster Verwaltung GmbH", block.Name);
        Assert.Equal(EigentuemerArt.JuristischePerson, block.Art);
        Assert.True(block.IstVollstaendig);
    }

    [Fact]
    public void ElsterAuftrag_EnthaeltEmpfangsvollmachtUndDieApiErzeugtDenBlock()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        meldung.Empfangsbevollmaechtigter = new EmpfangsbevollmaechtigterDto
        {
            Vorhanden = true,
            Art = EigentuemerArt.JuristischePerson,
            Anrede = Anrede.Firma,
            Name = "Muster Verwaltung GmbH",
            Strasse = "Hauptstraße",
            Hausnummer = "12",
            Postleitzahl = "61209",
            Ort = "Echzell",
            Telefon = "06001 123456"
        };

        // 1) Der Auftrag (JSON der ELSTER-API) führt den Block mit.
        var auftrag = ElsterAuftragBildner.Bilde(meldung);
        Assert.NotNull(auftrag.Empfangsbevollmaechtigter);
        Assert.Equal("Muster Verwaltung GmbH", auftrag.Empfangsbevollmaechtigter!.Name);
        Assert.Equal("Firma", auftrag.Empfangsbevollmaechtigter.Anrede);

        var json = System.Text.Json.JsonSerializer.Serialize(
            auftrag, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Contains("\"empfangsbevollmaechtigter\"", json);
        Assert.Contains("\"anrede\":\"Firma\"", json);
        Assert.Contains("\"telefon\":\"06001 123456\"", json);

        // 2) Die API nimmt den Auftrag an und erzeugt den XML-Block.
        var dto = ElsterAuftragMapper.ZuMeldung(auftrag, Bundesland.NordrheinWestfalen);
        var xml = GrundsteuerXmlBuilder.Erzeuge(dto, Optionen()).Xml;

        Assert.Contains("<Empfangsv>", xml);
        Assert.Contains("<E7404613>Muster Verwaltung GmbH</E7404613>", xml);
        Assert.Contains("<E7404622>Echzell</E7404622>", xml);
        Assert.Contains("<E7412201>06001 123456</E7412201>", xml);
        Assert.Empty(Validiere("Grundsteuerwert", xml));
    }

    [Fact]
    public void EigentuemerHausnummerZusatz_WirdUebermittelt()
    {
        var meldung = Meldung(Bundesland.NordrheinWestfalen);
        foreach (var eigentuemer in meldung.Eigentuemer)
        {
            eigentuemer.Hausnummer = "7";
            eigentuemer.HausnummerZusatz = "a";
        }

        var xml = GrundsteuerXmlBuilder.Erzeuge(meldung, Optionen()).Xml;

        Assert.Contains("<E7404525>7</E7404525>", xml);
        Assert.Contains("<E7404526>a</E7404526>", xml);
        var fehler = Validiere("Grundsteuerwert", xml);
        Assert.True(fehler.Count == 0, string.Join(" | ", fehler));
    }

    [Fact]
    public void AlleBeispielmeldungenSindSchemaValide()
    {
        var saetze = TestdatenFactory.Alle().Concat(TestdatenFactory.MitEndzustaenden()).ToList();
        Assert.NotEmpty(saetze);

        var verstoesse = new List<string>();
        foreach (var satz in saetze)
        {
            var datenArt = satz.Meldung.BundeslandInfo.Datenart;
            var xml = GrundsteuerXmlBuilder.Erzeuge(satz.Meldung, Optionen()).Xml;
            verstoesse.AddRange(Validiere(datenArt, xml).Select(f => $"{satz.Bezeichnung} ({datenArt}): {f}"));
        }

        Assert.True(verstoesse.Count == 0, string.Join(Environment.NewLine, verstoesse));
    }

    // =============================================================================================
    //  Golden Files
    // =============================================================================================

    /// <summary>
    /// Vergleich gegen eingecheckte Referenzdateien. Sie zeigen im Code-Review, was sich an der
    /// Übermittlung fachlich ändert - ein reiner Schema-Test würde eine verschobene Fläche nicht
    /// bemerken, solange sie das Format einhält.
    /// </summary>
    [Theory]
    [MemberData(nameof(Datenarten))]
    public void GoldenFileStimmt(string datenArt)
    {
        var xml = GrundsteuerXmlBuilder.Erzeuge(Meldung(LandFuer(datenArt)), Optionen()).Xml;

        var pfad = Path.Combine(Basis, "Elster", "Golden", $"{datenArt}.xml");
        if (Environment.GetEnvironmentVariable("ELSTER_GOLDEN_NEU") == "1")
        {
            var ziel = Path.Combine(QuellVerzeichnis(), "Golden", $"{datenArt}.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
            File.WriteAllText(ziel, xml);
            return;
        }

        Assert.True(File.Exists(pfad), $"Golden File fehlt: {pfad}");
        Assert.Equal(Normalisiere(File.ReadAllText(pfad)), Normalisiere(xml));
    }

    // =============================================================================================
    //  Fachliche Einzelprüfungen
    // =============================================================================================

    [Fact]
    public void UmschlagTraegtDatenartUndEmpfaenger()
    {
        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.Hessen), Optionen());
        var wurzel = ergebnis.Dokument.Root!;
        XNamespace umschlag = "http://www.elster.de/elsterxml/schema/v11";

        Assert.Equal("Elster", wurzel.Name.LocalName);
        Assert.Equal("ElsterErklaerung", wurzel.Element(umschlag + "TransferHeader")?.Element(umschlag + "Verfahren")?.Value);
        Assert.Equal("GrundsteuerHE", wurzel.Element(umschlag + "TransferHeader")?.Element(umschlag + "DatenArt")?.Value);
        Assert.Equal("2601", wurzel.Descendants(umschlag + "Empfaenger").Single().Value);
        Assert.Null(wurzel.Element(umschlag + "TransferHeader")?.Element(umschlag + "Testmerker"));
    }

    [Fact]
    public void TestmerkerWirdNurAufAnforderungGesetzt()
    {
        var opt = new ElsterXmlOptionen { Testmerker = "700000004", NutzdatenTicket = "t" };
        var xml = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.Hessen), opt).Xml;
        Assert.Contains("<Testmerker>700000004</Testmerker>", xml);
    }

    [Fact]
    public void PlatzhalterIdNrWirdNichtUebermittelt()
    {
        var m = Meldung(Bundesland.Hessen);
        m.Eigentuemer[0].IdNummer = "…471"; // so kommt sie aus der Datenbank (nur Hash + letzte Drei)

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(m, Optionen());

        // Der erste Eigentümer hat nur den Platzhalter: kein E7404519, kein "…" im XML.
        Assert.DoesNotContain("…", ergebnis.Xml);
        // nur der zweite Eigentümer trägt eine echte IdNr
        Assert.Single(ergebnis.Dokument.Descendants(), e => e.Name.LocalName == "E7404519");
        Assert.Contains(ergebnis.Hinweise, h => h.Contains("Identifikationsnummer"));
    }

    [Fact]
    public void HessenErklaertKeinenBodenrichtwert()
    {
        var m = Meldung(Bundesland.Hessen);
        Assert.NotNull(m.Bodenrichtwert); // im Formular erfasst ...

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(m, Optionen());

        Assert.DoesNotContain("E7403011", ergebnis.Xml); // ... im Schema von Hessen aber nicht vorgesehen
        Assert.Contains(ergebnis.Hinweise, h => h.Contains("Bodenrichtwert"));
    }

    [Fact]
    public void BadenWuerttembergErklaertBodenrichtwertUndFlaeche()
    {
        var xml = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.BadenWuerttemberg), Optionen()).Xml;

        Assert.Contains("<E7403010>612</E7403010>", xml);
        Assert.Contains("<E7403011>230,00</E7403011>", xml);
        Assert.DoesNotContain("E7423615", xml); // keine Wohnfläche in BW
    }

    [Fact]
    public void MiteigentumWirdAlsBruchUebermittelt()
    {
        var m = Meldung(Bundesland.Bayern);
        Assert.Equal(2, m.Eigentuemer.Count);

        var xml = GrundsteuerXmlBuilder.Erzeuge(m, Optionen()).Xml;

        Assert.Contains("<E7404570>1</E7404570>", xml);
        Assert.Contains("<E7404571>2</E7404571>", xml);
        Assert.Contains("<E7401340>7</E7401340>", xml); // Grundstücksgemeinschaft natürlicher Personen
    }

    [Fact]
    public void VorsatzTraegtDasOrdnungskriteriumDesLandes()
    {
        // Hessen: Aktenzeichen (OrdNrArt A), Hamburg: Steuernummer (OrdNrArt S)
        var hessen = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.Hessen), Optionen()).Xml;
        Assert.Contains("<OrdNrArt>A</OrdNrArt>", hessen);
        Assert.Contains("<Aktenzeichen>", hessen);

        var hamburg = GrundsteuerXmlBuilder.Erzeuge(Meldung(Bundesland.Hamburg), Optionen()).Xml;
        Assert.Contains("<OrdNrArt>S</OrdNrArt>", hamburg);
        Assert.Contains("<StNr>", hamburg);
    }

    [Fact]
    public void FehlenderBodenrichtwertWirdGemeldet()
    {
        var m = Meldung(Bundesland.NordrheinWestfalen);
        m.Bodenrichtwert = null;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(m, Optionen());

        Assert.Contains(ergebnis.Hinweise, h => h.Contains("Bodenrichtwert"));
    }

    // =============================================================================================
    //  Formate und Schlüsselwerte
    // =============================================================================================

    [Theory]
    [InlineData(0.5, 1, 2)]
    [InlineData(0.25, 1, 4)]
    [InlineData(0.3333, 3333, 10000)]
    [InlineData(1.0, 1, 1)]
    [InlineData(0.75, 3, 4)]
    [InlineData(0.125, 1, 8)]
    public void EigentumsanteilWirdAlsEchterBruchAbgebildet(double anteil, int zaehler, int nenner)
    {
        var (z, n) = ElsterWerte.Bruch((decimal)anteil);
        Assert.Equal(zaehler, z);
        Assert.Equal(nenner, n);
    }

    [Theory]
    [InlineData(230, "230,00")]
    [InlineData(12.5, "12,50")]
    [InlineData(1234.567, "1234,57")]
    public void BetraegeTragenImmerZweiNachkommastellen(double wert, string erwartet)
    {
        Assert.Equal(erwartet, ElsterWerte.Betrag((decimal)wert));
    }

    [Theory]
    [InlineData(612, "612")]
    [InlineData(612.4, "612")]
    [InlineData(612.6, "613")]
    public void FlaechenSindGanzzahlenOhneTausendertrennzeichen(double wert, string erwartet)
    {
        Assert.Equal(erwartet, ElsterWerte.Ganzzahl((decimal)wert));
    }

    [Theory]
    [InlineData(Grundstuecksart.Unbebaut, "1")]
    [InlineData(Grundstuecksart.Einfamilienhaus, "2")]
    [InlineData(Grundstuecksart.Mietwohngrundstueck, "4")]
    [InlineData(Grundstuecksart.SonstigesBebautesGrundstueck, "9")]
    public void GrundstuecksartenWerdenAufDieElsterCodesAbgebildet(Grundstuecksart art, string code)
    {
        Assert.Equal(code, ElsterWerte.GrundstuecksartCode(art));
    }

    [Fact]
    public void LandwirtschaftOhneBetriebsangabenWirdAlsUnvollstaendigGemeldet()
    {
        // Grundstücksart umgestellt, aber weder Nutzungen noch Betriebsangaben: der Builder baut
        // GW3/GW3A und sagt, was fehlt - statt ein Grundvermögen-GW2 zu erzeugen.
        var m = Meldung(Bundesland.NordrheinWestfalen);
        m.Grundstuecksart = GrundsteuerPortal.Core.Domain.Grundstuecksart.LandForstwirtschaft;

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(m, Optionen());

        Assert.Contains(ergebnis.Hinweise, h => h.Contains("Anlage GW3"));
        Assert.Contains(ergebnis.Hinweise, h => h.Contains("GW3A"));
        Assert.Contains("<GW3>", ergebnis.Xml);
        Assert.DoesNotContain("E7401322", ergebnis.Xml);
    }

    // =============================================================================================
    //  Testdaten
    // =============================================================================================

    private static ElsterXmlOptionen Optionen() => new()
    {
        NutzdatenTicket = "golden-ticket-0001",
        HerstellerId = "74931",
        ProduktName = "GrundsteuerPortal",
        ProduktVersion = "1.0/0",
        Copyright = null
    };

    /// <summary>
    /// Eine feste, vollständige Meldung je Bundesland. Die Nummern entstehen mit denselben
    /// Prüfziffernverfahren, die auch der Validator verwendet - so kann der Test nicht an einer
    /// erfundenen Nummer scheitern, die kein Finanzamt annehmen würde.
    /// </summary>
    private static GrundsteuerMeldungDto Meldung(Bundesland land)
    {
        var info = BundeslandKatalog.Fuer(land);

        var meldung = new GrundsteuerMeldungDto
        {
            Bundesland = land,
            Erklaerungsart = Erklaerungsart.Erstmalig,
            Hauptfeststellungszeitpunkt = 2022,
            Bundesfinanzamtsnummer = info.Ordnungskriterium == Ordnungskriterium.Steuernummer ? "2216" : "2601",
            FinanzamtName = "Finanzamt Musterstadt",
            Grundstuecksart = Grundstuecksart.Einfamilienhaus,
            Gemarkung = "Echzell",
            Gemarkungsnummer = "000123",
            Flur = "7",
            FlurstueckZaehler = "142",
            FlurstueckNenner = "3",
            Grundbuchblatt = "4711",
            Grundstuecksflaeche = 612m,
            Wohnflaeche = 128m,
            Nutzflaeche = 24m,
            Baujahr = 1978,
            Bodenrichtwert = 230m,
            DurchschnittlicherBodenrichtwert = 210m,
            Wohnlage = Wohnlage.Normal,
            Lage = new AdresseDto
            {
                Strasse = "Hauptstraße",
                Hausnummer = "12",
                HausnummerZusatz = "a",
                Postleitzahl = "61209",
                Ort = "Echzell"
            }
        };

        meldung.Flurstuecke.Add(new FlurstueckDto
        {
            Gemarkung = "Echzell", Flur = "7", Zaehler = "142", Nenner = "3", Flaeche = 412m, Anteil = 1m
        });
        meldung.Flurstuecke.Add(new FlurstueckDto
        {
            Gemarkung = "Echzell", Flur = "7", Zaehler = "143", Flaeche = 200m, Anteil = 1m
        });

        var idNrErsteZehn = "0247629135";
        meldung.Eigentuemer.Add(new EigentuemerDto
        {
            Art = EigentuemerArt.NatuerlichePerson,
            Anrede = Anrede.Frau,
            Vorname = "Lyra",
            Name = "Lange",
            IdNummer = idNrErsteZehn + ElsterFormate.BerechneIdNrPruefziffer(idNrErsteZehn),
            Strasse = "Hauptstraße",
            Hausnummer = "12",
            Postleitzahl = "61209",
            Ort = "Echzell",
            Geburtsdatum = new DateTime(1980, 5, 17, 0, 0, 0, DateTimeKind.Unspecified),
            Anteil = 0.5m
        });

        var zweiteIdNrErsteZehn = "1123456789";
        meldung.Eigentuemer.Add(new EigentuemerDto
        {
            Art = EigentuemerArt.NatuerlichePerson,
            Anrede = Anrede.Herr,
            Vorname = "Jonas",
            Name = "Lange",
            IdNummer = zweiteIdNrErsteZehn + ElsterFormate.BerechneIdNrPruefziffer(zweiteIdNrErsteZehn),
            Strasse = "Hauptstraße",
            Hausnummer = "12",
            Postleitzahl = "61209",
            Ort = "Echzell",
            Geburtsdatum = new DateTime(1979, 3, 2, 0, 0, 0, DateTimeKind.Unspecified),
            Anteil = 0.5m
        });

        if (info.Ordnungskriterium == Ordnungskriterium.Steuernummer)
            meldung.Steuernummer = GueltigeSteuernummer(land, "221600160001");
        else
            meldung.Aktenzeichen = GueltigesAktenzeichen(land);

        return meldung;
    }

    private static string GueltigeSteuernummer(Bundesland land, string ersteZwolf)
    {
        var kandidaten = ElsterFormate.BerechneSteuernummerPruefziffern(ersteZwolf, land);
        Assert.NotEmpty(kandidaten);
        return ersteZwolf + kandidaten.First().ToString();
    }

    /// <summary>Aktenzeichen im Einheitswertformat: 17 Stellen, die fünfte ist 0, 4 oder 5.</summary>
    private static string GueltigesAktenzeichen(Bundesland land) => land switch
    {
        Bundesland.NordrheinWestfalen => "2719467770503", // 13-stelliges NRW-Aktenzeichen
        _ => "11210815081500000"                          // 17-stelliges Verbundformat
    };

    // =============================================================================================
    //  Infrastruktur
    // =============================================================================================

    /// <summary>Prüft nur die Fachdaten (E88) - der Umschlag hat ein eigenes Schema.</summary>
    private static IReadOnlyList<string> Validiere(string datenArt, string xml)
    {
        var schemaPfad = Path.Combine(Basis, "Elster", "Schemas", $"{datenArt}-2.xsd");
        Assert.True(File.Exists(schemaPfad), $"Schema fehlt: {schemaPfad}");

        var schemata = new XmlSchemaSet();
        schemata.Add(null, schemaPfad);

        var dokument = XDocument.Parse(xml);
        var fachdaten = dokument.Descendants().First(e => e.Name.LocalName == "E88");

        var fehler = new List<string>();
        new XDocument(new XElement(fachdaten)).Validate(schemata,
            (_, e) => fehler.Add($"{e.Severity}: {e.Message}"));
        return fehler;
    }

    private static string Normalisiere(string xml) => xml.Replace("\r\n", "\n").TrimEnd();

    /// <summary>Wurzel des Repositorys, um Golden Files an der Quelle zu schreiben.</summary>
    private static string QuellVerzeichnis()
    {
        var verzeichnis = new DirectoryInfo(Basis);
        while (verzeichnis is not null &&
               !Directory.Exists(Path.Combine(verzeichnis.FullName, "src", "GrundsteuerPortal.Core")))
            verzeichnis = verzeichnis.Parent;

        return verzeichnis is null
            ? Path.Combine(Basis, "Elster")
            : Path.Combine(verzeichnis.FullName, "tests", "GrundsteuerPortal.Tests", "Elster");
    }
}
