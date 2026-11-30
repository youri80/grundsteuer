using GrundsteuerPortal.Core.Domain;

namespace GrundsteuerPortal.Core.ElsterApi;

/// <summary>
/// Prüfungen, die aus den amtlichen Applikationsbedingungen (ERiC) stammen und sich mit dem XSD
/// allein nicht abbilden lassen: dort sind die Felder optional, erst ERiC rechnet nach.
///
/// Umgesetzt ist die Regel „Summe_AnteiligeFlaechenGrundvermoegegen_Unstimmig_BUND" bzw. „…_BW":
/// Die Summe der im Hauptvordruck angegebenen Flurstücksflächen × Anteil muss der im zweiten
/// Abschnitt angegebenen Fläche des Grund und Bodens entsprechen (Toleranz 1 m², Abrundung laut
/// BMF-Vorgabe). Verletzt man sie, wird die Erklärung abgewiesen - und zwar erst beim Finanzamt.
/// </summary>
public static class ElsterAuftragPruefer
{
    /// <summary>Toleranz der amtlichen Regel in m².</summary>
    public const decimal ToleranzM2 = 1m;

    public sealed record Flaechenvergleich(
        bool GiltFuerDiesenAuftrag,
        decimal SummeGewichtet,
        decimal? Grundstuecksflaeche,
        string Datenart)
    {
        public decimal Abweichung =>
            Grundstuecksflaeche is null ? 0m : Math.Abs(SummeGewichtet - Grundstuecksflaeche.Value);

        public bool Stimmig => !GiltFuerDiesenAuftrag || Grundstuecksflaeche is null || Abweichung <= ToleranzM2;
    }

    /// <summary>
    /// Vergleicht die gewichtete Flurstückssumme mit der erklärten Grundstücksfläche.
    /// Geprüft wird nur, wo ELSTER die Regel kennt (Bundesmodell und Baden-Württemberg) und wo
    /// eine Grundstücksfläche erklärt ist - sonst leitet der Builder sie ohnehin aus den
    /// Flurstücken ab und beide Werte sind gleich.
    /// </summary>
    public static Flaechenvergleich VergleicheBodenflaechen(ElsterAuftrag auftrag)
    {
        var datenart = DatenartFuer(auftrag.Erklaerung.Bundesland);
        var gilt = datenart is "Grundsteuerwert" or "GrundsteuerBW";

        var summe = auftrag.Grundstueck.Flurstuecke
            .Where(f => f.FlaecheM2 is not null && f.Anteil.Nenner > 0)
            .Sum(f => f.FlaecheM2!.Value * f.Anteil.Zaehler / f.Anteil.Nenner);

        return new Flaechenvergleich(gilt, summe, auftrag.Grundstueck.GrundstuecksflaecheM2, datenart);
    }

    /// <summary>Datenart eines Bundeslandes aus dem Kürzel - leer, wenn das Kürzel unbekannt ist.</summary>
    public static string DatenartFuer(string? kuerzel)
    {
        if (string.IsNullOrWhiteSpace(kuerzel)) return string.Empty;

        foreach (var land in Enum.GetValues<Bundesland>())
            if (string.Equals(land.KurzName(), kuerzel.Trim(), StringComparison.OrdinalIgnoreCase))
                return BundeslandKatalog.Fuer(land).Datenart;

        return string.Empty;
    }
}
