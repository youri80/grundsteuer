using System.Net;
using System.Net.Http.Json;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.ElsterApi;
using GrundsteuerPortal.Elster.Api.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Integrationstests gegen die echte ELSTER-API (HTTP-Pipeline, JSON-Vertrag, Mapper, Builder,
/// XSD-Prüfung). Je Modell drei Datensätze: Standardfall, mehrere Eigentümer mit
/// Empfangsvollmacht und ein Fall mit Auslandsanschrift, Postfach und Testmerker.
/// </summary>
public class ElsterApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly ElsterSchemaPruefer _schema;

    public ElsterApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        _schema = factory.Services.GetRequiredService<ElsterSchemaPruefer>();
    }

    public static IEnumerable<object[]> Faelle()
    {
        var laender = new[]
        {
            Bundesland.NordrheinWestfalen,
            Bundesland.BadenWuerttemberg,
            Bundesland.Bayern,
            Bundesland.Hessen,
            Bundesland.Hamburg,
            Bundesland.Niedersachsen
        };

        foreach (var land in laender)
        {
            yield return new object[] { $"{land}/Standard", Standard(land) };
            yield return new object[] { $"{land}/MehrereEigentuemer", MehrereEigentuemer(land) };
            yield return new object[] { $"{land}/AuslandPostfachTestmerker", AuslandPostfach(land) };
        }
    }

    [Theory]
    [MemberData(nameof(Faelle))]
    public async Task Api_ErzeugtSchemaValidesXml(string fall, ElsterAuftrag auftrag)
    {
        var antwort = await _client.PostAsJsonAsync("/api/elster/v1/validierungen", auftrag);

        Assert.True(antwort.StatusCode == HttpStatusCode.OK,
            $"{fall}: HTTP {(int)antwort.StatusCode} – {await antwort.Content.ReadAsStringAsync()}");

        var ergebnis = await antwort.Content.ReadFromJsonAsync<ElsterAntwort>();
        Assert.NotNull(ergebnis);
        Assert.Equal("Geprueft", ergebnis!.Status);
        Assert.False(string.IsNullOrWhiteSpace(ergebnis.Xml), $"{fall}: kein XML erzeugt.");
        Assert.Empty(ergebnis.Fehler);

        // Unabhängig von der API noch einmal gegen das amtliche Schema prüfen.
        var schemaFehler = _schema.Pruefe(ergebnis.DatenArt!, ergebnis.Xml!);
        Assert.True(schemaFehler.Count == 0,
            $"{fall}: {string.Join(" | ", schemaFehler.Select(h => h.Meldung))}");
    }

    [Fact]
    public async Task FalschesOrdnungskriterium_WirdAbgelehnt()
    {
        var auftrag = Basis(Bundesland.Hamburg);
        auftrag.Erklaerung.Ordnungsbegriff.Art = "A"; // Hamburg führt eine Steuernummer

        var antwort = await _client.PostAsJsonAsync("/api/elster/v1/validierungen", auftrag);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, antwort.StatusCode);
        var ergebnis = await antwort.Content.ReadFromJsonAsync<ElsterAntwort>();
        Assert.Equal("AUFTRAG_UNGUELTIG", ergebnis!.Code);
        Assert.Contains(ergebnis.Fehler, f => f.Meldung.Contains("Ordnungskriterium"));
    }

    [Fact]
    public async Task UnvollstaendigeAnteile_WerdenAbgelehnt()
    {
        var auftrag = Basis(Bundesland.NordrheinWestfalen);
        auftrag.Eigentuemer[0].Anteil = new BruchAuftrag { Zaehler = 1, Nenner = 2 };

        var antwort = await _client.PostAsJsonAsync("/api/elster/v1/validierungen", auftrag);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, antwort.StatusCode);
        var ergebnis = await antwort.Content.ReadFromJsonAsync<ElsterAntwort>();
        Assert.Contains(ergebnis!.Fehler, f => f.Meldung.Contains("Eigentumsanteile"));
    }

    // -----------------------------------------------------------------------------------------
    //  Datensätze
    // -----------------------------------------------------------------------------------------

    /// <summary>Grundauftrag mit allen Pflichtangaben des jeweiligen Modells.</summary>
    private static ElsterAuftrag Basis(Bundesland land)
    {
        var info = BundeslandKatalog.Fuer(land);
        var steuernummer = info.Ordnungskriterium == Ordnungskriterium.Steuernummer;

        return new ElsterAuftrag
        {
            SchemaVersion = "1.0",
            ClientReferenz = Guid.NewGuid(),
            Erklaerung = new ErklaerungAuftrag
            {
                Bundesland = land.KurzName(),
                Zeitraum = 2022,
                Ordnungsbegriff = new OrdnungsbegriffAuftrag
                {
                    Art = steuernummer ? "S" : "A",
                    Wert = steuernummer ? "2601000000001" : "0012345678901"
                },
                Finanzamt = new FinanzamtAuftrag
                {
                    Bundesfinanzamtsnummer = "2601",
                    Name = "Finanzamt Muster"
                }
            },
            Grundstueck = new GrundstueckAuftrag
            {
                Art = nameof(Grundstuecksart.Einfamilienhaus),
                Lage = new AdresseAuftrag
                {
                    Strasse = "Hauptstraße",
                    Hausnummer = "12",
                    Postleitzahl = "61209",
                    Ort = "Echzell"
                },
                Gemarkung = "Echzell",
                Flur = "12",
                Grundbuchblatt = "4711",
                GrundstuecksflaecheM2 = 850,
                Flurstuecke =
                {
                    new FlurstueckAuftrag
                    {
                        Gemarkung = "Echzell",
                        Flur = "12",
                        Zaehler = "123",
                        Nenner = "0",
                        FlaecheM2 = 850
                    }
                }
            },
            Gebaeude = new GebaeudeAuftrag
            {
                WohnflaecheM2 = 140,
                NutzflaecheM2 = 40,
                Baujahr = 1998,
                Bodenrichtwert = 210m,
                IstDenkmalgeschuetzt = false,
                IstSozialerWohnungsbau = false
            },
            Eigentuemer =
            {
                new EigentuemerAuftrag
                {
                    Art = nameof(EigentuemerArt.JuristischePerson),
                    Anrede = nameof(Anrede.Firma),
                    Name = "Muster Verwaltung GmbH",
                    WirtschaftsIdNr = "DE123456789",
                    Anschrift = new AdresseAuftrag
                    {
                        Strasse = "Hauptstraße",
                        Hausnummer = "12",
                        Postleitzahl = "61209",
                        Ort = "Echzell"
                    },
                    Anteil = new BruchAuftrag { Zaehler = 1, Nenner = 1 }
                }
            }
        };
    }

    private static ElsterAuftrag Standard(Bundesland land) => Basis(land);

    private static ElsterAuftrag MehrereEigentuemer(Bundesland land)
    {
        var auftrag = Basis(land);
        auftrag.Eigentuemer[0].Anteil = new BruchAuftrag { Zaehler = 1, Nenner = 2 };
        auftrag.Eigentuemer.Add(new EigentuemerAuftrag
        {
            Art = nameof(EigentuemerArt.NatuerlichePerson),
            Anrede = nameof(Anrede.Frau),
            Vorname = "Anna",
            Name = "Beispiel",
            Steuernummer = "2601000000002",
            Anschrift = new AdresseAuftrag
            {
                Strasse = "Wetterauer Straße",
                Hausnummer = "7",
                HausnummerZusatz = "a",
                Postleitzahl = "61209",
                Ort = "Echzell"
            },
            Anteil = new BruchAuftrag { Zaehler = 1, Nenner = 2 }
        });

        // Empfangsbevollmächtigter: einer der Eigentümer (Bruchteilsgemeinschaft).
        auftrag.Empfangsbevollmaechtigter = new BevollmaechtigterAuftrag
        {
            Anrede = nameof(Anrede.Firma),
            Name = "Muster Verwaltung GmbH",
            Anschrift = new AdresseAuftrag
            {
                Strasse = "Hauptstraße",
                Hausnummer = "12",
                Postleitzahl = "61209",
                Ort = "Echzell"
            },
            Telefon = "06001 123456",
            IstBruchteilsgemeinschaft = true
        };

        return auftrag;
    }

    private static ElsterAuftrag AuslandPostfach(Bundesland land)
    {
        var auftrag = Basis(land);
        auftrag.Testmerker = "700000004";

        auftrag.Empfangsbevollmaechtigter = new BevollmaechtigterAuftrag
        {
            Anrede = nameof(Anrede.Firma),
            Name = "Alpen Verwaltung AG",
            Anschrift = new AdresseAuftrag
            {
                Strasse = "Alpenstraße",
                Hausnummer = "3",
                Ort = "Wien"
            },
            Postfach = "123456",
            ImAusland = true,
            AuslandsPostleitzahl = "1010",
            Land = "038",
            Telefon = "+43 1 2345678"
        };

        return auftrag;
    }
}
