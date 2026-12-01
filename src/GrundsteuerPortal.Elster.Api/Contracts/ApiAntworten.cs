namespace GrundsteuerPortal.Elster.Api.Contracts;

/// <summary>
/// Antwort von <c>GET /healthz</c>. Bewusst ein eigener Typ statt eines anonymen Objekts:
/// OpenAPI kann nur benannte Typen als Schema beschreiben.
/// </summary>
public sealed record HealthAntwort(string Status, string Vertragsversion, string[] Schemata);

/// <summary>
/// Eine Zeile des Länderkatalogs. Das Portal steuert damit die Formularfelder, ohne die
/// Modellregeln selbst zu kennen.
/// </summary>
public sealed record LaenderkatalogEintrag(
    string Land,
    string Name,
    string Datenart,
    string Modell,
    string Ordnungskriterium,
    string AktenzeichenFormat,
    bool BrauchtBodenrichtwert,
    bool BrauchtGebaeudeflaechen,
    bool BrauchtWohnlage);

/// <summary>Fehlerantwort für unbekannte Ressourcen (HTTP 404).</summary>
public sealed record FehlerAntwort(string Code, string VorgangsId);
