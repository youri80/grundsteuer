using System.Globalization;
using System.Xml.Linq;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Validation;

namespace GrundsteuerPortal.Core.Elster;

/// <summary>
/// Anlage Grundstück (GW2) je Datenart. Die sechs Datenarten führen dieselben Sachverhalte unter
/// unterschiedlichen Feldkennungen und in unterschiedlicher Tiefe: das Bundesmodell je Wohnungs-
/// größengruppe, Bayern/Hamburg/Niedersachsen als Flurstücksaufstellung mit Wohn-/Nutzfläche je
/// Einheit, Hessen unter eigenen Kennungen, Baden-Württemberg nur mit Fläche und Bodenrichtwert.
/// </summary>
public static partial class GrundsteuerXmlBuilder
{
    private static XElement BaueGw2(GrundsteuerMeldungDto m, BundeslandInfo info, XNamespace fach,
        List<string> hinweise)
    {
        var gw2 = new XElement(fach + "GW2");
        var flurstuecke = FlurstueckeAusMeldung(m);

        switch (FamilieFuer(info.Datenart))
        {
            case Familie.BadenWuerttemberg:
                Gw2BadenWuerttemberg(gw2, m, fach, hinweise);
                break;
            case Familie.Hessen:
                Gw2Hessen(gw2, m, flurstuecke, fach, hinweise);
                break;
            case Familie.Aufstellung:
                Gw2Aufstellung(gw2, m, flurstuecke, info.Datenart != "GrundsteuerHH", fach, hinweise);
                break;
            default:
                Gw2Bundesmodell(gw2, m, flurstuecke, fach, hinweise);
                break;
        }

        return gw2;
    }

    // =============================================================================================
    //  Bundesmodell (Grundsteuerwert)
    // =============================================================================================

    private static void Gw2Bundesmodell(XElement gw2, GrundsteuerMeldungDto m,
        IReadOnlyList<FlurstueckDto> flurstuecke, XNamespace fach, List<string> hinweise)
    {
        var art = ElsterWerte.GrundstuecksartCode(m.Grundstuecksart);
        if (art is null)
        {
            hinweise.Add("Land- und forstwirtschaftliches Vermögen wird über die Anlagen GW3/GW3A erklärt; " +
                         "diese Erklärung deckt nur das Grundvermögen ab.");
            return;
        }

        var grundstuecksart = new XElement(fach + "Ang_Grundstuecksart");
        Feld(grundstuecksart, fach, ElsterFeld.Grundstuecksart, art, hinweise);
        gw2.Add(grundstuecksart);

        var z = m.Zusatzangaben;

        // Steuerbefreiung (E7401362) steht vor der Vergünstigung in der Schema-Reihenfolge.
        // Befreiung: Gesamt (abgrenzbar nach Nutzungsart) und Nicht_abgrenzbar (E7441101).
        if (Befreiungen.IstGueltig(z.BefreiungArt) || Befreiungen.IstGueltig(z.BefreiungNichtAbgrenzbarArt))
        {
            var befreiuung = new XElement(fach + "Ang_Befreiung");
            if (Befreiungen.IstGueltig(z.BefreiungNichtAbgrenzbarArt))
            {
                befreiuung.Add(new XElement(fach + "Nicht_abgrenzbar",
                    new XElement(fach + "E7441101", z.BefreiungNichtAbgrenzbarArt)));
            }
            if (Befreiungen.IstGueltig(z.BefreiungArt))
            {
                befreiuung.Add(new XElement(fach + "Gesamt",
                    new XElement(fach + "E7401362", z.BefreiungArt)));
            }
            gw2.Add(befreiuung);
        }

        var verguenstigungArt = z.VerguenstigungArt
            ?? (m.IstSozialerWohnungsbau ? "1" : null);

        if (m.IstDenkmalgeschuetzt || Verguenstigungen.IstGueltig(verguenstigungArt))
        {
            var gesamt = new XElement(fach + "Gesamt");
            if (m.IstDenkmalgeschuetzt)
                gesamt.Add(new XElement(fach + ElsterFeld.Baudenkmal, "1"));
            if (Verguenstigungen.IstGueltig(verguenstigungArt))
                gesamt.Add(new XElement(fach + ElsterFeld.VerguenstigungWohnraumfoerderung, verguenstigungArt));
            gw2.Add(new XElement(fach + "Ang_Verguenstigung", gesamt));
        }

        var grund = new XElement(fach + "Ang_Grund");
        var flaeche = new XElement(fach + "Ang_Flaeche");
        var grundstuecksflaeche = m.Grundstuecksflaeche ?? Flurstueckssumme(flurstuecke);
        Feld(flaeche, fach, ElsterFeld.GrundFlaeche,
            grundstuecksflaeche is null ? null : ElsterWerte.Ganzzahl(grundstuecksflaeche.Value), hinweise);
        Feld(flaeche, fach, ElsterFeld.GrundBodenrichtwert,
            m.Bodenrichtwert is null ? null : ElsterWerte.Betrag(m.Bodenrichtwert.Value), hinweise);

        if (m.Bodenrichtwert is null)
            hinweise.Add("Bodenrichtwert fehlt - im Bundesmodell ist er Pflichtangabe (E7403011).");

        grund.Add(flaeche);

        // Unbebaute Grundstücke: abweichender Entwicklungszustand (E7403051).
        if (m.Grundstuecksart == Grundstuecksart.Unbebaut
            && !string.IsNullOrWhiteSpace(m.Zusatzangaben.Entwicklungszustand))
        {
            grund.Add(new XElement(fach + "Entw_Zust",
                new XElement(fach + ElsterFeld.Entwicklungszustand,
                    m.Zusatzangaben.Entwicklungszustand)));
        }

        gw2.Add(grund);

        // Gebäudeflächen: das Bundesmodell fragt Wohnflächen je Größenklasse und Nutzflächen je Raum.
        var wohn = new XElement(fach + "Ang_Wohn");

        if (z.Vor1949Bezugsfertig == true)
            Feld(wohn, fach, ElsterFeld.Vor1949Bezugsfertig, "1", hinweise);

        if (m.Baujahr is not null)
            Feld(wohn, fach, ElsterFeld.Baujahr, ElsterWerte.Jahr(m.Baujahr.Value), hinweise);

        if (z.KernsanierungJahr is not null)
            Feld(wohn, fach, ElsterFeld.KernsanierungJahr,
                ElsterWerte.Jahr(z.KernsanierungJahr.Value), hinweise);

        if (z.AbbruchverpflichtungJahr is not null)
            Feld(wohn, fach, ElsterFeld.AbbruchverpflichtungJahr,
                ElsterWerte.Jahr(z.AbbruchverpflichtungJahr.Value), hinweise);

        if (z.Garagenstellplaetze is not null)
        {
            wohn.Add(new XElement(fach + "Garagen",
                new XElement(fach + ElsterFeld.Garagenstellplaetze,
                    z.Garagenstellplaetze.Value.ToString(CultureInfo.InvariantCulture))));
        }

        var wf = z.Wohnflaechen;
        if (wf.HatKlassen || wf.HatWeitere || z.KlassenAngaben.Count > 0)
        {
            var durchschnitt = new XElement(fach + "Ang_Durchschn");
            Wohnklasse(durchschnitt, fach, "Wohn_unter60", ElsterFeld.WohnUnter60Anzahl,
                ElsterFeld.WohnUnter60Flaeche, wf.AnzahlUnter60, wf.FlaecheUnter60, hinweise);
            Wohnklasse(durchschnitt, fach, "Wohn_60bis100", ElsterFeld.Wohn60Bis100Anzahl,
                ElsterFeld.Wohn60Bis100Flaeche, wf.Anzahl60Bis100, wf.Flaeche60Bis100, hinweise);
            Wohnklasse(durchschnitt, fach, "Wohn_ab100", ElsterFeld.WohnAb100Anzahl,
                ElsterFeld.WohnAb100Flaeche, wf.AnzahlAb100, wf.FlaecheAb100, hinweise);

            if (wf.HatWeitere)
            {
                var weitere = new XElement(fach + "Weitere_Wohn");
                if (wf.AnzahlWeitere is not null)
                    Feld(weitere, fach, ElsterFeld.WeitereWohnraeumeAnzahl,
                        wf.AnzahlWeitere.Value.ToString(CultureInfo.InvariantCulture), hinweise);
                if (wf.FlaecheWeitere is not null)
                    Feld(weitere, fach, ElsterFeld.WeitereWohnraeumeFlaeche,
                        ElsterWerte.Ganzzahl(wf.FlaecheWeitere.Value), hinweise);
                durchschnitt.Add(weitere);
            }

            // Befreiung/Verguenstigung je Flaechenklasse (E7421001, E7421101, E7421201, E7421301, E7421401).
            foreach (var angabe in z.KlassenAngaben)
            {
                var (elementName, basis) = angabe.Klasse switch
                {
                    "1" => ("Garagen", 7421001),
                    "2" => ("Wohn_unter60", 7421101),
                    "3" => ("Wohn_60bis100", 7421201),
                    "4" => ("Wohn_ab100", 7421301),
                    "5" => ("Weitere_Wohn", 7421401),
                    _ => ((string?)null, 0)
                };
                if (elementName is null) continue;

                var eltern = durchschnitt.Element(fach + elementName);
                if (eltern is null)
                {
                    eltern = new XElement(fach + elementName);
                    if (angabe.Klasse == "1") durchschnitt.AddFirst(eltern);
                    else durchschnitt.Add(eltern);
                }

                if (!string.IsNullOrWhiteSpace(angabe.BefreiungBezeichnung) || angabe.BefreiungFlaeche is not null
                    || Befreiungen.IstGueltig(angabe.BefreiungArt))
                {
                    var b = new XElement(fach + "Befreiung");
                    Feld(b, fach, "E" + basis, angabe.BefreiungBezeichnung, hinweise, 25);
                    if (angabe.BefreiungFlaeche is not null)
                        Feld(b, fach, "E" + (basis + 1), ElsterWerte.Ganzzahl(angabe.BefreiungFlaeche.Value), hinweise);
                    if (Befreiungen.IstGueltig(angabe.BefreiungArt))
                        Feld(b, fach, "E" + (basis + 2), angabe.BefreiungArt, hinweise);
                    if (b.HasElements) eltern.Add(b);
                }

                if (!string.IsNullOrWhiteSpace(angabe.VerguenstigungBezeichnung) || angabe.VerguenstigungFlaeche is not null
                    || !string.IsNullOrWhiteSpace(angabe.VerguenstigungArt))
                {
                    var v = new XElement(fach + "Verguenstigung");
                    Feld(v, fach, "E" + (basis + 3), angabe.VerguenstigungBezeichnung, hinweise, 25);
                    if (angabe.VerguenstigungFlaeche is not null)
                        Feld(v, fach, "E" + (basis + 4), ElsterWerte.Ganzzahl(angabe.VerguenstigungFlaeche.Value), hinweise);
                    if (!string.IsNullOrWhiteSpace(angabe.VerguenstigungArt))
                        Feld(v, fach, "E" + (basis + 5), angabe.VerguenstigungArt, hinweise);
                    if (v.HasElements) eltern.Add(v);
                }
            }

            if (durchschnitt.HasElements) wohn.Add(durchschnitt);
        }
        else if (m.Wohnflaeche is > 0m && m.Wohnflaeche is not null)
        {
            // Fallback für Meldungen, die noch keine Größenklassen pflegen.
            wohn.Add(new XElement(fach + "Ang_Durchschn",
                new XElement(fach + "Weitere_Wohn",
                    new XElement(fach + ElsterFeld.WeitereWohnraeumeFlaeche,
                        ElsterWerte.Ganzzahl(m.Wohnflaeche.Value)))));
        }

        if (m.Nutzflaeche is > 0m && m.Nutzflaeche is not null)
        {
            // Weitere_Nutzfl enthält die Einzelpositionen; die Summe ist ein Geschwisterelement.
            var einz = new XElement(fach + "Einz",
                new XElement(fach + ElsterFeld.NutzflaecheNutzung, "Nutzfläche"),
                new XElement(fach + ElsterFeld.NutzflaecheWert,
                    ElsterWerte.Ganzzahl(m.Nutzflaeche.Value)));

            // Befreiung/Verguenstigung auf die Nutzflaeche (E7421505-08).
            if (z.NutzflaecheBefreitFlaeche is not null || Befreiungen.IstGueltig(z.NutzflaecheBefreiungArt))
            {
                var befreiuung = new XElement(fach + "Befreiung");
                if (z.NutzflaecheBefreitFlaeche is not null)
                    befreiuung.Add(new XElement(fach + "E7421505",
                        ElsterWerte.Ganzzahl(z.NutzflaecheBefreitFlaeche.Value)));
                if (Befreiungen.IstGueltig(z.NutzflaecheBefreiungArt))
                    befreiuung.Add(new XElement(fach + "E7421506", z.NutzflaecheBefreiungArt));
                if (befreiuung.HasElements) einz.Add(befreiuung);
            }

            if (z.NutzflaecheVerguenstigtFlaeche is not null || !string.IsNullOrWhiteSpace(z.NutzflaecheVerguenstigungArt))
            {
                var verguenstigung = new XElement(fach + "Verguenstigung");
                if (z.NutzflaecheVerguenstigtFlaeche is not null)
                    verguenstigung.Add(new XElement(fach + "E7421507",
                        ElsterWerte.Ganzzahl(z.NutzflaecheVerguenstigtFlaeche.Value)));
                if (!string.IsNullOrWhiteSpace(z.NutzflaecheVerguenstigungArt))
                    verguenstigung.Add(new XElement(fach + "E7421508", z.NutzflaecheVerguenstigungArt));
                if (verguenstigung.HasElements) einz.Add(verguenstigung);
            }

            var nutzflaechen = new XElement(fach + "Weitere_Nutzflaechen",
                new XElement(fach + "Weitere_Nutzfl", einz),
                new XElement(fach + "Sum",
                    new XElement(fach + ElsterFeld.NutzflaechenSumme,
                        ElsterWerte.Ganzzahl(m.Nutzflaeche.Value))));
            wohn.Add(nutzflaechen);
        }

        if (wohn.HasElements) gw2.Add(wohn);

        // Nichtwohngebäude: je Gebäude ein eigener Block (E7403210-3241). Das Schema erlaubt
        // bis zu 99999 Blöcke - ein Geschäftsgrundstück kann aus mehreren Gebäuden bestehen.
        // Altdaten ohne Liste werden über die Einzelfelder abgebildet.
        var nichtwohn = z.Nichtwohngebaeude.Count > 0
            ? z.Nichtwohngebaeude
            : z.IstNichtwohngebaeude
                ? new List<NichtwohngebaeudeDto>
                {
                    new()
                    {
                        LageplanNummer = z.LageplanNummer,
                        Gebaeudeart = z.Gebaeudeart,
                        Baujahr = z.BaujahrNichtwohn,
                        KernsanierungJahr = z.KernsanierungNichtwohnJahr,
                        AbbruchJahr = z.AbbruchNichtwohnJahr,
                        Bruttogrundflaeche = z.Bruttogrundflaeche,
                        Zivilschutzflaeche = z.Zivilschutzflaeche
                    }
                }
                : new List<NichtwohngebaeudeDto>();

        foreach (var gebaeude in nichtwohn)
        {
            var nw = new XElement(fach + "AngabenNichtwohn");
            if (!string.IsNullOrWhiteSpace(gebaeude.LageplanNummer))
                Feld(nw, fach, ElsterFeld.NichtwohnLageplanNummer, gebaeude.LageplanNummer.Trim(), hinweise, 8);
            if (Gebaeudearten.IstGueltig(gebaeude.Gebaeudeart))
                Feld(nw, fach, ElsterFeld.NichtwohnGebaeudeart, gebaeude.Gebaeudeart, hinweise);
            if (gebaeude.Baujahr is not null)
                Feld(nw, fach, ElsterFeld.NichtwohnBaujahr,
                    ElsterWerte.Jahr(gebaeude.Baujahr.Value), hinweise);
            if (gebaeude.KernsanierungJahr is not null)
                Feld(nw, fach, ElsterFeld.NichtwohnKernsanierung,
                    ElsterWerte.Jahr(gebaeude.KernsanierungJahr.Value), hinweise);
            if (gebaeude.AbbruchJahr is not null)
                Feld(nw, fach, ElsterFeld.NichtwohnAbbruch,
                    ElsterWerte.Jahr(gebaeude.AbbruchJahr.Value), hinweise);
            if (gebaeude.Bruttogrundflaeche is not null)
                Feld(nw, fach, ElsterFeld.NichtwohnBruttogrundflaeche,
                    ElsterWerte.Ganzzahl(gebaeude.Bruttogrundflaeche.Value), hinweise);
            if (gebaeude.Zivilschutzflaeche is not null)
                Feld(nw, fach, ElsterFeld.NichtwohnZivilschutz,
                    ElsterWerte.Ganzzahl(gebaeude.Zivilschutzflaeche.Value), hinweise);

            if (nw.HasElements) gw2.Add(nw);
            else hinweise.Add("Nichtwohngebäude ist markiert, aber ohne Gebäudeart und Fläche - "
                              + "der Block bleibt leer.");
        }

        // Zusatzangaben bei neu begründetem Wohnungs-/Teileigentum (E7423601).
        if (z.AntragNeueintragungAm is not null)
        {
            gw2.Add(new XElement(fach + "Zus_Angaben",
                new XElement(fach + "E7423601", ElsterWerte.Datum(z.AntragNeueintragungAm.Value))));
        }

        // Erbbaurecht (E7401323/1324) und der Erbbauverpflichtete.
        if (z.IstErbbaurecht || z.SindGebaeudeAufFremdemGrund)
        {
            var erb = new XElement(fach + "Erbbaurecht");
            if (z.IstErbbaurecht)
                erb.Add(new XElement(fach + "E7401323", "1"));
            if (z.SindGebaeudeAufFremdemGrund)
                erb.Add(new XElement(fach + "E7401324", "1"));

            if (!string.IsNullOrWhiteSpace(z.ErbbauVerpflichteterName)
                || !string.IsNullOrWhiteSpace(z.ErbbauVerpflichteterStrasse))
            {
                var anschrift = new XElement(fach + "Anschr_Erbauverpflicht");
                Feld(anschrift, fach, "E7423901", z.ErbbauVerpflichteterVorname, hinweise, 25);
                Feld(anschrift, fach, "E7424001", z.ErbbauVerpflichteterName, hinweise, 25);
                Feld(anschrift, fach, "E7424101", z.ErbbauVerpflichteterStrasse, hinweise, 25);
                Feld(anschrift, fach, "E7424201", z.ErbbauVerpflichteterHausnummer, hinweise, 4);
                if (!z.ErbbauImAusland)
                    Feld(anschrift, fach, "E7424301",
                        ElsterFormate.NurZiffern(z.ErbbauVerpflichteterPostleitzahl), hinweise, 5);
                Feld(anschrift, fach, "E7424302", z.ErbbauPostfach, hinweise, 6);
                Feld(anschrift, fach, "E7424303", z.ErbbauVerpflichteterOrt, hinweise, 25);
                if (z.ErbbauImAusland)
                {
                    Feld(anschrift, fach, "E7434401", z.ErbbauAuslandsPlz, hinweise, 12);
                    if (Laender.IstGueltig(z.ErbbauLand))
                        Feld(anschrift, fach, "E7434402", z.ErbbauLand, hinweise);
                }
                erb.Add(anschrift);
            }

            gw2.Add(erb);
        }

        if (m.Wohnlage is not null)
            hinweise.Add("Wohnlage hat in keiner Datenart ein ELSTER-Feld; die Wohnlage berücksichtigt " +
                         "das Finanzamt aus eigenen Daten.");

        if (m.DurchschnittlicherBodenrichtwert is not null)
            hinweise.Add("Durchschnittlicher Bodenrichtwert wird nicht erklärt - er stammt aus der " +
                         "Bodenrichtwertdatenbank der Finanzverwaltung.");
    }

    /// <summary>Eine Wohnflächen-Größenklasse: Anzahl und Gesamtfläche mit ihren Feldkennungen.</summary>
    private static void Wohnklasse(XElement eltern, XNamespace fach, string element,
        string anzahlFeld, string flaecheFeld, int? anzahl, decimal? flaeche, List<string> hinweise)
    {
        if (anzahl is null && flaeche is null) return;
        var e = new XElement(fach + element);
        if (anzahl is not null)
            Feld(e, fach, anzahlFeld, anzahl.Value.ToString(CultureInfo.InvariantCulture), hinweise);
        if (flaeche is not null)
            Feld(e, fach, flaecheFeld, ElsterWerte.Ganzzahl(flaeche.Value), hinweise);
        eltern.Add(e);
    }

    /// <summary>
    /// Miteigentumsanteil am Flurstück (E7423517/18) - nur bei Miteigentum. Bei Alleineigentum
    /// (Anteil 1) bleibt das Feld weg; das Schema sieht es dann nicht vor.
    /// </summary>
    private static void AnteilFeld(XElement eltern, XNamespace fach, FlurstueckDto f, List<string> hinweise)
    {
        if (f.Anteil >= 1m || f.Anteil <= 0m) return;
        var (zaehler, nenner) = BruchVonAnteil(f.Anteil);
        Feld(eltern, fach, "E7423517", zaehler.ToString(CultureInfo.InvariantCulture), hinweise);
        Feld(eltern, fach, "E7423518", nenner.ToString(CultureInfo.InvariantCulture), hinweise);
    }

    /// <summary>Rechnet 0,25 auf 1/4, 0,5 auf 1/2, 0,3333 auf 1/3 - mit Toleranz.</summary>
    private static (int Zaehler, int Nenner) BruchVonAnteil(decimal anteil)
    {
        for (var nenner = 1; nenner <= 1000; nenner++)
        {
            var zaehler = (int)Math.Round(anteil * nenner, MidpointRounding.AwayFromZero);
            if (zaehler > 0 && Math.Abs(anteil - (decimal)zaehler / nenner) < 0.00005m)
                return (zaehler, nenner);
        }
        return ((int)Math.Round(anteil * 10000), 10000);
    }

    // =============================================================================================
    //  Baden-Württemberg (modifiziertes Bodenwertmodell)
    // =============================================================================================
    private static void Gw2BadenWuerttemberg(XElement gw2, GrundsteuerMeldungDto m, XNamespace fach,
        List<string> hinweise)
    {
        if (m.Grundstuecksflaeche is null)
            hinweise.Add("Grundstücksfläche fehlt - in Baden-Württemberg ist sie die alleinige Bewertungsgrundlage.");

        var grund = new XElement(fach + "Ang_Grund");
        Feld(grund, fach, ElsterFeld.GrundFlaeche,
            m.Grundstuecksflaeche is null ? null : ElsterWerte.Ganzzahl(m.Grundstuecksflaeche.Value), hinweise);
        Feld(grund, fach, ElsterFeld.GrundBodenrichtwert,
            m.Bodenrichtwert is null ? null : ElsterWerte.Betrag(m.Bodenrichtwert.Value), hinweise);
        gw2.Add(grund);

        if (m.Bodenrichtwert is null)
            hinweise.Add("Bodenrichtwert fehlt - in Baden-Württemberg ist er Pflichtangabe (E7403011). " +
                         "Liegen zwei Bodenrichtwerte vor, sind zwei Ang_Grund-Blöcke zu erklären.");

        // E7421322 ist in BW ein Ja/Nein-Feld: bebaut und überwiegend zu Wohnzwecken genutzt.
        var wohnnutzung = m.Grundstuecksart
            is Grundstuecksart.Einfamilienhaus
            or Grundstuecksart.Zweifamilienhaus
            or Grundstuecksart.Mietwohngrundstueck
            or Grundstuecksart.Wohnungseigentum;

        if (wohnnutzung)
            gw2.Add(new XElement(fach + "Ang_Grundstuecksart",
                new XElement(fach + ElsterFeld.BwBebautUndWohnzwecke, "1")));

        if (m.Wohnflaeche is not null || m.Nutzflaeche is not null || m.Baujahr is not null)
            hinweise.Add("Baden-Württemberg bewertet nur Grund und Boden: Wohn-/Nutzfläche und Baujahr " +
                         "gehen nicht in die Erklärung ein.");

        if (m.IstDenkmalgeschuetzt)
            hinweise.Add("Denkmalschutz wird in Baden-Württemberg über den Vordruck GW4 erklärt, " +
                         "den dieser Export nicht erzeugt.");

        if (m.Wohnlage is not null || m.DurchschnittlicherBodenrichtwert is not null)
            hinweise.Add("Wohnlage und durchschnittlicher Bodenrichtwert sind in Baden-Württemberg nicht erklärungsbedürftig.");
    }

    // =============================================================================================
    //  Hessen (Flächen-Faktor-Verfahren)
    // =============================================================================================

    private static void Gw2Hessen(XElement gw2, GrundsteuerMeldungDto m,
        IReadOnlyList<FlurstueckDto> flurstuecke, XNamespace fach, List<string> hinweise)
    {
        var grund = new XElement(fach + "Ang_Grund");
        var hatGemarkung = false;

        foreach (var f in flurstuecke)
        {
            var eintrag = new XElement(fach + "Gemarkungen");
            Feld(eintrag, fach, ElsterFeld.HeGemarkung, GemarkungVon(f, m), hinweise, 25);
            Feld(eintrag, fach, "E7423513", ElsterFormate.NurZiffern(f.Flur), hinweise, 5);
            Feld(eintrag, fach, "E7423514", ElsterFormate.NurZiffern(f.Zaehler), hinweise, 5);
            Feld(eintrag, fach, "E7423515", ElsterFormate.NurZiffern(f.Nenner), hinweise, 4);
            Feld(eintrag, fach, "E7423516",
                f.Flaeche is null ? null : ElsterWerte.Ganzzahl(f.Flaeche.Value), hinweise);
            Feld(eintrag, fach, "E7423512", GrundbuchblattGueltig(m.Grundbuchblatt, hinweise), hinweise, 6);
            AnteilFeld(eintrag, fach, f, hinweise);
            grund.Add(eintrag);
            hatGemarkung = true;
        }

        if (!hatGemarkung)
            hinweise.Add("Hessen verlangt mindestens ein Flurstück mit Gesamtfläche (E7423516).");

        if (grund.HasElements) gw2.Add(grund);

        if (m.Wohnflaeche is not null || m.Nutzflaeche is not null)
        {
            var wohn = new XElement(fach + "Ang_Wohn");
            Feld(wohn, fach, ElsterFeld.HeWohnflaeche,
                m.Wohnflaeche is null ? null : ElsterWerte.Ganzzahl(m.Wohnflaeche.Value), hinweise);
            Feld(wohn, fach, ElsterFeld.HeNutzflaeche,
                m.Nutzflaeche is null ? null : ElsterWerte.Ganzzahl(m.Nutzflaeche.Value), hinweise);
            gw2.Add(wohn);
        }

        if (m.Bodenrichtwert is not null)
            hinweise.Add("Hessen erklärt keinen Bodenrichtwert - der Lagefaktor wird aus den Daten der " +
                         "Finanzverwaltung gebildet (Bodenrichtwert / durchschnittlicher Bodenrichtwert).");

        if (m.Baujahr is not null)
            hinweise.Add("Baujahr ist im Hessischen Flächen-Faktor-Verfahren nicht erklärungsbedürftig.");
    }

    // =============================================================================================
    //  Bayern, Hamburg, Niedersachsen (Flurstücksaufstellung + Wohn-/Nutzfläche je Einheit)
    // =============================================================================================

    private static void Gw2Aufstellung(XElement gw2, GrundsteuerMeldungDto m,
        IReadOnlyList<FlurstueckDto> flurstuecke, bool mitNenner, XNamespace fach, List<string> hinweise)
    {
        var grund = new XElement(fach + "Ang_Grund");
        var aufstellung = new XElement(fach + "Aufstellung");
        var summe = 0m;
        var hatFlaechen = false;

        var gemeinde = new XElement(fach + "Ang_Gemeinde");
        Feld(gemeinde, fach, ElsterFeld.AufstellungGemeinde, m.Lage.Ort, hinweise, 999);
        if (gemeinde.HasElements) aufstellung.Add(gemeinde);

        var gemarkungFlur = new XElement(fach + "Ang_GemarkungFlur");
        var nummer = 0;

        foreach (var f in flurstuecke)
        {
            nummer++;
            var eintrag = new XElement(fach + "GemarkungFlur");
            Feld(eintrag, fach, "FlurstueckNr", nummer.ToString(CultureInfo.InvariantCulture), hinweise);
            Feld(eintrag, fach, ElsterFeld.AufstellungFlaeche,
                f.Flaeche is null ? null : ElsterWerte.Ganzzahl(f.Flaeche.Value), hinweise);
            Feld(eintrag, fach, ElsterFeld.AufstellungGemarkung, GemarkungVon(f, m), hinweise, 999);
            Feld(eintrag, fach, ElsterFeld.AufstellungZaehler, ElsterFormate.NurZiffern(f.Zaehler), hinweise, 5);
            if (mitNenner) // Hamburg führt in der Aufstellung keinen Nenner
                Feld(eintrag, fach, ElsterFeld.AufstellungNenner, ElsterFormate.NurZiffern(f.Nenner), hinweise, 4);
            Feld(eintrag, fach, ElsterFeld.AufstellungGrundbuchblatt,
                GrundbuchblattGueltig(m.Grundbuchblatt, hinweise), hinweise, 6);
            AnteilFeld(eintrag, fach, f, hinweise);

            if (f.Flaeche is not null)
            {
                summe += f.Flaeche.Value;
                hatFlaechen = true;
            }

            gemarkungFlur.Add(eintrag);
        }

        if (gemarkungFlur.HasElements) aufstellung.Add(gemarkungFlur);

        if (hatFlaechen)
        {
            aufstellung.Add(new XElement(fach + "Sum",
                new XElement(fach + ElsterFeld.AufstellungSumme, ElsterWerte.Ganzzahl(summe))));
        }
        else
        {
            hinweise.Add("Keine Flurstücksfläche erfasst - die Aufstellung (E7423516) bleibt unvollständig.");
        }

        if (aufstellung.HasElements) grund.Add(aufstellung);

        if (hatFlaechen)
        {
            grund.Add(new XElement(fach + "Gesamt_Sum",
                new XElement(fach + ElsterFeld.AufstellungGesamtsumme, ElsterWerte.Ganzzahl(summe))));
        }

        // Wohnraumförderung: Ablaufdaten und Zurechnung zu einer Wohnungsbaugesellschaft.
        // In der BY/HH/NI-Reihenfolge steht Zusatz_Angaben vor Ang_Grund.
        var zusatzAngaben = m.Zusatzangaben;
        if (zusatzAngaben.FoerderungAblaufZuerst is not null || zusatzAngaben.FoerderungAblaufZuletzt is not null
            || !string.IsNullOrWhiteSpace(zusatzAngaben.WohnbaugesellschaftArt))
        {
            var zusatz = new XElement(fach + "Zusatz_Angaben");

            if (zusatzAngaben.FoerderungAblaufZuerst is not null || zusatzAngaben.FoerderungAblaufZuletzt is not null)
            {
                var wohnraum = new XElement(fach + "Wohnraum");
                if (zusatzAngaben.FoerderungAblaufZuerst is not null)
                    Feld(wohnraum, fach, "E7443501", ElsterWerte.Datum(zusatzAngaben.FoerderungAblaufZuerst.Value), hinweise);
                if (zusatzAngaben.FoerderungAblaufZuletzt is not null)
                    Feld(wohnraum, fach, "E7443601", ElsterWerte.Datum(zusatzAngaben.FoerderungAblaufZuletzt.Value), hinweise);
                zusatz.Add(wohnraum);
            }

            if (!string.IsNullOrWhiteSpace(zusatzAngaben.WohnbaugesellschaftArt))
            {
                zusatz.Add(new XElement(fach + "Wohnbaugesellschaft",
                    new XElement(fach + "E7443701", zusatzAngaben.WohnbaugesellschaftArt)));
            }

            gw2.Add(zusatz);
        }

        // Herrichtung für steuerbefreite Zwecke (E7441701/1801) - vor Ang_Grund.
        if (m.Zusatzangaben.HerrichtungProzent is not null || m.Zusatzangaben.HerrichtungBefreiung is not null)
        {
            var herrichtung = new XElement(fach + "Herrichtung_Beguenstigt");
            if (m.Zusatzangaben.HerrichtungProzent is not null)
                Feld(herrichtung, fach, "E7441701",
                    m.Zusatzangaben.HerrichtungProzent.Value.ToString(CultureInfo.InvariantCulture), hinweise);
            if (Befreiungen.IstGueltig(m.Zusatzangaben.HerrichtungBefreiung))
                Feld(herrichtung, fach, "E7441801",
                    m.Zusatzangaben.HerrichtungBefreiung!.PadLeft(2, '0'), hinweise);
            gw2.Add(herrichtung);
        }

        if (grund.HasElements) gw2.Add(grund);

        if (m.Wohnflaeche is not null || m.Nutzflaeche is not null)
        {
            var angWohn = new XElement(fach + "Ang_Wohn");
            var einzeln = new XElement(fach + "Ang_WohnEinz");
            Feld(einzeln, fach, ElsterFeld.WohnEinheitBezeichnung, "Gebäude", hinweise, 25);
            Feld(einzeln, fach, ElsterFeld.WohnEinheitWohnflaeche,
                m.Wohnflaeche is null ? null : ElsterWerte.Ganzzahl(m.Wohnflaeche.Value), hinweise);
            Feld(einzeln, fach, ElsterFeld.WohnEinheitNutzflaeche,
                m.Nutzflaeche is null ? null : ElsterWerte.Ganzzahl(m.Nutzflaeche.Value), hinweise);
            angWohn.Add(einzeln);

            // Abgrenzbare steuerbefreite Flächen (E7440801-03, E7440404) je Wohnblock.
            foreach (var abgrenzbar in m.Zusatzangaben.WohnAbgrenzbar)
            {
                var element = new XElement(fach + "Abgrenzbar");
                if (!string.IsNullOrWhiteSpace(abgrenzbar.Bezeichnung))
                    element.Add(new XElement(fach + "E7440801", abgrenzbar.Bezeichnung));
                if (abgrenzbar.Wohnflaeche is not null)
                    element.Add(new XElement(fach + "E7440802", ElsterWerte.Ganzzahl(abgrenzbar.Wohnflaeche.Value)));
                if (abgrenzbar.Nutzflaeche is not null)
                    element.Add(new XElement(fach + "E7440803", ElsterWerte.Ganzzahl(abgrenzbar.Nutzflaeche.Value)));
                if (Befreiungen.IstGueltig(abgrenzbar.Befreiung))
                    element.Add(new XElement(fach + "E7440404", abgrenzbar.Befreiung!.PadLeft(2, '0')));
                if (element.HasElements) einzeln.Add(element);
            }

            var summeWohn = (m.Wohnflaeche ?? 0m) + (m.Nutzflaeche ?? 0m);
            angWohn.Add(new XElement(fach + "Sum",
                new XElement(fach + ElsterFeld.WohnSumme, ElsterWerte.Ganzzahl(summeWohn))));

            gw2.Add(angWohn);
        }

        // Zivilschutz (E7422371) - nach Ang_Wohn.
        if (m.Zusatzangaben.ZivilschutzflaecheLand is not null)
        {
            gw2.Add(new XElement(fach + "Zivilschutz",
                new XElement(fach + "E7422371",
                    ElsterWerte.Ganzzahl(m.Zusatzangaben.ZivilschutzflaecheLand.Value))));
        }

        if (m.Bodenrichtwert is not null)
            hinweise.Add("Flächenmodell: ein Bodenrichtwert wird nicht erklärt - der Lagefaktor kommt aus " +
                         "der Bodenrichtwertdatenbank der Finanzverwaltung.");

        if (m.Baujahr is not null)
            hinweise.Add("Baujahr ist im reinen Flächenmodell nicht erklärungsbedürftig.");
    }
}
