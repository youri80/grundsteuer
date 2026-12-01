using System.Text.Json;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Prüft die eingecheckte OpenAPI-Beschreibung der ELSTER-API (<c>openapi.json</c>, beim Build
/// aus den Endpunkten erzeugt). Der Test hält die Datei und die Endpunkte zusammen: wer einen
/// Endpunkt umbenennt oder entfernt, ohne die Spezifikation neu zu erzeugen, sieht es hier.
/// </summary>
public class OpenApiTests
{
    private static JsonDocument Dokument()
    {
        var pfad = Path.Combine(AppContext.BaseDirectory, "openapi.json");
        Assert.True(File.Exists(pfad), $"openapi.json fehlt im Testausgabeverzeichnis: {pfad}");
        return JsonDocument.Parse(File.ReadAllText(pfad));
    }

    [Fact]
    public void Dokument_IstOpenApi_3_1()
    {
        using var dok = Dokument();
        var version = dok.RootElement.GetProperty("openapi").GetString();
        Assert.StartsWith("3.1", version);
    }

    [Fact]
    public void Dokument_EnthaeltAlleFuenfEndpunkte()
    {
        using var dok = Dokument();
        var pfade = dok.RootElement.GetProperty("paths");

        var erwartet = new (string Pfad, string Methode)[]
        {
            ("/healthz", "get"),
            ("/api/elster/v1/laenderkatalog", "get"),
            ("/api/elster/v1/validierungen", "post"),
            ("/api/elster/v1/uebermittlungen", "post"),
            ("/api/elster/v1/uebermittlungen/{vorgangsId}", "get")
        };

        foreach (var (pfad, methode) in erwartet)
        {
            Assert.True(pfade.TryGetProperty(pfad, out var eintrag), $"Pfad fehlt: {pfad}");
            Assert.True(eintrag.TryGetProperty(methode, out _), $"{methode.ToUpperInvariant()} fehlt: {pfad}");
        }
    }

    [Fact]
    public void Uebermittlung_MarkiertIdempotencyKeyAlsPflicht()
    {
        using var dok = Dokument();
        var parameter = dok.RootElement
            .GetProperty("paths").GetProperty("/api/elster/v1/uebermittlungen").GetProperty("post")
            .GetProperty("parameters").EnumerateArray()
            .Single(p => p.GetProperty("name").GetString() == "Idempotency-Key");

        Assert.Equal("header", parameter.GetProperty("in").GetString());
        Assert.True(parameter.GetProperty("required").GetBoolean());
    }

    [Fact]
    public void AuftragsUndAntworttypen_SindAlsSchemaBeschrieben()
    {
        using var dok = Dokument();
        var schemas = dok.RootElement.GetProperty("components").GetProperty("schemas");

        // Ohne diese Schemas wäre die Spezifikation für einen Client-Generator wertlos.
        Assert.True(schemas.TryGetProperty("ElsterAuftrag", out _));
        Assert.True(schemas.TryGetProperty("ElsterAntwort", out _));
        Assert.True(schemas.TryGetProperty("LaenderkatalogEintrag", out _));
    }
}
