using System.Globalization;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Validation;

namespace GrundsteuerPortal.Core.Elster;

/// <summary>
/// Formatierung und Schlüsselwerte für die ELSTER-Fachdaten.
///
/// Die Schemata sind strenger als eine normale XML-Serialisierung: Zahlen sind Text mit
/// Dezimalkomma („230,00"), Ganzzahlen ohne führende Nullen, Aufzählungen sind Zifferncodes
/// („02" für Herrn) und Datumsangaben stehen als „TT.MM.JJJJ". Alles landet hier, damit die
/// Builder nur noch Werte einsetzen und keine Formatregeln streuen.
/// </summary>
public static class ElsterWerte
{
    private static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Geldbetrag mit genau zwei Nachkommastellen, z. B. Bodenrichtwert 230 → „230,00".</summary>
    public static string Betrag(decimal wert) =>
        wert.ToString("0.00", Deutsch);

    /// <summary>Ganzzahl ohne Nachkommastellen und ohne Tausendertrennzeichen (Flächen in m²).</summary>
    public static string Ganzzahl(decimal wert) =>
        decimal.Round(wert, 0, MidpointRounding.AwayFromZero).ToString("0", Deutsch);

    /// <summary>Baujahr und andere Jahreszahlen: vierstellig, ohne Trennung.</summary>
    public static string Jahr(int jahr) => jahr.ToString("0000", CultureInfo.InvariantCulture);

    /// <summary>Datum in der ELSTER-Schreibweise TT.MM.JJJJ.</summary>
    public static string Datum(DateTime datum) => datum.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Wandelt einen Eigentumsanteil als Dezimalbruch in Zähler und Nenner.
    /// 0,5 → 1/2; 0,25 → 1/4; 1 → 1/1; 0,3333 → 3333/10000.
    /// Der Wert wird nicht gerundet: was nicht exakt aufgeht, bleibt exakt falsch - besser als
    /// ein stillschweigend verschobener Eigentumsanteil im Bescheid.
    /// </summary>
    public static (int Zaehler, int Nenner) Bruch(decimal anteil)
    {
        if (anteil <= 0m) return (0, 1);

        // Auf höchstens sechs Nachkommastellen normalisieren, dann als echten Bruch kürzen.
        var skaliert = decimal.Round(anteil, 6, MidpointRounding.AwayFromZero);
        var zaehler = (int)(skaliert * 1_000_000m);
        var nenner = 1_000_000;

        var teiler = Ggt(zaehler, nenner);
        return (zaehler / teiler, nenner / teiler);
    }

    private static int Ggt(int a, int b)
    {
        while (b != 0)
        {
            var rest = a % b;
            a = b;
            b = rest;
        }
        return a == 0 ? 1 : a;
    }

    /// <summary>Anredeschlüssel nach ELSTER: 02 Herr, 03 Frau, 07 Firma, 08 Erbengemeinschaft, 15 WEG …</summary>
    public static string AnredeCode(Anrede anrede, EigentuemerArt art) => anrede switch
    {
        Anrede.Herr => "02",
        Anrede.Frau => "03",
        Anrede.Firma => "07",
        _ => art switch
        {
            EigentuemerArt.JuristischePerson => "07",
            EigentuemerArt.Personengesellschaft => "11",
            EigentuemerArt.Erbengemeinschaft => "08",
            EigentuemerArt.Weg => "15",
            _ => "01"
        }
    };

    /// <summary>Art des Grundstücks (E7401322): 1 unbebaut … 9 sonstiges bebautes Grundstück.</summary>
    public static string? GrundstuecksartCode(Grundstuecksart art) => art switch
    {
        Grundstuecksart.Unbebaut => "1",
        Grundstuecksart.Einfamilienhaus => "2",
        Grundstuecksart.Zweifamilienhaus => "3",
        Grundstuecksart.Mietwohngrundstueck => "4",
        Grundstuecksart.Wohnungseigentum => "5",
        Grundstuecksart.Teileigentum => "6",
        Grundstuecksart.Geschaeftsgrundstueck => "7",
        Grundstuecksart.GemischtGenutzt => "8",
        Grundstuecksart.SonstigesBebautesGrundstueck => "9",
        _ => null
    };

    /// <summary>Art der wirtschaftlichen Einheit (E7401310): 1 unbebaut, 2 bebaut, 3 Land-/Forstwirtschaft.</summary>
    public static string ArtDerEinheitCode(Grundstuecksart art) => art switch
    {
        Grundstuecksart.LandForstwirtschaft => "3",
        Grundstuecksart.Unbebaut => "1",
        _ => "2"
    };

    /// <summary>
    /// Eigentumsverhältnisse (E7401340). Das Schema kennt neun Fälle; das Portal kennt die
    /// Eigentümerliste und ihre Rechtsform, aber nicht, ob zwei natürliche Personen Ehegatten,
    /// Erben oder schlicht Miteigentümer sind. Deshalb: so genau wie möglich, sonst die
    /// allgemeine Grundstücksgemeinschaft (7 bzw. 9) - und ein Hinweis in der Ergebnismenge.
    /// </summary>
    public static string EigentumsverhaeltnisseCode(IReadOnlyList<EigentuemerDto> eigentuemer, out bool eindeutig)
    {
        eindeutig = true;
        if (eigentuemer.Count == 0) { eindeutig = false; return "6"; }

        if (eigentuemer.Count == 1)
        {
            var art = eigentuemer[0].Art;
            return art switch
            {
                EigentuemerArt.NatuerlichePerson => "0",
                EigentuemerArt.Erbengemeinschaft => "5",
                EigentuemerArt.JuristischePerson => "2",
                _ => "6"
            };
        }

        // Mehrere Eigentümer: nur der Fall "alle natürliche Personen" ist aus den Daten ableitbar.
        if (eigentuemer.All(e => e.Art == EigentuemerArt.NatuerlichePerson)) return "7";
        if (eigentuemer.All(e => e.Art is EigentuemerArt.JuristischePerson or EigentuemerArt.Personengesellschaft)) return "8";
        if (eigentuemer.Any(e => e.Art == EigentuemerArt.Erbengemeinschaft)) return "5";

        eindeutig = false;
        return "9";
    }

    /// <summary>Prüft, ob eine IdNr wirklich vorliegt. Ein Platzhalter („…471") darf nie ins XML.</summary>
    public static bool IstEchteIdNr(string? idNr) =>
        !string.IsNullOrWhiteSpace(idNr)
        && !idNr.StartsWith('…')
        && ElsterFormate.PruefeIdNr(idNr).IstGueltig;

    /// <summary>Steuernummer nur übernehmen, wenn sie dem 13-stelligen ELSTER-Format entspricht.</summary>
    public static bool IstElsterSteuernummer(string? steuernummer, Bundesland land) =>
        !string.IsNullOrWhiteSpace(steuernummer)
        && ElsterFormate.PruefeSteuernummerElster(steuernummer, land).IstGueltig;

    /// <summary>Aktenzeichen im Einheitswertformat: 4 Ziffern, dann 0/4/5, dann 8 bis 14 Ziffern (13–19 Stellen).</summary>
    public static bool IstAktenzeichen(string? aktenzeichen) =>
        !string.IsNullOrWhiteSpace(aktenzeichen)
        && System.Text.RegularExpressions.Regex.IsMatch(ElsterFormate.NurZiffern(aktenzeichen), "^[0-9]{4}[045][0-9]{8,14}$");

    /// <summary>Kürzel des Bundeslandes, wie es GW3 und einzelne Länderfelder erwarten.</summary>
    public static string BundeslandKuerzel(Bundesland land) => land.KurzName();

    /// <summary>
    /// Wirtschafts-Identifikationsnummer (E7404595): 11 Zeichen, „DE" plus neun Ziffern.
    /// Anders als die IdNr wird sie nicht auf Ziffern reduziert - das Schema verlangt das
    /// vollständige Kennzeichen mit Länderpräfix.
    /// </summary>
    public static string? WirtschaftsIdNr(string? wert)
    {
        if (string.IsNullOrWhiteSpace(wert)) return null;
        var v = wert.Trim().Replace(" ", string.Empty).ToUpperInvariant();
        return v.Length == 11 && v.StartsWith("DE", StringComparison.Ordinal) && v[2..].All(char.IsDigit)
            ? v
            : null;
    }
}
