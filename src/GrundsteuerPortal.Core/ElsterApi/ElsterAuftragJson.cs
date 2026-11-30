using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GrundsteuerPortal.Core.ElsterApi;

/// <summary>
/// Serialisierung des Vertrags v1 - eine Definition für beide Seiten.
///
/// Die API liest damit, die Vorschau im Portal schreibt damit; so kann die Anzeige nicht anders
/// aussehen als das, was tatsächlich übertragen wird (camelCase, keine Nullfelder, UTF-8 ohne
/// Escaping der Umlaute).
/// </summary>
public static class ElsterAuftragJson
{
    public static readonly JsonSerializerOptions Optionen = ErzeugeOptionen();

    private static JsonSerializerOptions ErzeugeOptionen()
    {
        var optionen = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            // Umlaute und Straßennamen bleiben lesbar - das JSON wird auch Menschen gezeigt.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        return optionen;
    }

    /// <summary>Der Auftrag als lesbares JSON (für Anzeige, Prüfung und Support).</summary>
    public static string Serialisiere(ElsterAuftrag auftrag) => JsonSerializer.Serialize(auftrag, Optionen);

    public static ElsterAuftrag? Deserialisiere(string json) =>
        JsonSerializer.Deserialize<ElsterAuftrag>(json, Optionen);
}
