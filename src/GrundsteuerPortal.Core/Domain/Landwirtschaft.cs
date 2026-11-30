using System.ComponentModel.DataAnnotations;

namespace GrundsteuerPortal.Core.Domain;

/// <summary>
/// Nutzungsart eines Flurstücks im Betrieb der Land- und Forstwirtschaft (ELSTER E7402121, Werte 1–34).
/// Die Nummern sind die amtlichen Codes; die Reihenfolge hier entspricht genau dieser Nummerierung.
/// </summary>
public enum NutzungsartLuF
{
    [Display(Name = "Landwirtschaftliche Nutzung")] Landwirtschaft = 1,
    [Display(Name = "Forstwirtschaftliche Nutzung")] Forstwirtschaft = 2,
    [Display(Name = "Bewirtschaftungsbeschränkung Forstwirtschaft")] BewirtschaftungsbeschraenkungForst = 3,
    [Display(Name = "Weinbauliche Nutzung")] Weinbau = 4,
    [Display(Name = "Gemüsebau – Freiland")] GemuesebauFreiland = 5,
    [Display(Name = "Gemüsebau – unter Glas und Kunststoffen")] GemuesebauUnterGlas = 6,
    [Display(Name = "Blumen- und Zierpflanzenbau – Freiland")] ZierpflanzenbauFreiland = 7,
    [Display(Name = "Blumen- und Zierpflanzenbau – unter Glas und Kunststoffen")] ZierpflanzenbauUnterGlas = 8,
    [Display(Name = "Obstbau – Freiland")] ObstbauFreiland = 9,
    [Display(Name = "Obstbau – unter Glas und Kunststoffen")] ObstbauUnterGlas = 10,
    [Display(Name = "Baumschulen – Freiland")] BaumschulenFreiland = 11,
    [Display(Name = "Baumschulen – unter Glas und Kunststoffen")] BaumschulenUnterGlas = 12,
    [Display(Name = "Kleingarten- und Dauerkleingartenland")] Kleingartenland = 13,
    [Display(Name = "Gartenlaube größer 30 m²")] Gartenlaube = 14,
    [Display(Name = "Hopfen")] Hopfen = 15,
    [Display(Name = "Spargel")] Spargel = 16,
    [Display(Name = "Wasserflächen ohne oder mit geringer Nutzung")] WasserflaecheGering = 17,
    [Display(Name = "Wasserflächen, stehende Gewässer, Fischertrag 1–4 kg/Ar")] WasserflaecheStehendMittel = 18,
    [Display(Name = "Wasserflächen, stehende Gewässer, Fischertrag über 4 kg/Ar")] WasserflaecheStehendHoch = 19,
    [Display(Name = "Wasserflächen, fließende Gewässer")] WasserflaecheFliessend = 20,
    [Display(Name = "Saatzucht")] Saatzucht = 21,
    [Display(Name = "Weihnachtsbaumkulturen")] Weihnachtsbaumkulturen = 22,
    [Display(Name = "Kurzumtriebsplantagen")] Kurzumtriebsplantagen = 23,
    [Display(Name = "Abbauland")] Abbauland = 24,
    [Display(Name = "Geringstland")] Geringstland = 25,
    [Display(Name = "Unland")] Unland = 26,
    [Display(Name = "Windenergie")] Windenergie = 27,
    [Display(Name = "Hofstelle")] Hofstelle = 28,
    [Display(Name = "Wirtschaftsgebäude der Fass- und Flaschenweinerzeugung")] WirtschaftsgebaeudeWeinerzeugung = 29,
    [Display(Name = "Wirtschaftsgebäude der Imkerei")] WirtschaftsgebaeudeImkerei = 30,
    [Display(Name = "Wirtschaftsgebäude der Wanderschäferei")] WirtschaftsgebaeudeWanderschaferei = 31,
    [Display(Name = "Wirtschaftsgebäude des Pilzanbaus")] WirtschaftsgebaeudePilzanbau = 32,
    [Display(Name = "Wirtschaftsgebäude der Produktion von Nützlingen")] WirtschaftsgebaeudeNuetzlinge = 33,
    [Display(Name = "Wirtschaftsgebäude sonstiger Nebenbetriebe")] WirtschaftsgebaeudeNebenbetriebe = 34
}

/// <summary>
/// Tierart im Betrieb der Land- und Forstwirtschaft (Anlage GW3A). Getrennt nach den drei Blöcken
/// des Vordrucks: durchschnittlicher Bestand, Erzeugung (Veredlung) und Zukauf.
/// Die Zuordnung zur Feldkennung steht in <c>ElsterLandwirtschaft</c>.
/// </summary>
public enum TierartLuF
{
    // ---- Durchschnittlicher Tierbestand ----
    [Display(Name = "Alpakas")] Alpakas = 1,
    [Display(Name = "Damtiere unter 1 Jahr")] DamtiereUnter1Jahr = 2,
    [Display(Name = "Damtiere 1 Jahr und älter")] DamtiereAb1Jahr = 3,
    [Display(Name = "Legehennen (einschließlich normaler Aufzucht zur Ergänzung des Bestandes)")] Legehennen = 4,
    [Display(Name = "Legehennen aus zugekauften Junghennen")] LegehennenZugekauft = 5,
    [Display(Name = "Zuchtputen, -enten, -gänse")] ZuchtGefluegel = 6,
    [Display(Name = "Zucht- und Angorakaninchen")] Zuchtkaninchen = 7,
    [Display(Name = "Lamas")] Lamas = 8,
    [Display(Name = "Pferde unter 3 Jahren und Kleinpferde")] PferdeUnter3Jahren = 9,
    [Display(Name = "Pferde 3 Jahre und älter")] PferdeAb3Jahren = 10,
    [Display(Name = "Kälber und Jungvieh unter 1 Jahr")] KaelberJungvieh = 11,
    [Display(Name = "Jungvieh 1 bis 2 Jahre alt")] Jungvieh1bis2Jahre = 12,
    [Display(Name = "Färsen (älter als 2 Jahre)")] Faersen = 13,
    [Display(Name = "Rindvieh – Masttiere (Mastdauer weniger als 1 Jahr)")] RindviehMastKurz = 14,
    [Display(Name = "Kühe (einschließlich Mutter- und Ammenkühe)")] Kuehe = 15,
    [Display(Name = "Zuchtbullen, Zugochsen")] ZuchtbullenZugochsen = 16,
    [Display(Name = "Schafe unter 1 Jahr")] SchafeUnter1Jahr = 17,
    [Display(Name = "Schafe 1 Jahr und älter")] SchafeAb1Jahr = 18,
    [Display(Name = "Zuchtschweine (einschließlich Jungzuchtschweine)")] Zuchtschweine = 19,
    [Display(Name = "Strauße (Zuchttiere 14 Monate und älter)")] StrausseZuchttiere = 20,
    [Display(Name = "Strauße (Jung-/Masttiere unter 14 Monate)")] StrausseJungtiere = 21,
    [Display(Name = "Ziegen")] Ziegen = 22,

    // ---- Erzeugung (Veredlung) ----
    [Display(Name = "Jungmasthühner (bis zu 6 Durchgänge je Jahr, schwere Tiere)")] JungmasthuehnerBis6 = 30,
    [Display(Name = "Jungmasthühner (mehr als 6 Durchgänge je Jahr, leichte Tiere)")] JungmasthuehnerUeber6 = 31,
    [Display(Name = "Junghennen")] Junghennen = 32,
    [Display(Name = "Mastenten")] Mastenten = 33,
    [Display(Name = "Mastenten in der Aufzuchtphase")] MastentenAufzucht = 34,
    [Display(Name = "Mastenten in der Mastphase")] MastentenMast = 35,
    [Display(Name = "Mastputen aus selbst erzeugten Jungputen")] MastputenSelbsterzeugt = 36,
    [Display(Name = "Mastputen aus zugekauften Jungputen")] MastputenZugekauft = 37,
    [Display(Name = "Jungputen (bis etwa 8 Wochen)")] Jungputen = 38,
    [Display(Name = "Mastgänse")] Mastgaense = 39,
    [Display(Name = "Mastkaninchen")] Mastkaninchen = 40,
    [Display(Name = "Rindvieh – Masttiere (Mastdauer 1 Jahr und mehr)")] RindviehMastLang = 41,
    [Display(Name = "Leichte Ferkel (bis etwa 12 kg)")] LeichteFerkel = 42,
    [Display(Name = "Ferkel (über etwa 12 bis etwa 20 kg)")] Ferkel = 43,
    [Display(Name = "Schwere Ferkel und leichte Läufer (über etwa 20 bis etwa 30 kg)")] SchwereFerkelLeichteLaeufer = 44,
    [Display(Name = "Läufer (über etwa 30 bis etwa 45 kg)")] Laeufer = 45,
    [Display(Name = "Schwere Läufer (über etwa 45 bis etwa 60 kg)")] SchwereLaeufer = 46,
    [Display(Name = "Mastschweine")] Mastschweine = 47,
    [Display(Name = "Jungzuchtschweine bis etwa 90 kg")] Jungzuchtschweine = 48,

    // ---- Zukauf ----
    [Display(Name = "Zukauf: leichte Ferkel (bis etwa 12 kg)")] ZukaufLeichteFerkel = 60,
    [Display(Name = "Zukauf: Ferkel (über etwa 12 bis etwa 20 kg)")] ZukaufFerkel = 61,
    [Display(Name = "Zukauf: schwere Ferkel und leichte Läufer (über etwa 20 bis etwa 30 kg)")] ZukaufSchwereFerkel = 62,
    [Display(Name = "Zukauf: Läufer (über etwa 30 bis etwa 45 kg)")] ZukaufLaeufer = 63,
    [Display(Name = "Zukauf: schwere Läufer (über etwa 45 bis etwa 60 kg)")] ZukaufSchwereLaeufer = 64
}

/// <summary>Die drei Blöcke der Anlage GW3A, damit die Oberfläche sie gruppieren kann.</summary>
public enum Tierbestandsblock
{
    Durchschnitt = 0,
    Erzeugung = 1,
    Zukauf = 2
}

public static class TierartLuFErweiterung
{
    /// <summary>Zu welchem Block der Anlage GW3A eine Tierart gehört.</summary>
    public static Tierbestandsblock Block(this TierartLuF art) => art switch
    {
        TierartLuF.ZukaufLeichteFerkel or TierartLuF.ZukaufFerkel or TierartLuF.ZukaufSchwereFerkel
            or TierartLuF.ZukaufLaeufer or TierartLuF.ZukaufSchwereLaeufer => Tierbestandsblock.Zukauf,
        >= TierartLuF.JungmasthuehnerBis6 and <= TierartLuF.Jungzuchtschweine => Tierbestandsblock.Erzeugung,
        _ => Tierbestandsblock.Durchschnitt
    };
}
