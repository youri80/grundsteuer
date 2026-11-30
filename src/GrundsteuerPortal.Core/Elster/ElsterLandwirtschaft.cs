using GrundsteuerPortal.Core.Domain;

namespace GrundsteuerPortal.Core.Elster;

/// <summary>
/// Zuordnung der Tierarten zu den Feldkennungen der Anlage GW3A - in der Reihenfolge, die das
/// Schema verlangt. Innerhalb des Blocks „durchschnittlicher Bestand" ist sie nicht numerisch
/// (E7402250 steht zwischen E7402224 und E7402225), deshalb ist die Liste hier fest hinterlegt.
/// </summary>
public static class ElsterLandwirtschaft
{
    /// <summary>(Tierart, Feldkennung) in der Reihenfolge des Schemas.</summary>
    public static readonly IReadOnlyList<(TierartLuF Art, string Feld)> TierartenInSchemafolge = new[]
    {
        // ---- durchschnittlicher Tierbestand ----
        (TierartLuF.Alpakas, "E7402221"),
        (TierartLuF.DamtiereUnter1Jahr, "E7402222"),
        (TierartLuF.DamtiereAb1Jahr, "E7402223"),
        (TierartLuF.Legehennen, "E7402224"),
        (TierartLuF.LegehennenZugekauft, "E7402250"),
        (TierartLuF.ZuchtGefluegel, "E7402225"),
        (TierartLuF.Zuchtkaninchen, "E7402226"),
        (TierartLuF.Lamas, "E7402227"),
        (TierartLuF.PferdeUnter3Jahren, "E7402228"),
        (TierartLuF.PferdeAb3Jahren, "E7402229"),
        (TierartLuF.KaelberJungvieh, "E7402230"),
        (TierartLuF.Jungvieh1bis2Jahre, "E7402231"),
        (TierartLuF.Faersen, "E7402232"),
        (TierartLuF.RindviehMastKurz, "E7402233"),
        (TierartLuF.Kuehe, "E7402234"),
        (TierartLuF.ZuchtbullenZugochsen, "E7402235"),
        (TierartLuF.SchafeUnter1Jahr, "E7402236"),
        (TierartLuF.SchafeAb1Jahr, "E7402237"),
        (TierartLuF.Zuchtschweine, "E7402238"),
        (TierartLuF.StrausseZuchttiere, "E7402239"),
        (TierartLuF.StrausseJungtiere, "E7402240"),
        (TierartLuF.Ziegen, "E7402241"),

        // ---- Erzeugung (Veredlung) ----
        (TierartLuF.JungmasthuehnerBis6, "E7402251"),
        (TierartLuF.JungmasthuehnerUeber6, "E7402252"),
        (TierartLuF.Junghennen, "E7402253"),
        (TierartLuF.Mastenten, "E7402254"),
        (TierartLuF.MastentenAufzucht, "E7402255"),
        (TierartLuF.MastentenMast, "E7402256"),
        (TierartLuF.MastputenSelbsterzeugt, "E7402257"),
        (TierartLuF.MastputenZugekauft, "E7402258"),
        (TierartLuF.Jungputen, "E7402259"),
        (TierartLuF.Mastgaense, "E7402260"),
        (TierartLuF.Mastkaninchen, "E7402261"),
        (TierartLuF.RindviehMastLang, "E7402262"),
        (TierartLuF.LeichteFerkel, "E7402271"),
        (TierartLuF.Ferkel, "E7402272"),
        (TierartLuF.SchwereFerkelLeichteLaeufer, "E7402273"),
        (TierartLuF.Laeufer, "E7402274"),
        (TierartLuF.SchwereLaeufer, "E7402275"),
        (TierartLuF.Mastschweine, "E7402276"),
        (TierartLuF.Jungzuchtschweine, "E7402277"),

        // ---- Zukauf ----
        (TierartLuF.ZukaufLeichteFerkel, "E7402281"),
        (TierartLuF.ZukaufFerkel, "E7402282"),
        (TierartLuF.ZukaufSchwereFerkel, "E7402283"),
        (TierartLuF.ZukaufLaeufer, "E7402284"),
        (TierartLuF.ZukaufSchwereLaeufer, "E7402285")
    };

    /// <summary>Feldkennung einer Tierart (für Prüfungen und Diagnose).</summary>
    public static string? FeldFuer(TierartLuF art) =>
        TierartenInSchemafolge.FirstOrDefault(t => t.Art == art).Feld;
}
