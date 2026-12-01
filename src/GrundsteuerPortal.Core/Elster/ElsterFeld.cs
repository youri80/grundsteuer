namespace GrundsteuerPortal.Core.Elster;

/// <summary>
/// Die Feldkennungen („E-Nummern") der ELSTER-Fachdaten. In den XML-Schemata heißen Felder nicht,
/// sie heißen E7401311 und so weiter - deshalb steht hier je Konstante der amtliche Feldname als
/// Kommentar. Quelle: ELSTER-Schemadokumentationspaket, Datenarten Grundsteuerwert/GrundsteuerBW/
/// GrundsteuerBY/GrundsteuerHE/GrundsteuerHH/GrundsteuerNI, Version 2 (ElsterRules 55.0.0).
///
/// Nur die Felder, die dieses Portal tatsächlich befüllt oder prüft. Wer ein Feld ergänzt, trägt es
/// hier ein - nirgends sonst stehen E-Nummern als Zeichenkette im Code.
/// </summary>
public static class ElsterFeld
{
    // ---- Hauptvordruck GW1: Angaben zur Feststellung ------------------------------------------
    public const string GrundDerFeststellung = "E7401311";      // 1 Haupt-, 2 Nachfeststellung, 3 Art-, 4 Wert-, 5 Art- u. Wertfortschreibung
    public const string ArtDerEinheit = "E7401310";             // 1 unbebaut, 2 bebaut, 3 Betrieb der Land- und Forstwirtschaft

    // ---- GW1: Lage des Grundstücks -----------------------------------------------------------
    public const string LageStrasse = "E7401124";
    public const string LageHausnummer = "E7401125";
    public const string LageHausnummerZusatz = "E7401126";
    public const string LageZusatzangaben = "E7401131";         // z. B. Wohnungs-/Teileigentumsnummer
    public const string LagePostleitzahl = "E7401121";
    public const string LageOrt = "E7401122";

    // ---- GW1: Gemarkung/Flurstück (Bundesmodell, BW, BY, HH, NI) ------------------------------
    public const string Gemarkung = "E7401141";
    public const string Grundbuchblatt = "E7401142";
    public const string Flur = "E7401143";
    public const string FlurstueckZaehler = "E7401144";
    public const string FlurstueckNenner = "E7401145";
    public const string FlurstueckFlaeche = "E7411001";         // Fläche in m²
    public const string AnteilZaehler = "E7410702";
    public const string AnteilNenner = "E7410703";
    public const string AnteilFlaecheZuordnung = "E7410704";    // 1 erste, 2 zweite, 3 beide in GW2 erklärte Flächen

    // ---- GW1: Eigentumsverhältnisse und Eigentümer -------------------------------------------
    public const string Eigentumsverhaeltnisse = "E7401340";    // 0 Alleineigentum nat. Person … 9 andere Grundstücksgemeinschaft
    public const string Beteiligter = "Beteiligter";            // laufende Nummer des Eigentümers
    public const string EigentuemerAnrede = "E7404510";
    public const string EigentuemerTitel = "E7404514";
    public const string EigentuemerGeburtsdatum = "E7404518";
    public const string EigentuemerVorname = "E7404513";        // Vorname/Firma Zeile 1
    public const string EigentuemerName = "E7404511";           // Name/Firma Zeile 2
    public const string EigentuemerStrasse = "E7404524";
    public const string EigentuemerHausnummer = "E7404525";
    public const string EigentuemerHausnummerZusatz = "E7404526";
    public const string EigentuemerPostleitzahl = "E7404540";
    public const string EigentuemerAuslandsPostleitzahl = "E7404520";
    public const string EigentuemerPostfach = "E7404527";
    public const string EigentuemerOrt = "E7404522";
    public const string EigentuemerLand = "E7404530";
    public const string EigentuemerFinanzamt = "E7404574";      // Wohnsitz-/Betriebsstätten-Finanzamt
    public const string EigentuemerSteuernummer = "E7404573";   // 13-stelliges ELSTER-Format
    public const string EigentuemerIdNr = "E7404519";
    public const string EigentuemerWirtschaftsIdNr = "E7404595";
    public const string EigentuemerAnteilZaehler = "E7404570";
    public const string EigentuemerAnteilNenner = "E7404571";

    // ---- GW1: Empfangsbevollmächtigter --------------------------------------------------------
    public const string EmpfangsAnrede = "E7404610";
    public const string EmpfangsVorname = "E7404613";
    public const string EmpfangsName = "E7404611";
    public const string EmpfangsStrasse = "E7404624";
    public const string EmpfangsHausnummer = "E7404625";
    public const string EmpfangsPostleitzahl = "E7404640";
    public const string EmpfangsOrt = "E7404622";

    // ---- GW2 Bundesmodell ---------------------------------------------------------------------
    public const string Grundstuecksart = "E7401322";           // 1 unbebaut … 9 sonstiges bebautes Grundstück
    public const string GrundFlaeche = "E7403010";
    public const string GrundBodenrichtwert = "E7403011";       // Geldbetrag, 2 Nachkommastellen
    public const string Entwicklungszustand = "E7403051";
    public const string Vor1949 = "E7403113";
    public const string Baujahr = "E7403114";
    public const string Kernsanierung = "E7403115";
    public const string Abbruchverpflichtung = "E7403116";
    public const string Garagenstellplaetze = "E7403171";
    public const string WohnungUnter60Anzahl = "E7403131";
    public const string WohnungUnter60Flaeche = "E7403132";
    public const string Wohnung60bis100Anzahl = "E7403141";
    public const string Wohnung60bis100Flaeche = "E7403142";
    public const string WohnungAb100Anzahl = "E7403151";
    public const string WohnungAb100Flaeche = "E7403152";
    public const string WeitereWohnraeumeAnzahl = "E7403121";
    public const string WeitereWohnraeumeFlaeche = "E7403122";
    public const string NutzflaecheLage = "E7421502";
    public const string NutzflaecheNutzung = "E7421503";
    public const string NutzflaecheWert = "E7421504";
    public const string NutzflaechenSumme = "E7423162";
    public const string Baudenkmal = "E7421365";

    /// <summary>Art der Vergünstigung im Bundesmodell (1/2 = Wohnraumförderung).</summary>
    public const string VerguenstigungWohnraumfoerderung = "E7441201";

    // ---- GW2 Bundesmodell: Wohngebäude ---------------------------------------------------------
    public const string Vor1949Bezugsfertig = "E7403113";
    public const string KernsanierungJahr = "E7403115";
    public const string AbbruchverpflichtungJahr = "E7403116";
    public const string WohnUnter60Anzahl = "E7403131";
    public const string WohnUnter60Flaeche = "E7403132";
    public const string Wohn60Bis100Anzahl = "E7403141";
    public const string Wohn60Bis100Flaeche = "E7403142";
    public const string WohnAb100Anzahl = "E7403151";
    public const string WohnAb100Flaeche = "E7403152";

    // ---- GW2 Bundesmodell: Nichtwohngebäude ----------------------------------------------------
    public const string NichtwohnLageplanNummer = "E7403210";
    public const string NichtwohnGebaeudeart = "E7403212";
    public const string NichtwohnBaujahr = "E7403220";
    public const string NichtwohnKernsanierung = "E7403221";
    public const string NichtwohnAbbruch = "E7403222";
    public const string NichtwohnBruttogrundflaeche = "E7403230";
    public const string NichtwohnZivilschutz = "E7403241";

    // ---- GW2 Baden-Württemberg ----------------------------------------------------------------
    public const string BwBebautUndWohnzwecke = "E7421322";     // Ja/Nein: bebaut und überwiegend zu Wohnzwecken genutzt

    // ---- GW2 Bayern, Hamburg, Niedersachsen (Aufstellung je Gemarkung/Flurstück) --------------
    public const string AufstellungGemeinde = "E7423510";
    public const string AufstellungGemarkung = "E7423511";
    public const string AufstellungFlur = "E7423513";
    public const string AufstellungZaehler = "E7423514";
    public const string AufstellungNenner = "E7423515";
    public const string AufstellungFlaeche = "E7423516";
    public const string AufstellungGrundbuchblatt = "E7423512";
    public const string AufstellungMiteigentumsanteilZaehler = "E7423517";
    public const string AufstellungMiteigentumsanteilNenner = "E7423518";
    public const string AufstellungSumme = "E7423562";
    public const string AufstellungGesamtsumme = "E7421801";
    public const string WohnEinheitBezeichnung = "E7423611";
    public const string WohnEinheitWohnflaeche = "E7423615";
    public const string WohnEinheitNutzflaeche = "E7423616";
    public const string WohnSumme = "E7423501";

    // ---- GW2 Hessen (eigene Feldkennungen für dieselben Sachverhalte) ------------------------
    public const string HeGemarkung = "E7423511";               // gleiche Kennung, eigene Struktur unter Ang_Grund/Gemarkungen
    public const string HeWohnflaeche = "E7403615";
    public const string HeNutzflaeche = "E7403616";

    // ---- GW3: Land- und Forstwirtschaft --------------------------------------------------------
    public const string LufBundesland = "Bundesland_GW3";
    public const string LufGemeinde = "E7402118";
    public const string LufFlurstueckNr = "FlurstueckNr";       // laufende Nummer
    public const string LufGemarkung = "E7402119";
    public const string LufGemarkungsnummer = "E7402111";
    public const string LufFlur = "E7402112";
    public const string LufZaehler = "E7402113";
    public const string LufNenner = "E7402114";
    public const string LufAmtlicheFlaeche = "E7402115";         // in ha/a/m²
    public const string LufNutzungArt = "E7402121";              // 1–34
    public const string LufNutzungFlaeche = "E7402122";          // in ha/a/m²
    public const string LufErtragsmesszahl = "E7402123";         // nur landwirtschaftliche Nutzung
    public const string LufBruttogrundflaeche = "E7402124";      // Wirtschaftsgebäude, ha/a/m²
    public const string LufDurchflussmenge = "E7402125";         // nur fließende Gewässer, l/s

    // ---- GW3A: Flächen und Tierbestand ---------------------------------------------------------
    public const string LufEigentumsflaeche = "E7402211";
    public const string LufVerpachtet = "E7402212";
    public const string LufZugepachtet = "E7402213";
    public const string LufSelbstbewirtschaftet = "E7450401";

    // ---- Vorsatz (Steuerkopf des Nutzdatenblocks) ---------------------------------------------
    public const string Unterfallart = "Unterfallart";
    public const string Vorgang = "Vorgang";
    public const string Steuernummer = "StNr";
    public const string Aktenzeichen = "Aktenzeichen";
    public const string Zeitraum = "Zeitraum";
    public const string AbsenderName = "AbsName";
    public const string AbsenderStrasse = "AbsStr";
    public const string AbsenderPostleitzahl = "AbsPlz";
    public const string AbsenderOrt = "AbsOrt";
    public const string Copyright = "Copyright";
    public const string OrdnungsnummerArt = "OrdNrArt";          // S = Steuernummer, A = Aktenzeichen

    /// <summary>Unterfallart der Erklärung zur Feststellung des Grundsteuerwerts.</summary>
    public const string UnterfallartFeststellung = "88";
}
