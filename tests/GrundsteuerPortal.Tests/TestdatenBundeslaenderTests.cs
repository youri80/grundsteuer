using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Validation;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Hält die Testdatendatei <c>docs/testdaten-bundeslaender.md</c> ehrlich: Für jedes Bundesland muss
/// genau ein Wert hinterlegt sein, das Kriterium zum Katalog passen und die Format-/Prüfziffern-
/// prüfung bestehen. So kann die Datei nicht unbemerkt veralten.
/// </summary>
public class TestdatenBundeslaenderTests
{
    private static List<string[]> Tabelle()
    {
        var pfad = Path.Combine(AppContext.BaseDirectory, "testdaten-bundeslaender.md");
        Assert.True(File.Exists(pfad), $"Testdatendatei fehlt: {pfad}");

        return File.ReadAllLines(pfad)
            .Where(z => z.TrimStart().StartsWith('|'))
            .Select(z => z.Split('|', StringSplitOptions.TrimEntries))
            .Where(t => t.Length >= 6
                        && t[1] != "Bundesland"
                        && !t[1].StartsWith("---", StringComparison.Ordinal))
            .ToList();
    }

    private static Dictionary<string, Bundesland> LaenderNachName() =>
        Enum.GetValues<Bundesland>().ToDictionary(l => l.AnzeigeName(), l => l);

    [Fact]
    public void Testdaten_AlleBundeslaender_HabenGueltigesOrdnungskriterium()
    {
        var zeilen = Tabelle();
        var laender = LaenderNachName();

        Assert.Equal(Enum.GetValues<Bundesland>().Length, zeilen.Count);

        foreach (var t in zeilen)
        {
            Assert.True(laender.ContainsKey(t[1]), $"Unbekanntes Bundesland: {t[1]}");

            var land = laender[t[1]];
            var wert = t[3];

            var pruefung = t[2] == "Aktenzeichen"
                ? ElsterFormate.PruefeAktenzeichen(wert, land)
                : ElsterFormate.PruefeSteuernummerElster(wert, land);

            Assert.True(pruefung.IstGueltig, $"{t[1]}: {wert} – {pruefung.Meldung}");
        }
    }

    [Fact]
    public void Testdaten_KriteriumPasstZumBundeslandKatalog()
    {
        var laender = LaenderNachName();

        foreach (var t in Tabelle())
        {
            var land = laender[t[1]];
            var erwartet = BundeslandKatalog.Fuer(land).Ordnungskriterium == Ordnungskriterium.Steuernummer
                ? "Steuernummer"
                : "Aktenzeichen";

            Assert.Equal(erwartet, t[2]);
        }
    }
}
