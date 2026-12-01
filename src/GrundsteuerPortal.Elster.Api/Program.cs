using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.ElsterApi;
using GrundsteuerPortal.Elster.Api.Contracts;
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

// Die OpenAPI-Beschreibung entsteht aus den Endpunkten und den Vertragstypen; sie wird unter
// /openapi/v1.json ausgeliefert und beim Build als openapi.json abgelegt.
builder.Services.AddOpenApi();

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

app.MapOpenApi();

app.MapGet("/healthz", (ElsterSchemaPruefer schema) => Results.Ok(
        new HealthAntwort("ok", ElsterAuftragsDienst.Vertragsversion, schema.Datenarten.Order().ToArray())))
    .WithTags("System")
    .WithSummary("Lebenszeichen und Stand der Fachschemata")
    .WithDescription("Antwortet auch dann, wenn ELSTER nicht erreichbar ist. Nennt die Datenarten, "
                     + "gegen deren Schema die API prüft.")
    .Produces<HealthAntwort>(StatusCodes.Status200OK);

// Katalog, den das Portal für die Formularsteuerung cacht (ETag-fähig; vorerst ohne ETag, weil
// sich der Katalog nur mit einem Release ändert).
app.MapGet("/api/elster/v1/laenderkatalog", () => Results.Ok(
        BundeslandKatalog.Alle.Values
            .OrderBy(i => i.AnzeigeName, StringComparer.Ordinal)
            .Select(i => new LaenderkatalogEintrag(
                i.Bundesland.KurzName(),
                i.AnzeigeName,
                i.Datenart,
                i.Modell.ToString(),
                i.Ordnungskriterium.ToString(),
                i.AktenzeichenFormat.ToString(),
                // Maßgeblich ist das Schema: nur Bundesmodell und BW fragen den Bodenrichtwert ab -
                // nicht das Katalog-Flag BrauchtBodenrichtwert, das hier bewusst nicht weitergegeben wird.
                i.Modell is GrundsteuerModell.Bundesmodell or GrundsteuerModell.ModifiziertesBodenwertmodell,
                i.BrauchtGebaeudeflaechen,
                i.BrauchtWohnlage))
            .ToArray()))
    .WithTags("Katalog")
    .WithSummary("Bundesländer, Datenarten und Formularsteuerung")
    .WithDescription("Je Bundesland: ELSTER-Datenart, Modell, Ordnungskriterium und die Schalter, "
                     + "die die Maske braucht. Die Reihenfolge ist alphabetisch nach Anzeigename.")
    .Produces<LaenderkatalogEintrag[]>(StatusCodes.Status200OK);

// Nur prüfen: XML erzeugen und gegen das Schema validieren, nichts senden.
app.MapPost("/api/elster/v1/validierungen", (ElsterAuftrag auftrag, ElsterAuftragsDienst dienst) =>
    {
        var (status, antwort) = dienst.Pruefen(auftrag);
        return Results.Json(antwort, statusCode: status);
    })
    .WithTags("Prüfung")
    .WithSummary("Auftrag prüfen, XML erzeugen und gegen das Fachschema validieren")
    .WithDescription("Trockenlauf ohne Versand. 200 = geprüft, 422 = Auftrag oder Schema verletzt "
                     + "(die Antwort nennt Feld und Meldung je Hinweis).")
    .Accepts<ElsterAuftrag>("application/json")
    .Produces<ElsterAntwort>(StatusCodes.Status200OK)
    .Produces<ElsterAntwort>(StatusCodes.Status422UnprocessableEntity);

// Übermitteln: Idempotency-Key ist Pflicht, damit ein Wiederholungsversuch keine zweite
// Erklärung beim Finanzamt erzeugt.
app.MapPost("/api/elster/v1/uebermittlungen",
        (ElsterAuftrag auftrag, [FromHeader(Name = "Idempotency-Key")] string idempotenzSchluessel,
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
        })
    .WithTags("Übermittlung")
    .WithSummary("Auftrag an ELSTER übermitteln")
    .WithDescription("Der Header Idempotency-Key ist Pflicht; derselbe Schlüssel liefert beim "
                     + "Wiederholen dieselbe Antwort statt einer zweiten Erklärung. 202 = im "
                     + "Trockenlauf angenommen, 503 = ERiC nicht eingerichtet.")
    .Accepts<ElsterAuftrag>("application/json")
    .Produces<ElsterAntwort>(StatusCodes.Status200OK)
    .Produces<ElsterAntwort>(StatusCodes.Status202Accepted)
    .Produces<ElsterAntwort>(StatusCodes.Status400BadRequest)
    .Produces<ElsterAntwort>(StatusCodes.Status422UnprocessableEntity)
    .Produces<ElsterAntwort>(StatusCodes.Status503ServiceUnavailable);

app.MapGet("/api/elster/v1/uebermittlungen/{vorgangsId}",
        (string vorgangsId, ElsterAuftragsDienst dienst) =>
            dienst.Vorgang(vorgangsId) is { } antwort
                ? Results.Ok(antwort)
                : Results.NotFound(new FehlerAntwort("VORGANG_UNBEKANNT", vorgangsId)))
    .WithTags("Übermittlung")
    .WithSummary("Ergebnis eines Vorgangs abrufen")
    .WithDescription("Liefert die gespeicherte Antwort zu einer Vorgangs-ID. Vorgänge leben nur "
                     + "im Prozess; nach einem Neustart ist die ID unbekannt.")
    .Produces<ElsterAntwort>(StatusCodes.Status200OK)
    .Produces<FehlerAntwort>(StatusCodes.Status404NotFound);

app.Run();

/// <summary>Kennzeichnung für Integrationstests (WebApplicationFactory).</summary>
public partial class Program;
