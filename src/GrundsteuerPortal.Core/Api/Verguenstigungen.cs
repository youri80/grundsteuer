namespace GrundsteuerPortal.Core.Api;

/// <summary>
/// Vergünstigungen nach E7441201 (Anlage GW2, Ang_Verguenstigung/Gesamt).
/// Quelle: amtliches Fachschema Grundsteuerwert. Die Codes werden unverändert übermittelt.
/// </summary>
public static class Verguenstigungen
{
    public static readonly IReadOnlyList<(string Code, string Bezeichnung)> Alle = new[]
    {
        ("1", "Für das Grundstück wurde eine Förderzusage nach § 13 Absatz 3 des Wohnraumförderungsgesetzes e…"),
        ("2", "Für das Grundstück wurde eine Förderzusage nach dem Ersten oder Zweiten Wohnungsbaugesetz oder…"),
        ("3", "Das jeweilige Grundstück wird einer Wohnungsbaugesellschaft zugerechnet, deren Anteile mehrhei…"),
        ("4", "Das jeweilige Grundstück wird einer Wohnungsbaugesellschaft zugerechnet, die als gemeinnützig…"),
        ("5", "Das jeweilige Grundstück wird einer Genossenschaft oder einem Verein zugerechnet, für deren od…"),
    };

    public static bool IstGueltig(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Alle.Any(e => e.Code == code);
}
