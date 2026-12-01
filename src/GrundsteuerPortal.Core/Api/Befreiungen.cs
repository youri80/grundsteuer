namespace GrundsteuerPortal.Core.Api;

/// <summary>
/// Steuerbefreiungen nach E7401362 (Anlage GW2, Ang_Befreiung/Gesamt).
/// Quelle: amtliches Fachschema Grundsteuerwert. Die Codes werden unverändert übermittelt.
/// </summary>
public static class Befreiungen
{
    public static readonly IReadOnlyList<(string Code, string Bezeichnung)> Alle = new[]
    {
        ("1", "Grundbesitz, der von einer inländischen juristischen Person des öffentlichen Rechts für einen…"),
        ("2", "Grundbesitz, der vom Bundeseisenbahnvermögen für Verwaltungszwecke benutzt wird (§ 3 Absatz 1…"),
        ("3", "Grundbesitz, der von einer inländischen juristischen Person des öffentlichen Rechts oder einer…"),
        ("4", "Grundbesitz, der von einer Religionsgesellschaft, die Körperschaft des öffentlichen Rechts ist…"),
        ("5", "Dienstwohnungen der Geistlichen und Kirchendiener der Religionsgesellschaften, die Körperschaf…"),
        ("6", "Grundbesitz der Religionsgesellschaften, die Körperschaften des öffentlichen Rechts sind, und…"),
        ("7", "Grundbesitz, der dem Gottesdienst einer Religionsgesellschaft, die Körperschaft des öffentlich…"),
        ("8", "Bestattungsplätze (§ 4 Nummer 2 GrStG)"),
        ("9", "Dem öffentlichen Verkehr dienende Straßen, Wege, Plätze, Wasserstraßen, Häfen und Schienenwege…"),
        ("10", "Auf Verkehrsflughäfen und -landeplätzen alle Flächen, die unmittelbar zur Gewährleistung eines…"),
        ("11", "Fließende Gewässer und die ihren Abfluss regelnden Sammelbecken (§ 4 Nummer 3 Buchstabe c GrSt…"),
        ("12", "Grundflächen mit den im Interesse der Ordnung und Verbesserung der Wasser- und Bodenverhältnis…"),
        ("13", "Grundbesitz, der für Zwecke der Wissenschaft, des Unterrichts oder der Erziehung benutzt wird…"),
        ("14", "Grundbesitz, der für die Zwecke eines Krankenhauses benutzt wird (§ 4 Nummer 6 GrStG), wenn da…"),
        ("15", "Grundbesitz ausländischer Staaten, der für diplomatische Zwecke genutzt wird (Wiener Übereinko…"),
    };

    public static bool IstGueltig(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Alle.Any(e => e.Code == code);
}

/// <summary>
/// Befreiungen der Anlage GW3 (Land- und Forstwirtschaft) nach E7431362. Eigener Katalog,
/// weil die Codes sich von denen des Grundvermögens unterscheiden (nur 6, 16, 17, 18).
/// </summary>
public static class BefreiungenGw3
{
    public static readonly IReadOnlyList<(string Code, string Bezeichnung)> Alle = new[]
    {
        ("6", "Grundbesitz der Religionsgesellschaften, die Körperschaften des öffentlichen Rechts sind"),
        ("16", "Grundbesitz, der Lehr- oder Versuchszwecken dient (§ 6 Nr. 1 GrStG)"),
        ("17", "Grundbesitz der Bundeswehr, ausländischer Streitkräfte oder internationaler militärischer Einrichtungen"),
        ("18", "Grundbesitz, der unter § 4 Nr. 1 bis 4 GrStG fällt (§ 6 Nr. 3 GrStG)")
    };

    public static bool IstGueltig(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Alle.Any(e => e.Code == code);
}
