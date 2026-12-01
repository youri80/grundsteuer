namespace GrundsteuerPortal.Core.Api;

/// <summary>
/// Modellspezifische Zusatzangaben, die nicht zu den Kernfeldern der Meldung gehören:
/// Gebäudeangaben im Bundesmodell (Wohn- und Nichtwohngebäude) und der Entwicklungszustand
/// unbebauter Grundstücke. Sie liegen bewusst als zusammenhängendes Objekt vor - die Zahl
/// der Einzelfelder würde sonst dreißig Spalten in der Meldungstabelle erfordern.
/// </summary>
public sealed class ZusatzangabenDto
{
    // ---- Wohngebäude (Bundesmodell, Ang_Wohn) ---------------------------------------------
    /// <summary>E7403113 - das Gebäude war vor 1949 erstmalig bezugsfertig.</summary>
    public bool? Vor1949Bezugsfertig { get; set; }

    /// <summary>E7403115 - Jahr, in dem eine Kernsanierung abgeschlossen wurde.</summary>
    public int? KernsanierungJahr { get; set; }

    /// <summary>E7403116 - Jahr, bis zu dem eine Abbruchverpflichtung besteht.</summary>
    public int? AbbruchverpflichtungJahr { get; set; }

    /// <summary>E7403171 - Anzahl der Garagen-/Tiefgaragenstellplätze.</summary>
    public int? Garagenstellplaetze { get; set; }

    /// <summary>Wohnflächen nach Größenklassen (E7403131/32, E7403141/42, E7403151/52).</summary>
    public WohnflaechenDto Wohnflaechen { get; set; } = new();

    // ---- Nichtwohngebäude (Bundesmodell, AngabenNichtwohn) --------------------------------
    public bool IstNichtwohngebaeude { get; set; }

    /// <summary>E7403212 - Code aus <see cref="Gebaeudearten"/>.</summary>
    public string? Gebaeudeart { get; set; }

    /// <summary>E7403210 - (Lageplan-)Nummer.</summary>
    public string? LageplanNummer { get; set; }

    /// <summary>E7403220 - Baujahr des Nichtwohngebäudes.</summary>
    public int? BaujahrNichtwohn { get; set; }

    /// <summary>E7403221 - Kernsanierung abgeschlossen im Jahr.</summary>
    public int? KernsanierungNichtwohnJahr { get; set; }

    /// <summary>E7403222 - Abbruchverpflichtung im Jahr.</summary>
    public int? AbbruchNichtwohnJahr { get; set; }

    /// <summary>E7403230 - Bruttogrundfläche in m².</summary>
    public decimal? Bruttogrundflaeche { get; set; }

    /// <summary>E7403241 - davon für den Zivilschutz in m².</summary>
    public decimal? Zivilschutzflaeche { get; set; }

    // ---- Unbebaute Grundstücke -------------------------------------------------------------
    /// <summary>E7403051 - 1 Bauerwartungsland, 2 Rohbauland; leer = kein abweichender Zustand.</summary>
    public string? Entwicklungszustand { get; set; }

    /// <summary>E7401362 - Steuerbefreiung (Code aus <see cref="Befreiungen"/>), leer = keine.</summary>
    public string? BefreiungArt { get; set; }

    /// <summary>E7441201 - Vergünstigung (Code aus <see cref="Verguenstigungen"/>), leer = keine.</summary>
    public string? VerguenstigungArt { get; set; }

    // ---- Erbbaurecht -----------------------------------------------------------------------
    /// <summary>E7401323 - es wurde ein Erbbaurecht bestellt.</summary>
    public bool IstErbbaurecht { get; set; }

    /// <summary>E7401324 - Gebäude wurden auf fremdem Grund und Boden errichtet.</summary>
    public bool SindGebaeudeAufFremdemGrund { get; set; }

    public string? ErbbauVerpflichteterName { get; set; }
    public string? ErbbauVerpflichteterVorname { get; set; }
    public string? ErbbauVerpflichteterStrasse { get; set; }
    public string? ErbbauVerpflichteterHausnummer { get; set; }
    public string? ErbbauVerpflichteterPostleitzahl { get; set; }

    /// <summary>E7424302 - Postfach des Erbbauverpflichteten.</summary>
    public string? ErbbauPostfach { get; set; }

    /// <summary>Anschrift des Erbbauverpflichteten im Ausland (E7434401/E7434402).</summary>
    public bool ErbbauImAusland { get; set; }
    public string? ErbbauAuslandsPlz { get; set; }
    public string? ErbbauLand { get; set; }
    public string? ErbbauVerpflichteterOrt { get; set; }

    // ---- Gemeinschaft (Erbengemeinschaft / Bruchteilsgemeinschaft) -------------------------
    public bool IstGemeinschaft { get; set; }

    /// <summary>E7403301 - Anredeschlüssel der Gemeinschaft (01–07).</summary>
    public string? GemeinschaftAnrede { get; set; }
    public string? GemeinschaftName { get; set; }
    public string? GemeinschaftName2 { get; set; }
    public string? GemeinschaftStrasse { get; set; }
    public string? GemeinschaftHausnummer { get; set; }

    /// <summary>E7414526 - Hausnummerzusatz der Gemeinschaft.</summary>
    public string? GemeinschaftHausnummerZusatz { get; set; }
    public string? GemeinschaftPostleitzahl { get; set; }

    /// <summary>Anschrift der Gemeinschaft im Ausland (E7403901/E7413801).</summary>
    public bool GemeinschaftImAusland { get; set; }
    public string? GemeinschaftAuslandsPlz { get; set; }
    public string? GemeinschaftLand { get; set; }

    /// <summary>E7413702 - Postfach der Gemeinschaft.</summary>
    public string? GemeinschaftPostfach { get; set; }
    public string? GemeinschaftOrt { get; set; }

    // ---- Wohnungs-/Teileigentum ------------------------------------------------------------
    /// <summary>E7423601 - Antrag auf Neueintragung beim Grundbuchamt eingereicht am.</summary>
    public DateTime? AntragNeueintragungAm { get; set; }

    /// <summary>E7431362 - Befreiung der Anlage GW3 (Land-/Forstwirtschaft), Code aus <see cref="BefreiungenGw3"/>.</summary>
    public string? BefreiungArtGw3 { get; set; }

    // ---- Wohnraumförderung (BY, HH, NI) ----------------------------------------------------
    /// <summary>E7443501 - Ablaufdatum des zuerst auslaufenden Förderungszeitraums.</summary>
    public DateTime? FoerderungAblaufZuerst { get; set; }

    /// <summary>E7443601 - Ablaufdatum des zuletzt auslaufenden Förderungszeitraums.</summary>
    public DateTime? FoerderungAblaufZuletzt { get; set; }

    /// <summary>E7443701 - Art des Grundstücks bei Zurechnung zu einer Wohnungsbaugesellschaft (1–4).</summary>
    public string? WohnbaugesellschaftArt { get; set; }

    // ---- Herrichtung / Zivilschutz (BY, HH, NI) ---------------------------------------------
    /// <summary>E7441701 - voraussichtliche Verwendung für steuerbefreite Zwecke in Prozent (1–100).</summary>
    public int? HerrichtungProzent { get; set; }

    /// <summary>E7441801 - Steuerbefreiung bei Herrichtung (Code 1–15, wird zweistellig übermittelt).</summary>
    public string? HerrichtungBefreiung { get; set; }

    /// <summary>E7422371 - Gebäudeflächen in m², die dem Zivilschutz dienen.</summary>
    public decimal? ZivilschutzflaecheLand { get; set; }

    // ---- Gesetzlicher Vertreter ------------------------------------------------------------
    public string? VertreterVorname { get; set; }
    public string? VertreterTitel { get; set; }
    public string? VertreterTelefon { get; set; }
    public string? VertreterName { get; set; }
    public string? VertreterStrasse { get; set; }
    public string? VertreterHausnummer { get; set; }
    public string? VertreterPostleitzahl { get; set; }
    public string? VertreterOrt { get; set; }

    /// <summary>Anschrift des Vertreters liegt im Ausland (E7415701/E7415702 statt E7415601).</summary>
    public bool VertreterImAusland { get; set; }

    /// <summary>E7415701 - Land bei Auslandsanschrift (Code aus <see cref="Laender"/>).</summary>
    public string? VertreterLand { get; set; }

    /// <summary>E7415702 - Postleitzahl bei Auslandsanschrift.</summary>
    public string? VertreterAuslandsPlz { get; set; }

    /// <summary>E7415602 - Postfach des Vertreters.</summary>
    public string? VertreterPostfach { get; set; }

    /// <summary>E7401190 - Grundstück/Betrieb erstreckt sich über mehrere hebeberechtigte Gemeinden.</summary>
    public bool BetriebInMehrerenGemeinden { get; set; }

    /// <summary>E7441101 - Nutzungsart der Befreiung, soweit sie sich nicht abgrenzen lässt.</summary>
    public string? BefreiungNichtAbgrenzbarArt { get; set; }

    // ---- Anlage GW4 (Baden-Württemberg) -----------------------------------------------------
    /// <summary>E7401362 - Nummer der Nutzungsart bei Befreiung (GW4).</summary>
    public string? Gw4BefreiungArt { get; set; }

    /// <summary>E7440401 - Nummer der Vergünstigung bei Wohnraumförderung (GW4).</summary>
    public string? Gw4VerguenstigungArt { get; set; }

    /// <summary>E7421365 - Baudenkmal im Sinne des Denkmalschutzgesetzes (GW4).</summary>
    public bool Gw4Baudenkmal { get; set; }

    /// <summary>Abgrenzbare Befreiungsflächen (GW4: Befreiung/Abgrenzbar/Grundbesitz/Einz).</summary>
    public List<BefreiungsflaecheDto> Befreiungsflaechen { get; set; } = new();

    /// <summary>E7440301 - Nutzungsart der Befreiung, soweit nicht abgrenzbar (GW4).</summary>
    public string? Gw4BefreiungNichtAbgrenzbarArt { get; set; }

    /// <summary>Vergünstigungen je Teilfläche (GW4: Verguenstigung/Teil).</summary>
    public List<VerguenstigungTeilDto> Gw4VerguenstigungTeile { get; set; } = new();

    /// <summary>Abgrenzbare steuerbefreite Flächen in BY/HH/NI (Ang_Wohn/Abgrenzbar).</summary>
    public List<AbgrenzbarDto> WohnAbgrenzbar { get; set; } = new();

    /// <summary>Weitere Nutzflächen-Aufteilung (E7421505–08).</summary>
    public decimal? NutzflaecheBefreitFlaeche { get; set; }
    public string? NutzflaecheBefreiungArt { get; set; }
    public decimal? NutzflaecheVerguenstigtFlaeche { get; set; }
    public string? NutzflaecheVerguenstigungArt { get; set; }

    /// <summary>Befreiung/Vergünstigung je Wohnflächenklasse (E7421001 ff., Bundesmodell).</summary>
    public List<KlassenAngabeDto> KlassenAngaben { get; set; } = new();

    /// <summary>E7486500 - Grund für ergänzende Angaben (Bundesmodell, BY, NI: 1–4).</summary>
    public string? ErgAngabenGrund { get; set; }

    /// <summary>E7411707 (BW/HH) bzw. E7413001 (HE) - abweichende Angaben liegen vor.</summary>
    public bool ErgAngabenAbweichend { get; set; }

    /// <summary>E7411702 - Freitext der ergänzenden Angaben (max. 999 Zeichen).</summary>
    public string? ErgAngabenText { get; set; }

    /// <summary>
    /// Nichtwohngebäude des Bundesmodells - je Gebäude ein eigener <c>AngabenNichtwohn</c>-Block
    /// (E7403210–3241, maxOccurs 99999).
    /// </summary>
    public List<NichtwohngebaeudeDto> Nichtwohngebaeude { get; set; } = new();
}

/// <summary>Ein Nichtwohngebäude mit Gebäudeart, Baujahr und Flächen (Anlage GW2).</summary>
public sealed class NichtwohngebaeudeDto
{
    /// <summary>E7403210 - (Lageplan-)Nummer.</summary>
    public string? LageplanNummer { get; set; }

    /// <summary>E7403212 - Gebäudeart (Code aus <see cref="Gebaeudearten"/>).</summary>
    public string? Gebaeudeart { get; set; }

    /// <summary>E7403220 - Baujahr.</summary>
    public int? Baujahr { get; set; }

    /// <summary>E7403221 - Jahr der abgeschlossenen Kernsanierung.</summary>
    public int? KernsanierungJahr { get; set; }

    /// <summary>E7403222 - Jahr der Abbruchverpflichtung.</summary>
    public int? AbbruchJahr { get; set; }

    /// <summary>E7403230 - Bruttogrundfläche in m².</summary>
    public decimal? Bruttogrundflaeche { get; set; }

    /// <summary>E7403241 - davon für den Zivilschutz in m².</summary>
    public decimal? Zivilschutzflaeche { get; set; }
}

/// <summary>Befreiung oder Vergünstigung für eine Wohnflächenklasse (Ang_Durchschn).</summary>
public sealed class KlassenAngabeDto
{
    /// <summary>1 = Garagen, 2 = unter 60 m², 3 = 60–100 m², 4 = ab 100 m², 5 = weitere Wohnräume.</summary>
    public string Klasse { get; set; } = "2";

    public string? BefreiungBezeichnung { get; set; }
    public decimal? BefreiungFlaeche { get; set; }

    /// <summary>Nutzungsart (Code aus <see cref="Befreiungen"/>, wird zweistellig übermittelt).</summary>
    public string? BefreiungArt { get; set; }

    public string? VerguenstigungBezeichnung { get; set; }
    public decimal? VerguenstigungFlaeche { get; set; }

    /// <summary>Art der Vergünstigung (Code 1–5).</summary>
    public string? VerguenstigungArt { get; set; }
}

/// <summary>Abgrenzbare steuerbefreite Wohn-/Nutzfläche (BY, HH, NI).</summary>
public sealed class AbgrenzbarDto
{
    /// <summary>E7440801 - Bezeichnung / Verwendungsweise.</summary>
    public string? Bezeichnung { get; set; }

    /// <summary>E7440802 - steuerbefreite Wohnfläche in m².</summary>
    public decimal? Wohnflaeche { get; set; }

    /// <summary>E7440803 - steuerbefreite Nutzfläche in m².</summary>
    public decimal? Nutzflaeche { get; set; }

    /// <summary>E7440404 - Steuerbefreiung (Code aus <see cref="Befreiungen"/>).</summary>
    public string? Befreiung { get; set; }
}

/// <summary>Eine Vergünstigung für einen Teil des Grundstücks (GW4).</summary>
public sealed class VerguenstigungTeilDto
{
    /// <summary>E7440502 - Bezeichnung / Lage der Räume.</summary>
    public string? Bezeichnung { get; set; }

    /// <summary>E7403165 - Nummer der Vergünstigung (1–5).</summary>
    public string? Art { get; set; }

    /// <summary>E7403166 - Flächenanteil in m².</summary>
    public decimal? Flaeche { get; set; }
}

/// <summary>Eine abgrenzbare Befreiungsfläche: Bezeichnung/Lage, Fläche und Nutzungsart.</summary>
public sealed class BefreiungsflaecheDto
{
    /// <summary>E7440202 - Bezeichnung / Lage der Räume.</summary>
    public string? Bezeichnung { get; set; }

    /// <summary>E7403164 - Flächenanteil in m².</summary>
    public decimal? Flaeche { get; set; }

    /// <summary>E7403163 - Nummer der Nutzungsart (Katalog <see cref="Befreiungen"/>).</summary>
    public string? Nutzungsart { get; set; }
}

/// <summary>Wohnflächen nach den drei Größenklassen des Vordrucks plus weitere Wohnräume.</summary>
public sealed class WohnflaechenDto
{
    public int? AnzahlUnter60 { get; set; }
    public decimal? FlaecheUnter60 { get; set; }

    public int? Anzahl60Bis100 { get; set; }
    public decimal? Flaeche60Bis100 { get; set; }

    public int? AnzahlAb100 { get; set; }
    public decimal? FlaecheAb100 { get; set; }

    /// <summary>E7403121/22 - weitere Wohnräume, die keiner Klasse zugeordnet werden.</summary>
    public int? AnzahlWeitere { get; set; }
    public decimal? FlaecheWeitere { get; set; }

    public bool HatKlassen =>
        AnzahlUnter60 is not null || FlaecheUnter60 is not null
        || Anzahl60Bis100 is not null || Flaeche60Bis100 is not null
        || AnzahlAb100 is not null || FlaecheAb100 is not null;

    public bool HatWeitere => AnzahlWeitere is not null || FlaecheWeitere is not null;
}
