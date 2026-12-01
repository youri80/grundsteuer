using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Validation;

namespace GrundsteuerPortal.Core.Elster;

/// <summary>
/// Erzeugt aus einer Meldung das vollständige ELSTER-XML: Umschlag (TransportHeader/Nutzdatenblock)
/// plus Fachdaten (E88 mit GW1, GW2 und Vorsatz) in der Datenart des jeweiligen Bundeslandes.
///
/// Aufruf: <c>GrundsteuerXmlBuilder.Erzeuge(meldung, optionen)</c>. Das Ergebnis enthält neben dem
/// XML alle Angaben, die nicht abgebildet werden konnten - das ist der ehrliche Teil: lieber ein
/// Hinweis in der Oberfläche als ein Feld, das stillschweigend leer bleibt.
///
/// Die Elementreihenfolge folgt streng den XSD-Sequenzen; sie ist NICHT alphabetisch und
/// unterscheidet sich zwischen den Datenarten (z. B. steht das Geburtsdatum im Bundesmodell vor,
/// in Bayern nach dem Namen). Deshalb wird je Datenart über eine Reihenfolgetabelle gebaut.
/// </summary>
public static partial class GrundsteuerXmlBuilder
{
    /// <summary>Namespace des ELSTER-Umschlags (Transportkopf und Nutzdatenblock).</summary>
    private static readonly XNamespace Umschlag = "http://www.elster.de/elsterxml/schema/v11";

    /// <summary>Familie der Erklärung - steuert GW1-Aufbau, Feldkennungen und GW2-Struktur.</summary>
    private enum Familie
    {
        /// <summary>Grundsteuerwert (Bundesmodell) - GW1 mit Gemarkungen/Einz, GW2 mit Flächenklassen.</summary>
        Bundesmodell,
        /// <summary>GrundsteuerBW - GW1 mit Gemarkungen/Gemarkung, GW2 nur Fläche und Bodenrichtwert.</summary>
        BadenWuerttemberg,
        /// <summary>GrundsteuerBY/HH/NI - Flurstücke in GW2/Aufstellung, GW1 nur mit Lage/Einz.</summary>
        Aufstellung,
        /// <summary>GrundsteuerHE - eigene Feldkennungen, Flurstücke in Lage/Gemarkungen und GW2.</summary>
        Hessen
    }

    /// <summary>Baut das ELSTER-XML für eine Meldung.</summary>
    public static ElsterXmlErgebnis Erzeuge(GrundsteuerMeldungDto meldung, ElsterXmlOptionen? optionen = null)
    {
        ArgumentNullException.ThrowIfNull(meldung);

        var opt = optionen ?? new ElsterXmlOptionen();
        var info = meldung.BundeslandInfo;
        var hinweise = new List<string>();
        var fach = XNamespace.Get(FachNamespaceFuer(info.Datenart));

        // Grundsteuer A (Betrieb der Land- und Forstwirtschaft) wird über GW3/GW3A erklärt - ein
        // Grundvermögen-GW2 gibt es dafür nicht. Alles andere läuft über die Anlage Grundstück.
        var istLandwirtschaft = meldung.Grundstuecksart == Grundstuecksart.LandForstwirtschaft;

        var fachdaten = new XElement(fach + "E88",
            new XAttribute("version", "2"),
            BaueGw1(meldung, info, opt, fach, hinweise));

        if (istLandwirtschaft)
        {
            fachdaten.Add(BaueGw3(meldung, info, fach, hinweise));
            fachdaten.Add(BaueGw3A(meldung, fach, hinweise));
        }
        else
        {
            fachdaten.Add(BaueGw2(meldung, info, fach, hinweise));
        }

        // Baden-Württemberg: Anlage GW4 (Befreiung, Vergünstigung, Denkmal).
        if (info.Datenart == "GrundsteuerBW")
        {
            var gw4 = BaueGw4Bw(meldung, fach);
            if (gw4.HasElements) fachdaten.Add(gw4);
        }

        fachdaten.Add(BaueVorsatz(meldung, info, opt, fach, hinweise));

        var ticket = opt.NutzdatenTicket
                     ?? Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);

        var bufa = ElsterFormate.NurZiffern(meldung.Bundesfinanzamtsnummer);
        if (bufa.Length != 4)
        {
            hinweise.Add($"Bundesfinanzamtsnummer fehlt oder ist nicht vierstellig (\"{meldung.Bundesfinanzamtsnummer}\") - " +
                         "der Empfänger im Nutzdatenkopf bleibt damit unbestimmt.");
            bufa = "0000";
        }

        var dokument = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement(Umschlag + "Elster",
                new XElement(Umschlag + "TransferHeader",
                    new XAttribute("version", "11"),
                    new XElement(Umschlag + "Verfahren", "ElsterErklaerung"),
                    new XElement(Umschlag + "DatenArt", info.Datenart),
                    new XElement(Umschlag + "Vorgang", "send-Auth"),
                    opt.Testmerker is null
                        ? null
                        : new XElement(Umschlag + "Testmerker", opt.Testmerker),
                    new XElement(Umschlag + "HerstellerID", opt.HerstellerId),
                    new XElement(Umschlag + "DatenLieferant", opt.DatenLieferant),
                    new XElement(Umschlag + "Datei",
                        new XElement(Umschlag + "Verschluesselung", "CMSEncryptedData"),
                        new XElement(Umschlag + "Kompression", "GZIP"),
                        new XElement(Umschlag + "TransportSchluessel"))),
                new XElement(Umschlag + "DatenTeil",
                    new XElement(Umschlag + "Nutzdatenblock",
                        new XElement(Umschlag + "NutzdatenHeader",
                            new XAttribute("version", "11"),
                            new XElement(Umschlag + "NutzdatenTicket", ticket),
                            new XElement(Umschlag + "Empfaenger",
                                new XAttribute("id", "F"), bufa),
                            new XElement(Umschlag + "Hersteller",
                                new XElement(Umschlag + "ProduktName", opt.ProduktName),
                                new XElement(Umschlag + "ProduktVersion", opt.ProduktVersion)),
                            new XElement(Umschlag + "DatenLieferant", opt.DatenLieferant)),
                        new XElement(Umschlag + "Nutzdaten", fachdaten)))));

        return new ElsterXmlErgebnis(dokument, info.Datenart, fach.NamespaceName, hinweise);
    }

    /// <summary>
    /// Der Fachdaten-Namespace je Datenart. Er lautet immer
    /// <c>http://finkonsens.de/elster/elstererklaerung/{datenart}/e88/v2</c> in Kleinbuchstaben.
    /// </summary>
    public static string FachNamespaceFuer(string datenArt) =>
        $"http://finkonsens.de/elster/elstererklaerung/{datenArt.ToLowerInvariant()}/e88/v2";

    private static Familie FamilieFuer(string datenArt) => datenArt switch
    {
        "GrundsteuerBW" => Familie.BadenWuerttemberg,
        "GrundsteuerHE" => Familie.Hessen,
        "GrundsteuerBY" or "GrundsteuerHH" or "GrundsteuerNI" => Familie.Aufstellung,
        _ => Familie.Bundesmodell
    };

    // =============================================================================================
    //  GW1 - Hauptvordruck
    // =============================================================================================

    private static XElement BaueGw1(GrundsteuerMeldungDto m, BundeslandInfo info, ElsterXmlOptionen opt,
        XNamespace fach, List<string> hinweise)
    {
        var fam = FamilieFuer(info.Datenart);
        var flurstuecke = FlurstueckeAusMeldung(m);
        var gw1 = new XElement(fach + "GW1");

        // ---- Angaben zur Feststellung -----------------------------------------------------------
        var feststellung = new XElement(fach + "Ang_Feststellung");
        var grundFeld = fam switch
        {
            Familie.Aufstellung => "E7401313",   // 1 Hauptfeststellung, 2 Nachfeststellung, 3 Fortschreibung
            Familie.Hessen => "E7401314",        // 1 Hauptveranlagung, 2 Nachveranlagung, 3 Neuveranlagung
            _ => ElsterFeld.GrundDerFeststellung // 1 … 5 (Art- und Wertfortschreibung getrennt)
        };

        var grund = opt.GrundDerFeststellung ?? GrundDerFeststellungCode(m.Erklaerungsart, fam, hinweise);
        Feld(feststellung, fach, grundFeld, grund, hinweise);

        // Baden-Württemberg kennt in GW1 nur "unbebaut" (1) und "Land-/Forstwirtschaft" (3) -
        // bebaute Grundstücke werden dort über das Ja/Nein-Feld E7421322 in GW2 abgebildet.
        var artDerEinheit = ElsterWerte.ArtDerEinheitCode(m.Grundstuecksart);
        if (fam == Familie.BadenWuerttemberg && artDerEinheit == "2") artDerEinheit = null;

        Feld(feststellung, fach, ElsterFeld.ArtDerEinheit, artDerEinheit, hinweise);
        gw1.Add(feststellung);

        // ---- Lage ---------------------------------------------------------------------------------
        var lage = new XElement(fach + "Lage");
        Feld(lage, fach, ElsterFeld.LageStrasse, m.Lage.Strasse, hinweise, 25);
        Feld(lage, fach, ElsterFeld.LageHausnummer, m.Lage.Hausnummer, hinweise, 4);
        Feld(lage, fach, ElsterFeld.LageHausnummerZusatz, m.Lage.HausnummerZusatz, hinweise, 10);
        Feld(lage, fach, ElsterFeld.LagePostleitzahl, ElsterFormate.NurZiffern(m.Lage.Postleitzahl), hinweise, 5);
        Feld(lage, fach, ElsterFeld.LageOrt,
            string.IsNullOrWhiteSpace(m.Lage.Ortsteil) ? m.Lage.Ort : $"{m.Lage.Ort} {m.Lage.Ortsteil}", hinweise, 25);

        if (fam == Familie.Hessen)
        {
            var erstes = flurstuecke.FirstOrDefault();
            if (erstes is not null) lage.Add(BaueGemarkungenHessen(erstes, m, fach, hinweise));
        }
        else if (fam == Familie.Aufstellung)
        {
            var erstes = flurstuecke.FirstOrDefault();
            if (erstes is not null) lage.Add(BaueEinzAufstellung(erstes, m, info, fach, hinweise));
        }

        gw1.Add(lage);

        // Mehrere hebeberechtigte Gemeinden (E7401190) - nach Lage, vor Gemarkungen.
        if (m.Zusatzangaben.BetriebInMehrerenGemeinden)
        {
            gw1.Add(new XElement(fach + "Mehrere_Gemeinden",
                new XElement(fach + "E7401190", "1")));
        }

        // ---- Gemarkungen/Flurstücke im Hauptvordruck (Bundesmodell und BW) ------------------------
        // Bei Grundsteuer A stehen die Flurstücke vollständig in der Anlage GW3; im Hauptvordruck
        // würden sie doppelt erklärt und die Flächenprüfung von ELSTER gegen GW2 fehlschlagen.
        var istLandwirtschaft = m.Grundstuecksart == Grundstuecksart.LandForstwirtschaft;
        if (!istLandwirtschaft && fam is Familie.Bundesmodell or Familie.BadenWuerttemberg)
            gw1.Add(BaueGemarkungenHauptvordruck(flurstuecke, m, fam, fach, hinweise));

        // ---- Empfangsbevollmächtigter (GW1/Empfangsv) ------------------------------------------
        // Bundesmodell und BW führen den Block vor den ergänzenden Angaben; BY/HH/NI/HE danach.
        var ergNachEigentuemern = m.BundeslandInfo.Datenart
            is "GrundsteuerBY" or "GrundsteuerHH" or "GrundsteuerNI" or "GrundsteuerHE";
        var empfangsv = BaueEmpfangsv(m, fach, hinweise);
        if (!ergNachEigentuemern && empfangsv.HasElements) gw1.Add(empfangsv);

        // ---- Ergänzende Angaben zur Feststellungserklärung ---------------------------------------
        // Kopf je Datenart: E7486500 (Auswahl 1-4), E7411707 (BW/HH) oder E7413001 (HE) als Ja/Nein,
        // danach der Freitext E7411702. Beide Felder sind freiwillig.
        var ergaenzend = new XElement(fach + "Erg_Angaben");
        if (m.BundeslandInfo.Datenart is "GrundsteuerBW" or "GrundsteuerHH")
            Feld(ergaenzend, fach, "E7411707", m.Zusatzangaben.ErgAngabenAbweichend ? "1" : null, hinweise);
        else if (m.BundeslandInfo.Datenart == "GrundsteuerHE")
            Feld(ergaenzend, fach, "E7413001", m.Zusatzangaben.ErgAngabenAbweichend ? "1" : null, hinweise);
        else
            Feld(ergaenzend, fach, "E7486500", m.Zusatzangaben.ErgAngabenGrund, hinweise);
        Feld(ergaenzend, fach, "E7411702", m.Zusatzangaben.ErgAngabenText, hinweise, 999);

        // Nur Bundesmodell und BW führen Erg_Angaben vor den Eigentumsverhältnissen; BY, HH, NI
        // und HE stellen den Block hinter die Eigentümer. Eine falsche Position ist ein Schemafehler.
        if (!ergNachEigentuemern && ergaenzend.HasElements) gw1.Add(ergaenzend);

        // ---- Eigentumsverhältnisse und Eigentümer -------------------------------------------------
        gw1.Add(BaueEigentumsverhaeltnisse(m, fam, fach, hinweise));

        var gemeinschaft = BaueGemeinschaft(m, fach, hinweise);
        if (gemeinschaft.HasElements) gw1.Add(gemeinschaft);

        foreach (var element in BaueEigentuemer(m, fam, fach, hinweise))
            gw1.Add(element);

        if (ergNachEigentuemern && ergaenzend.HasElements) gw1.Add(ergaenzend);

        // ---- Empfangsbevollmächtigter (GW1/Empfangsv) ------------------------------------------
        if (ergNachEigentuemern && empfangsv.HasElements) gw1.Add(empfangsv);

        return gw1;
    }

    /// <summary>
    /// GW1/Empfangsv – Empfangsbevollmächtigter nach § 183a AO. Leer, solange im Wizard kein
    /// Bevollmächtigter gewählt ist. Hessen führt die Anschrift im Block <c>Bescheidadresse</c>
    /// mit abweichenden Kennungen: E7404620 (Auslands-PLZ), E7404641 (PLZ-Zusatz), E7411601.
    /// </summary>
    private static XElement BaueEmpfangsv(GrundsteuerMeldungDto m, XNamespace fach, List<string> hinweise)
    {
        var block = new XElement(fach + "Empfangsv");
        var e = m.Empfangsbevollmaechtigter;
        if (!e.Vorhanden) return block;

        var he = m.BundeslandInfo.Datenart == "GrundsteuerHE";
        var istPerson = e.Art == EigentuemerArt.NatuerlichePerson;
        var plz = e.ImAusland ? null : ElsterFormate.NurZiffern(e.Postleitzahl);
        var land = e.ImAusland && Laender.IstGueltig(e.Land) ? e.Land : null;
        var anrede = ElsterWerte.AnredeCode(e.Anrede, e.Art);

        var ziel = he ? new XElement(fach + "Bescheidadresse") : block;

        // Die Telefonnummer steht je Modell an anderer Stelle: HH nach dem Titel, BW nach dem
        // Hausnummerzusatz, alle übrigen am Ende des Blocks.
        var telefonNachTitel = m.BundeslandInfo.Datenart == "GrundsteuerHH";
        var telefonNachZusatz = m.BundeslandInfo.Datenart == "GrundsteuerBW";
        var telefonAmEnde = !telefonNachTitel && !telefonNachZusatz;

        Feld(ziel, fach, "E7404610", anrede, hinweise);
        Feld(ziel, fach, "E7404614", e.Titel, hinweise, 15);
        if (telefonNachTitel) Feld(ziel, fach, "E7412201", e.Telefon, hinweise, 16);
        Feld(ziel, fach, "E7404613", istPerson ? e.Vorname : e.Name, hinweise, 25);
        Feld(ziel, fach, "E7404611", istPerson ? e.Name : null, hinweise, 25);
        Feld(ziel, fach, "E7404624", e.Strasse, hinweise, 25);
        Feld(ziel, fach, "E7404625", e.Hausnummer, hinweise, 4);
        Feld(ziel, fach, "E7404626", e.HausnummerZusatz, hinweise, 10);
        if (telefonNachZusatz) Feld(ziel, fach, "E7412201", e.Telefon, hinweise, 16);
        Feld(ziel, fach, "E7404640", plz, hinweise, 5);

        if (he)
        {
            Feld(ziel, fach, "E7404622", e.Ort, hinweise, 25);
            Feld(ziel, fach, "E7404641", null, hinweise, 5); // PLZ-Zusatz wird nicht erfasst
            Feld(ziel, fach, "E7404627", e.Postfach, hinweise, 6);
            Feld(ziel, fach, "E7404620", e.ImAusland ? e.AuslandsPostleitzahl : null, hinweise, 12);
            Feld(ziel, fach, "E7404630", land, hinweise);
            Feld(ziel, fach, "E7411601", e.IstBruchteilsgemeinschaft ? "1" : null, hinweise);
        }
        else
        {
            Feld(ziel, fach, "E7404627", e.Postfach, hinweise, 6);
            Feld(ziel, fach, "E7404622", e.Ort, hinweise, 25);
            Feld(ziel, fach, "E7412802", e.ImAusland ? e.AuslandsPostleitzahl : null, hinweise, 12);
            Feld(ziel, fach, "E7404630", land, hinweise);
            if (telefonAmEnde) Feld(ziel, fach, "E7412201", e.Telefon, hinweise, 16);
            Feld(ziel, fach, "E7412901", e.IstBruchteilsgemeinschaft ? "1" : null, hinweise);
        }

        if (he) block.Add(ziel);

        if (!e.IstVollstaendig)
            hinweise.Add($"Empfangsbevollmächtigter: Name, Straße, Ort und Postleitzahl (oder "
                         + $"Auslands-Postleitzahl und Land) fehlen – der Bescheid ist nicht zustellbar.");

        return block;
    }

    /// <summary>
    /// Angaben zur Gemeinschaft (Erbengemeinschaft/Bruchteilsgemeinschaft) - GW1, vor den
    /// Eigentümern. Das Schema führt Name, Anschrift und optional den Anredeschlüssel.
    /// </summary>
    private static XElement BaueGemeinschaft(GrundsteuerMeldungDto m, XNamespace fach, List<string> hinweise)
    {
        var e = new XElement(fach + "Ang_Gemeinschaften");
        var z = m.Zusatzangaben;
        if (!z.IstGemeinschaft) return e;

        var he = m.BundeslandInfo.Datenart == "GrundsteuerHE";
        var bw = m.BundeslandInfo.Datenart == "GrundsteuerBW";

        Feld(e, fach, he ? "E7404850" : "E7403301", z.GemeinschaftAnrede, hinweise, 2);
        Feld(e, fach, he ? "E7412701" : "E7404591", z.GemeinschaftName, hinweise, 25);
        Feld(e, fach, he ? "E7404852" : "E7404592", z.GemeinschaftName2, hinweise, 25);
        Feld(e, fach, he ? "E7404853" : "E7413501", z.GemeinschaftStrasse, hinweise, 25);
        Feld(e, fach, he ? "E7404854" : "E7413601", z.GemeinschaftHausnummer, hinweise, 4);
        Feld(e, fach, he ? "E7404855" : "E7414526", z.GemeinschaftHausnummerZusatz, hinweise, 10);
        if (!z.GemeinschaftImAusland)
            Feld(e, fach, he ? "E7404856" : "E7413701", ElsterFormate.NurZiffern(z.GemeinschaftPostleitzahl), hinweise, 5);
        Feld(e, fach, he ? "E7404857" : "E7413703", z.GemeinschaftOrt, hinweise, 25);
        Feld(e, fach, he ? "E7404859" : "E7413702", z.GemeinschaftPostfach, hinweise, 6);
        if (z.GemeinschaftImAusland)
        {
            Feld(e, fach, he ? "E7404860" : bw ? "E7413901" : "E7403901", z.GemeinschaftAuslandsPlz, hinweise, 12);
            if (Laender.IstGueltig(z.GemeinschaftLand))
                Feld(e, fach, he ? "E7404861" : "E7413801", z.GemeinschaftLand, hinweise);
        }
        return e;
    }

    /// <summary>Grund der Feststellung aus der Erklärungsart. Nach- und Fortschreibungen sind aus den
    /// Portalangaben nicht sicher unterscheidbar, deshalb der Hinweis.</summary>
    private static string GrundDerFeststellungCode(Erklaerungsart art, Familie fam, List<string> hinweise)
    {
        if (art == Erklaerungsart.Erstmalig) return "1";

        hinweise.Add(fam == Familie.Bundesmodell
            ? "Grund der Feststellung wurde aus der Erklärungsart abgeleitet (2 = Nachfeststellung). " +
              "Für Art- und Wertfortschreibungen sind 3, 4 oder 5 zu setzen."
            : "Grund der Feststellung wurde aus der Erklärungsart abgeleitet (2 = Nachfeststellung). " +
              "Für Fortschreibungen ist 3 zu setzen.");

        return art == Erklaerungsart.Aenderung ? "2" : "1";
    }

    /// <summary>Gemarkungen/Gemarkung im Hauptvordruck: Bundesmodell nutzt Einz, BW nutzt Gemarkung.</summary>
    private static XElement BaueGemarkungenHauptvordruck(IReadOnlyList<FlurstueckDto> flurstuecke,
        GrundsteuerMeldungDto m, Familie fam, XNamespace fach, List<string> hinweise)
    {
        var gemarkungen = new XElement(fach + "Gemarkungen");
        var kindName = fam == Familie.BadenWuerttemberg ? "Gemarkung" : "Einz";

        foreach (var f in flurstuecke)
        {
            var einz = new XElement(fach + kindName);
            Feld(einz, fach, ElsterFeld.Gemarkung, GemarkungVon(f, m), hinweise, 25);
            Feld(einz, fach, ElsterFeld.Grundbuchblatt, GrundbuchblattGueltig(m.Grundbuchblatt, hinweise), hinweise, 6);
            Feld(einz, fach, ElsterFeld.Flur, ElsterFormate.NurZiffern(f.Flur), hinweise, 5);
            Feld(einz, fach, ElsterFeld.FlurstueckZaehler, ElsterFormate.NurZiffern(f.Zaehler), hinweise, 5);
            Feld(einz, fach, ElsterFeld.FlurstueckNenner, ElsterFormate.NurZiffern(f.Nenner), hinweise, 4);
            Feld(einz, fach, ElsterFeld.FlurstueckFlaeche,
                f.Flaeche is null ? null : ElsterWerte.Ganzzahl(f.Flaeche.Value), hinweise);

            if (AnteilVomFlurstueck(f) is var (anteilZaehler, anteilNenner) && (anteilZaehler, anteilNenner) != (1, 1))
            {
                var (zaehler, nenner) = (anteilZaehler, anteilNenner);
                Feld(einz, fach, ElsterFeld.AnteilZaehler, zaehler.ToString(CultureInfo.InvariantCulture), hinweise);
                Feld(einz, fach, ElsterFeld.AnteilNenner, nenner.ToString(CultureInfo.InvariantCulture), hinweise);
            }

            // Es wird genau eine Fläche in GW2 erklärt - das Flurstück gehört vollständig dazu.
            Feld(einz, fach, ElsterFeld.AnteilFlaecheZuordnung, "1", hinweise);
            gemarkungen.Add(einz);
        }

        return gemarkungen;
    }

    /// <summary>Hessen führt Gemarkung, Flur und Flurstück direkt unter Lage/Gemarkungen (ein Flurstück).</summary>
    private static XElement BaueGemarkungenHessen(FlurstueckDto f, GrundsteuerMeldungDto m,
        XNamespace fach, List<string> hinweise)
    {
        var gemarkungen = new XElement(fach + "Gemarkungen");
        Feld(gemarkungen, fach, "E7401133", GemarkungVon(f, m), hinweise, 25);
        Feld(gemarkungen, fach, "E7401134", GrundbuchblattGueltig(m.Grundbuchblatt, hinweise), hinweise, 6);
        Feld(gemarkungen, fach, "E7401135", ElsterFormate.NurZiffern(f.Flur), hinweise, 5);
        Feld(gemarkungen, fach, "E7401136", ElsterFormate.NurZiffern(f.Zaehler), hinweise, 5);
        Feld(gemarkungen, fach, "E7401137", ElsterFormate.NurZiffern(f.Nenner), hinweise, 4);
        return gemarkungen;
    }

    /// <summary>BY, HH und NI erklären das Flurstück der Lage in Lage/Einz; die Liste steht in GW2.</summary>
    private static XElement BaueEinzAufstellung(FlurstueckDto f, GrundsteuerMeldungDto m, BundeslandInfo info,
        XNamespace fach, List<string> hinweise)
    {
        var einz = new XElement(fach + "Einz");
        Feld(einz, fach, "E7403511", GemarkungVon(f, m), hinweise, 25);
        Feld(einz, fach, "E7403512", GrundbuchblattGueltig(m.Grundbuchblatt, hinweise), hinweise, 6);
        if (info.Datenart == "GrundsteuerNI")
            Feld(einz, fach, "E7403313", ElsterFormate.NurZiffern(f.Flur), hinweise, 5);

        Feld(einz, fach, "E7403514", ElsterFormate.NurZiffern(f.Zaehler), hinweise, 5);
        if (info.Datenart != "GrundsteuerHH")
            Feld(einz, fach, "E7403515", ElsterFormate.NurZiffern(f.Nenner), hinweise, 4);
        return einz;
    }

    private static XElement BaueEigentumsverhaeltnisse(GrundsteuerMeldungDto m, Familie fam,
        XNamespace fach, List<string> hinweise)
    {
        var eigentumsverh = new XElement(fach + "Eigentumsverh");
        var code = ElsterWerte.EigentumsverhaeltnisseCode(m.Eigentuemer, out var eindeutig);
        if (!eindeutig)
            hinweise.Add("Eigentumsverhältnis (E7401340) ist aus den Eigentümerangaben nicht eindeutig ableitbar " +
                         "(z. B. Ehegatten vs. Bruchteilsgemeinschaft) - es wurde der allgemeine Fall gesetzt.");

        Feld(eigentumsverh, fach, ElsterFeld.Eigentumsverhaeltnisse, code, hinweise);
        return eigentumsverh;
    }

    /// <summary>
    /// Reihenfolge der Eigentümerfelder je Datenart. Die Schemata ordnen unterschiedlich
    /// (Geburtsdatum vor oder nach dem Namen), deshalb wird die Sequenz nicht geraten.
    /// </summary>
    private static string[] EigentuemerReihenfolge(Familie fam) => fam switch
    {
        Familie.Aufstellung => new[]
        {
            ElsterFeld.EigentuemerAnrede, ElsterFeld.EigentuemerTitel, "E7414601",
            ElsterFeld.EigentuemerVorname, ElsterFeld.EigentuemerName, ElsterFeld.EigentuemerGeburtsdatum,
            ElsterFeld.EigentuemerIdNr, ElsterFeld.EigentuemerWirtschaftsIdNr,
            ElsterFeld.EigentuemerStrasse, ElsterFeld.EigentuemerHausnummer, ElsterFeld.EigentuemerHausnummerZusatz,
            ElsterFeld.EigentuemerPostleitzahl, ElsterFeld.EigentuemerPostfach, ElsterFeld.EigentuemerOrt,
            ElsterFeld.EigentuemerAuslandsPostleitzahl, ElsterFeld.EigentuemerLand,
            ElsterFeld.EigentuemerFinanzamt, ElsterFeld.EigentuemerSteuernummer
        },
        Familie.Hessen => new[]
        {
            ElsterFeld.EigentuemerAnrede, ElsterFeld.EigentuemerTitel,
            ElsterFeld.EigentuemerVorname, ElsterFeld.EigentuemerName, ElsterFeld.EigentuemerGeburtsdatum,
            ElsterFeld.EigentuemerStrasse, ElsterFeld.EigentuemerHausnummer, ElsterFeld.EigentuemerHausnummerZusatz,
            ElsterFeld.EigentuemerPostleitzahl, ElsterFeld.EigentuemerPostfach, ElsterFeld.EigentuemerOrt,
            ElsterFeld.EigentuemerAuslandsPostleitzahl, ElsterFeld.EigentuemerLand,
            ElsterFeld.EigentuemerFinanzamt, ElsterFeld.EigentuemerSteuernummer,
            ElsterFeld.EigentuemerIdNr, ElsterFeld.EigentuemerWirtschaftsIdNr
        },
        _ => new[]
        {
            ElsterFeld.EigentuemerAnrede, ElsterFeld.EigentuemerTitel, ElsterFeld.EigentuemerGeburtsdatum,
            ElsterFeld.EigentuemerVorname, ElsterFeld.EigentuemerName,
            ElsterFeld.EigentuemerStrasse, ElsterFeld.EigentuemerHausnummer, ElsterFeld.EigentuemerHausnummerZusatz,
            ElsterFeld.EigentuemerPostleitzahl, ElsterFeld.EigentuemerPostfach, ElsterFeld.EigentuemerOrt,
            ElsterFeld.EigentuemerAuslandsPostleitzahl, ElsterFeld.EigentuemerLand,
            ElsterFeld.EigentuemerSteuernummer, ElsterFeld.EigentuemerIdNr, ElsterFeld.EigentuemerWirtschaftsIdNr
        }
    };

    private static IEnumerable<XElement> BaueEigentuemer(GrundsteuerMeldungDto m, Familie fam,
        XNamespace fach, List<string> hinweise)
    {
        var reihenfolge = EigentuemerReihenfolge(fam);
        var mehrere = m.Eigentuemer.Count > 1;
        var nummer = 0;

        // Reihenfolge wie in der Meldung: sie bestimmt die laufende Nummer (Beteiligter) im XML
        // und muss der Anzeige im Formular entsprechen.
        foreach (var x in m.Eigentuemer)
        {
            nummer++;
            var element = new XElement(fach + "Eigentuemer");
            Feld(element, fach, ElsterFeld.Beteiligter, nummer.ToString(CultureInfo.InvariantCulture), hinweise);

            // Werte je Feldkennung sammeln und in der Reihenfolge der Datenart ausgeben.
            // Natürliche Personen: Vorname (Zeile 1) + Name (Zeile 2) + IdNr.
            // Juristische Personen und Gesellschaften: Firma in Zeile 1, keine IdNr.
            var istNatuerlichePerson = x.Art == EigentuemerArt.NatuerlichePerson;
            var werte = new Dictionary<string, (string? Wert, int MaxLaenge)>
            {
                [ElsterFeld.EigentuemerAnrede] = (ElsterWerte.AnredeCode(x.Anrede, x.Art), 0),
                [ElsterFeld.EigentuemerVorname] = (istNatuerlichePerson ? x.Vorname : x.Name, 25),
                [ElsterFeld.EigentuemerName] = (istNatuerlichePerson ? x.Name : null, 25),
                [ElsterFeld.EigentuemerGeburtsdatum] = (x.Geburtsdatum is null ? null : ElsterWerte.Datum(x.Geburtsdatum.Value), 0),
                [ElsterFeld.EigentuemerStrasse] = (x.Strasse, 25),
                [ElsterFeld.EigentuemerHausnummer] = (x.Hausnummer, 4),
                [ElsterFeld.EigentuemerHausnummerZusatz] = (x.HausnummerZusatz, 10),
                [ElsterFeld.EigentuemerPostleitzahl] = (x.ImAusland ? null : ElsterFormate.NurZiffern(x.Postleitzahl), 5),
                [ElsterFeld.EigentuemerAuslandsPostleitzahl] = (x.ImAusland ? x.AuslandsPostleitzahl : null, 12),
                [ElsterFeld.EigentuemerPostfach] = (x.Postfach, 6),
                [ElsterFeld.EigentuemerOrt] = (x.Ort, 25),
                [ElsterFeld.EigentuemerLand] = (null, 0),
                [ElsterFeld.EigentuemerSteuernummer] =
                    (ElsterWerte.IstElsterSteuernummer(x.Steuernummer, m.Bundesland) ? ElsterFormate.NurZiffern(x.Steuernummer) : null, 0),
                [ElsterFeld.EigentuemerWirtschaftsIdNr] =
                    (x.Art == EigentuemerArt.JuristischePerson ? ElsterWerte.WirtschaftsIdNr(x.WirtschaftsIdNr) : null, 11),
                [ElsterFeld.EigentuemerIdNr] =
                    (istNatuerlichePerson && ElsterWerte.IstEchteIdNr(x.IdNummer)
                        ? ElsterFormate.NurZiffern(x.IdNummer) : null, 0)
            };

            if (x.Steuernummer is not null && werte[ElsterFeld.EigentuemerSteuernummer].Wert is null)
                hinweise.Add($"Steuernummer des Eigentümers \"{x.Name}\" entspricht nicht dem 13-stelligen " +
                             "ELSTER-Format und wurde nicht übernommen.");

            // Die IdNr ist nur bei natürlichen Personen Erklärungsinhalt; juristische Personen
            // weisen sich über Wirtschafts-IdNr oder Steuernummer aus.
            if (istNatuerlichePerson && werte[ElsterFeld.EigentuemerIdNr].Wert is null)
                hinweise.Add($"Identifikationsnummer des Eigentümers \"{x.Name}\" liegt nicht im Klartext vor " +
                             "(nur Hash und letzte drei Stellen) - E7404519 bleibt leer, ELSTER verlangt sie aber.");

            foreach (var feld in reihenfolge)
            {
                if (!werte.TryGetValue(feld, out var eintrag)) continue;
                Feld(element, fach, feld, eintrag.Wert, hinweise, eintrag.MaxLaenge);
            }

            if (mehrere)
            {
                var (zaehler, nenner) = BruchVonEigentuemer(x);
                var anteil = new XElement(fach + "Anteil");
                Feld(anteil, fach, ElsterFeld.EigentuemerAnteilZaehler, zaehler.ToString(CultureInfo.InvariantCulture), hinweise);
                Feld(anteil, fach, ElsterFeld.EigentuemerAnteilNenner, nenner.ToString(CultureInfo.InvariantCulture), hinweise);
                element.Add(anteil);
            }

            // Gesetzlicher Vertreter: im Schema je Eigentümer, in der Meldung einmal erfasst -
            // er wird beim ersten Eigentümer ausgegeben (E7415101 ff.).
            if (ReferenceEquals(x, m.Eigentuemer[0])
                && !string.IsNullOrWhiteSpace(m.Zusatzangaben.VertreterName))
            {
                var vertreter = new XElement(fach + "Ges_Vertreter");
                var vz = m.Zusatzangaben;
                var hessen = m.BundeslandInfo.Datenart == "GrundsteuerHE";

                if (hessen)
                {
                    // Hessen nutzt eigene Kennungen (E74048xx) und stellt das Postfach hinter den Ort.
                    Feld(vertreter, fach, "E7404814", vz.VertreterTitel, hinweise, 15);
                    Feld(vertreter, fach, "E7404813", vz.VertreterVorname, hinweise, 25);
                    Feld(vertreter, fach, "E7404811", vz.VertreterName, hinweise, 25);
                    Feld(vertreter, fach, "E7404824", vz.VertreterStrasse, hinweise, 25);
                    Feld(vertreter, fach, "E7404825", vz.VertreterHausnummer, hinweise, 4);
                    if (!vz.VertreterImAusland)
                        Feld(vertreter, fach, "E7404840",
                            ElsterFormate.NurZiffern(vz.VertreterPostleitzahl), hinweise, 5);
                    Feld(vertreter, fach, "E7404822", vz.VertreterOrt, hinweise, 25);
                    Feld(vertreter, fach, "E7404827", vz.VertreterPostfach, hinweise, 6);
                    if (vz.VertreterImAusland)
                    {
                        Feld(vertreter, fach, "E7404820", vz.VertreterAuslandsPlz, hinweise, 12);
                        if (Laender.IstGueltig(vz.VertreterLand))
                            Feld(vertreter, fach, "E7404830", vz.VertreterLand, hinweise);
                    }
                }
                else
                {
                    Feld(vertreter, fach, "E7415102", vz.VertreterTitel, hinweise, 25);
                    Feld(vertreter, fach, "E7415201", vz.VertreterVorname, hinweise, 25);
                    Feld(vertreter, fach, "E7415301", vz.VertreterName, hinweise, 25);
                    Feld(vertreter, fach, "E7415401", vz.VertreterStrasse, hinweise, 25);
                    Feld(vertreter, fach, "E7415501", vz.VertreterHausnummer, hinweise, 4);
                    if (!vz.VertreterImAusland)
                        Feld(vertreter, fach, "E7415601",
                            ElsterFormate.NurZiffern(vz.VertreterPostleitzahl), hinweise, 5);
                    var bw = m.BundeslandInfo.Datenart == "GrundsteuerBW";
                    Feld(vertreter, fach, bw ? "E7405602" : "E7415602", vz.VertreterPostfach, hinweise, 6);
                    Feld(vertreter, fach, "E7415603", vz.VertreterOrt, hinweise, 25);
                    if (vz.VertreterImAusland)
                    {
                        Feld(vertreter, fach, "E7415702", vz.VertreterAuslandsPlz, hinweise, 12);
                        if (Laender.IstGueltig(vz.VertreterLand))
                            Feld(vertreter, fach, "E7415701", vz.VertreterLand, hinweise);
                    }
                    Feld(vertreter, fach, "E7415604", vz.VertreterTelefon, hinweise, 25);
                }

                element.Add(vertreter);
            }

            yield return element;
        }
    }

    // =============================================================================================
    //  Vorsatz - Steuerkopf des Nutzdatenblocks
    // =============================================================================================

    /// <summary>Anlage GW4 (Baden-Württemberg): Befreiung, Vergünstigung und Denkmal.</summary>
    private static XElement BaueGw4Bw(GrundsteuerMeldungDto m, XNamespace fach)
    {
        var z = m.Zusatzangaben;
        var gw4 = new XElement(fach + "GW4");

        if (!string.IsNullOrWhiteSpace(z.Gw4BefreiungArt) || z.Befreiungsflaechen.Count > 0
            || Befreiungen.IstGueltig(z.Gw4BefreiungNichtAbgrenzbarArt))
        {
            var befreiuung = new XElement(fach + "Befreiung");

            if (!string.IsNullOrWhiteSpace(z.Gw4BefreiungArt))
            {
                befreiuung.Add(new XElement(fach + "Gesamt",
                    new XElement(fach + "E7401362", z.Gw4BefreiungArt)));
            }

            if (z.Befreiungsflaechen.Count > 0)
            {
                var grundbesitz = new XElement(fach + "Grundbesitz");
                foreach (var flaeche in z.Befreiungsflaechen)
                {
                    var einz = new XElement(fach + "Einz");
                    if (!string.IsNullOrWhiteSpace(flaeche.Bezeichnung))
                        einz.Add(new XElement(fach + "E7440202", flaeche.Bezeichnung));
                    if (flaeche.Flaeche is not null)
                        einz.Add(new XElement(fach + "E7403164", ElsterWerte.Ganzzahl(flaeche.Flaeche.Value)));
                    if (Befreiungen.IstGueltig(flaeche.Nutzungsart))
                        einz.Add(new XElement(fach + "E7403163", flaeche.Nutzungsart));
                    if (einz.HasElements) grundbesitz.Add(einz);
                }

                if (grundbesitz.HasElements)
                    befreiuung.Add(new XElement(fach + "Abgrenzbar", grundbesitz));
            }

            if (Befreiungen.IstGueltig(z.Gw4BefreiungNichtAbgrenzbarArt))
            {
                befreiuung.Add(new XElement(fach + "Nicht_abgrenzbar",
                    new XElement(fach + "E7440301", z.Gw4BefreiungNichtAbgrenzbarArt)));
            }

            gw4.Add(befreiuung);
        }

        var gesamt = new XElement(fach + "Gesamt");
        if (!string.IsNullOrWhiteSpace(z.Gw4VerguenstigungArt))
            gesamt.Add(new XElement(fach + "E7440401", z.Gw4VerguenstigungArt));
        if (z.Gw4Baudenkmal)
            gesamt.Add(new XElement(fach + "E7421365", "1"));

        if (gesamt.HasElements)
            gw4.Add(new XElement(fach + "Verguenstigung", gesamt));

        if (z.Gw4VerguenstigungTeile.Count > 0)
        {
            var verguenstigung = gw4.Element(fach + "Verguenstigung")
                                 ?? new XElement(fach + "Verguenstigung");
            if (verguenstigung.Parent is null) gw4.Add(verguenstigung);

            foreach (var teil in z.Gw4VerguenstigungTeile)
            {
                var element = new XElement(fach + "Teil");
                if (!string.IsNullOrWhiteSpace(teil.Bezeichnung))
                    element.Add(new XElement(fach + "E7440502", teil.Bezeichnung));
                if (!string.IsNullOrWhiteSpace(teil.Art))
                    element.Add(new XElement(fach + "E7403165", teil.Art));
                if (teil.Flaeche is not null)
                    element.Add(new XElement(fach + "E7403166", ElsterWerte.Ganzzahl(teil.Flaeche.Value)));
                if (element.HasElements) verguenstigung.Add(element);
            }
        }

        return gw4;
    }

    private static XElement BaueVorsatz(GrundsteuerMeldungDto m, BundeslandInfo info, ElsterXmlOptionen opt,
        XNamespace fach, List<string> hinweise)
    {
        var vorsatz = new XElement(fach + "Vorsatz");
        Feld(vorsatz, fach, ElsterFeld.Unterfallart, ElsterFeld.UnterfallartFeststellung, hinweise);
        Feld(vorsatz, fach, ElsterFeld.Vorgang, "01", hinweise);

        var ordnungsnummerArt = info.Ordnungskriterium == Ordnungskriterium.Steuernummer ? "S" : "A";
        var steuernummer = ElsterFormate.NurZiffern(m.Steuernummer);
        var aktenzeichen = ElsterFormate.NurZiffern(m.Aktenzeichen);

        if (ordnungsnummerArt == "S")
        {
            if (ElsterWerte.IstElsterSteuernummer(steuernummer, m.Bundesland))
                Feld(vorsatz, fach, ElsterFeld.Steuernummer, steuernummer, hinweise);
            else
                hinweise.Add($"{info.AnzeigeName} erwartet als Ordnungskriterium die Steuernummer im 13-stelligen " +
                             "ELSTER-Format; die Meldung enthält keine gültige Steuernummer.");
        }
        else
        {
            if (ElsterWerte.IstAktenzeichen(aktenzeichen))
                Feld(vorsatz, fach, ElsterFeld.Aktenzeichen, aktenzeichen, hinweise);
            else
                hinweise.Add($"{info.AnzeigeName} erwartet als Ordnungskriterium das Aktenzeichen " +
                             "(17 Stellen, 5. Stelle 0/4/5); die Meldung enthält keines.");
        }

        var jahr = m.Hauptfeststellungszeitpunkt ?? opt.ZeitraumFallback;
        Feld(vorsatz, fach, ElsterFeld.Zeitraum, jahr.ToString(CultureInfo.InvariantCulture), hinweise);

        // Absender: erste natürliche Person bzw. der erste Eigentümer.
        var absender = m.Eigentuemer.FirstOrDefault();
        if (absender is not null)
        {
            var name = absender.AnzeigeName;
            Feld(vorsatz, fach, ElsterFeld.AbsenderName, name, hinweise, 45);
            Feld(vorsatz, fach, ElsterFeld.AbsenderStrasse,
                string.Join(' ', new[] { absender.Strasse, absender.Hausnummer }
                    .Where(t => !string.IsNullOrWhiteSpace(t))), hinweise, 30);
            Feld(vorsatz, fach, ElsterFeld.AbsenderPostleitzahl, ElsterFormate.NurZiffern(absender.Postleitzahl), hinweise, 5);
            Feld(vorsatz, fach, ElsterFeld.AbsenderOrt, absender.Ort, hinweise, 29);
        }

        Feld(vorsatz, fach, ElsterFeld.Copyright, opt.Copyright, hinweise, 50);
        Feld(vorsatz, fach, ElsterFeld.OrdnungsnummerArt, ordnungsnummerArt, hinweise);
        return vorsatz;
    }

    // =============================================================================================
    //  Hilfsfunktionen
    // =============================================================================================

    /// <summary>Flurstücke der Meldung; Altbestände mit flachen Angaben werden zu einem Flurstück.</summary>
    private static List<FlurstueckDto> FlurstueckeAusMeldung(GrundsteuerMeldungDto m)
    {
        // Reihenfolge bleibt die der Meldung: die Liste kommt bereits nach "Reihenfolge" sortiert
        // aus dem Repository und bestimmt im XML die laufende Nummer des Flurstücks.
        if (m.Flurstuecke.Count > 0) return m.Flurstuecke.ToList();

        if (string.IsNullOrWhiteSpace(m.Gemarkung) && string.IsNullOrWhiteSpace(m.FlurstueckZaehler))
            return new List<FlurstueckDto>();

        return new List<FlurstueckDto>
        {
            new()
            {
                Gemarkung = m.Gemarkung,
                Gemarkungsnummer = m.Gemarkungsnummer,
                Flur = m.Flur,
                Zaehler = m.FlurstueckZaehler,
                Nenner = m.FlurstueckNenner,
                Flaeche = m.Grundstuecksflaeche
            }
        };
    }

    /// <summary>
    /// Grundbuchblatt nach ELSTER-Muster: 1 bis 5 Ziffern, optional ein Buchstabe oder eine Ziffer.
    /// Freitext wie "Blatt 4" wird nicht übernommen - das Schema weist ihn zurück, und ein
    /// abgeschnittenes "Blatt" wäre schlimmer als ein leeres Feld.
    /// </summary>
    private static string? GrundbuchblattGueltig(string? grundbuchblatt, List<string> hinweise)
    {
        if (string.IsNullOrWhiteSpace(grundbuchblatt)) return null;

        var wert = grundbuchblatt.Trim();
        if (Regex.IsMatch(wert, "^[0-9]{1,5}[A-Za-z0-9]?$")) return wert;

        hinweise.Add($"Grundbuchblatt \"{wert}\" entspricht nicht dem ELSTER-Muster (1-5 Ziffern, " +
                     "optional ein Buchstabe) und wurde nicht übernommen.");
        return null;
    }

    /// <summary>
    /// Eigentumsanteil als Bruch. Liegt der Anteil exakt vor (Zähler/Nenner aus einer Schnittstelle),
    /// wird er unverändert übernommen - 1/3 darf nicht als 3333/10000 im XML landen.
    /// </summary>
    private static (int Zaehler, int Nenner) BruchVonEigentuemer(EigentuemerDto eigentuemer) =>
        eigentuemer.AnteilZaehler is > 0 && eigentuemer.AnteilNenner is > 0
            ? (eigentuemer.AnteilZaehler.Value, eigentuemer.AnteilNenner.Value)
            : ElsterWerte.Bruch(eigentuemer.Anteil);

    private static string? GemarkungVon(FlurstueckDto f, GrundsteuerMeldungDto m) =>
        string.IsNullOrWhiteSpace(f.Gemarkung) ? m.Gemarkung : f.Gemarkung;

    /// <summary>
    /// Summe der Flurstücksflächen, gewichtet mit dem Anteil (Rückfall, wenn keine
    /// Grundstücksfläche erfasst ist). ELSTER vergleicht diese Summe mit der Fläche in GW2 -
    /// ohne die Gewichtung entsteht eine Abweichung, die ERiC zurückweist.
    /// </summary>
    private static decimal? Flurstueckssumme(IReadOnlyList<FlurstueckDto> flurstuecke)
    {
        var werte = flurstuecke.Where(f => f.Flaeche is not null)
            .Select(f => f.Flaeche!.Value * AnteilAlsDezimal(f))
            .ToList();
        return werte.Count == 0 ? null : werte.Sum();
    }

    /// <summary>Anteil eines Flurstücks als Bruch - exakt, wenn er als Zähler/Nenner vorliegt.</summary>
    private static (int Zaehler, int Nenner) AnteilVomFlurstueck(FlurstueckDto f) =>
        f.AnteilZaehler is > 0 && f.AnteilNenner is > 0
            ? (f.AnteilZaehler.Value, f.AnteilNenner.Value)
            : ElsterWerte.Bruch(f.Anteil);

    private static decimal AnteilAlsDezimal(FlurstueckDto f)
    {
        var (zaehler, nenner) = AnteilVomFlurstueck(f);
        return nenner == 0 ? 1m : (decimal)zaehler / nenner;
    }

    /// <summary>
    /// Setzt ein Element, sofern ein Wert vorliegt. Leere Angaben werden weggelassen - ein leeres
    /// Element gilt in ELSTER als „Feld befüllt und leer" und führt zu Prüfhinweisen.
    /// </summary>
    private static void Feld(XElement eltern, XNamespace fach, string feldkennung, string? wert,
        List<string> hinweise, int maxLaenge = 0)
    {
        if (string.IsNullOrWhiteSpace(wert)) return;

        var bereinigt = wert.Trim();
        if (maxLaenge > 0 && bereinigt.Length > maxLaenge)
        {
            hinweise.Add($"{feldkennung}: „{bereinigt}\" ist länger als {maxLaenge} Zeichen und wurde gekürzt.");
            bereinigt = bereinigt[..maxLaenge];
        }

        eltern.Add(new XElement(fach + feldkennung, bereinigt));
    }
}
