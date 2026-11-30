using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.ElsterApi;
using GrundsteuerPortal.Elster.Api.Services;
using Microsoft.AspNetCore.Mvc;

// ELSTER-Kanal des Grundsteuerportals.
//
// Das Portal schickt einen JSON-Auftrag (Vertrag v1); diese API prüft ihn, erzeugt die Fachdaten,
// validiert sie gegen das amtliche Schema und übermittelt sie an ELSTER. Das Zertifikat bleibt in
// der Anwendung und kommt je Aufruf mit - die API speichert es nicht.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ElsterSchemaPruefer>();
builder.Services.AddSingleton<VorgangsAblage>();
builder.Services.AddSingleton<ElsterAuftragsDienst>();

// Dieselben JSON-Optionen wie in der Vorschau des Portals: was dort angezeigt wird, ist das, was
// hier gelesen wird.
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    o.SerializerOptions.DefaultIgnoreCondition =
        System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    o.SerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});

// Kein Request-Logging des Rumpfes: der Auftrag enthält Identifikationsnummern und den
// Zertifikats-PIN. Protokolliert werden nur Vorgangs-ID, Datenart und Status.
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

var app = builder.Build();

app.MapGet("/healthz", (ElsterSchemaPruefer schema) => Results.Ok(new
{
    status = "ok",
    vertragsversion = ElsterAuftragsDienst.Vertragsversion,
    schemata = schema.Datenarten.Order().ToArray()
}));

// Katalog, den das Portal für die Formularsteuerung cacht (ETag-fähig; vorerst ohne ETag, weil
// sich der Katalog nur mit einem Release ändert).
app.MapGet("/api/elster/v1/laenderkatalog", () => Results.Ok(
    BundeslandKatalog.Alle.Values
        .OrderBy(i => i.AnzeigeName, StringComparer.Ordinal)
        .Select(i => new
        {
            land = i.Bundesland.KurzName(),
            name = i.AnzeigeName,
            datenart = i.Datenart,
            modell = i.Modell.ToString(),
            ordnungskriterium = i.Ordnungskriterium.ToString(),
            aktenzeichenFormat = i.AktenzeichenFormat.ToString(),
            // Maßgeblich ist das Schema: nur Bundesmodell und BW fragen den Bodenrichtwert ab -
            // nicht das Katalog-Flag BrauchtBodenrichtwert, das hier bewusst nicht weitergegeben wird.
            brauchtBodenrichtwert = i.Modell is GrundsteuerModell.Bundesmodell
                or GrundsteuerModell.ModifiziertesBodenwertmodell,
            brauchtGebaeudeflaechen = i.BrauchtGebaeudeflaechen,
            brauchtWohnlage = i.BrauchtWohnlage
        })));

// Nur prüfen: XML erzeugen und gegen das Schema validieren, nichts senden.
app.MapPost("/api/elster/v1/validierungen", (ElsterAuftrag auftrag, ElsterAuftragsDienst dienst) =>
{
    var (status, antwort) = dienst.Pruefen(auftrag);
    return Results.Json(antwort, statusCode: status);
});

// Übermitteln: Idempotency-Key ist Pflicht, damit ein Wiederholungsversuch keine zweite
// Erklärung beim Finanzamt erzeugt.
app.MapPost("/api/elster/v1/uebermittlungen",
    (ElsterAuftrag auftrag, [FromHeader(Name = "Idempotency-Key")] string? idempotenzSchluessel,
        ElsterAuftragsDienst dienst) =>
    {
        if (string.IsNullOrWhiteSpace(idempotenzSchluessel))
            return Results.Json(new ElsterAntwort
            {
                ClientReferenz = auftrag.ClientReferenz,
                Status = "Fehlgeschlagen",
                Code = "IDEMPOTENZ_SCHLUESSEL_FEHLT",
                Fehler =
                {
                    new ElsterFeldHinweis
                    {
                        Meldung = "Der Header Idempotency-Key fehlt. Ohne ihn kann ein Wiederholungsversuch " +
                                  "eine zweite Erklärung beim Finanzamt auslösen.",
                        Schwere = "Fehler"
                    }
                }
            }, statusCode: StatusCodes.Status400BadRequest);

        var (status, antwort) = dienst.Uebermitteln(auftrag, idempotenzSchluessel);
        return Results.Json(antwort, statusCode: status);
    });

app.MapGet("/api/elster/v1/uebermittlungen/{vorgangsId}",
    (string vorgangsId, ElsterAuftragsDienst dienst) =>
        dienst.Vorgang(vorgangsId) is { } antwort
            ? Results.Ok(antwort)
            : Results.NotFound(new { code = "VORGANG_UNBEKANNT", vorgangsId }));

app.Run();

/// <summary>Kennzeichnung für Integrationstests (WebApplicationFactory).</summary>
public partial class Program;
