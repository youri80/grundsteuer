namespace GrundsteuerPortal.Core.Api;

/// <summary>
/// Gebäudearten nach E7403212 (Anlage GW2, Angaben Nichtwohngebäude). Die Codes sind die
/// ELSTER-Werte - sie werden unverändert ins XML geschrieben, nicht die Bezeichnung.
/// Quelle: amtliches Fachschema Grundsteuerwert, Enum E7403212.
/// </summary>
public static class Gebaeudearten
{
    public static readonly IReadOnlyList<(string Code, string Bezeichnung)> Alle = new[]
    {
        ("1", "Gemischt genutzte Grundstücke (Wohnhäuser mit Mischnutzung)"),
        ("2", "Banken und ähnliche Geschäftshäuser"),
        ("3", "Bürogebäude, Verwaltungsgebäude"),
        ("4", "Gemeindezentren, Vereinsheime, Saalbauten, Veranstaltungsgebäude"),
        ("5", "Kindergärten (Kindertagesstätten), allgemeinbildende Schulen, berufsbildende Schulen, Hochschulen, Sonderschulen"),
        ("6", "Wohnheime, Internate, Alten- oder Pflegeheime"),
        ("7", "Krankenhäuser, Kliniken, Tageskliniken, Ärztehäuser"),
        ("8", "Beherbergungsstätten, Hotels, Verpflegungseinrichtungen"),
        ("9.1", "Sporthallen"),
        ("9.2", "Tennishallen"),
        ("9.3", "Freizeitbäder, Kur- und Heilbäder"),
        ("10.1", "Verbrauchermärkte"),
        ("10.2", "Kauf- und Warenhäuser"),
        ("10.3", "Autohäuser ohne Werkstatt"),
        ("11.1", "Betriebs- und Werkstätten eingeschossig oder mehrgeschossig ohne Hallenanteil; industrielle Produktionsgebäude, Massivbauweise"),
        ("11.2", "Betriebs- und Werkstätten, mehrgeschossig, hoher Hallenanteil; industrielle Produktionsgebäude, überwiegend Skelettbauweise"),
        ("12.1", "Lagergebäude ohne Mischnutzung, Kaltlager"),
        ("12.2", "Lagergebäude mit bis zu 25 Prozent Mischnutzung"),
        ("12.3", "Lagergebäude mit mehr als 25 Prozent Mischnutzung"),
        ("13", "Museen, Theater, Sakralbauten"),
        ("14", "Reithallen, ehemalige landwirtschaftliche Mehrzweckhallen, Scheunen und Ähnliches"),
        ("15", "Stallbauten"),
        ("16", "Hochgaragen, Tiefgaragen und Nutzfahrzeuggaragen"),
        ("17", "Einzelgaragen, Mehrfachgaragen"),
        ("18", "Carports und Ähnliches"),
    };

    public static string? Bezeichnung(string? code) =>
        Alle.FirstOrDefault(e => e.Code == code).Bezeichnung;

    public static bool IstGueltig(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Alle.Any(e => e.Code == code);
}
