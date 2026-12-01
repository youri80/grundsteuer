using System.Globalization;
using System.Xml.Linq;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Validation;

namespace GrundsteuerPortal.Core.Elster;

/// <summary>
/// Land- und Forstwirtschaft (Grundsteuer A): Anlage GW3 mit den Flurstücken und ihren Nutzungen,
/// Anlage GW3A mit Flächenausstattung und Tierbestand.
///
/// Flächen stehen bei ELSTER in der Notation „ha/a/m²". Das ist keine eigene Einheit, sondern eine
/// Ziffernfolge: 1 ha 23 a 45 m² = 12345. Weil m² die kleinste Einheit ist, entspricht der Wert
/// numerisch genau den Quadratmetern - die Umrechnung ist deshalb eine reine Ganzzahl.
/// </summary>
public static partial class GrundsteuerXmlBuilder
{
    private static XElement BaueGw3(GrundsteuerMeldungDto m, BundeslandInfo info, XNamespace fach,
        List<string> hinweise)
    {
        var gw3 = new XElement(fach + "GW3");
        var grundsteuerwert = new XElement(fach + "Ang_Grundsteuerwert");

        // ---- Gemeinde ---------------------------------------------------------------------------
        var gemeinde = new XElement(fach + "Ang_Gemeinde");
        Feld(gemeinde, fach, ElsterFeld.LufBundesland, ElsterWerte.BundeslandKuerzel(m.Bundesland), hinweise);
        Feld(gemeinde, fach, ElsterFeld.LufGemeinde, m.Lage.Ort, hinweise, 999);

        if (!gemeinde.HasElements)
            hinweise.Add("Anlage GW3: Ohne Gemeinde (Ort des Betriebs) ist der Betrieb nicht zuordenbar.");
        else
            grundsteuerwert.Add(gemeinde);

        // ---- Flurstücke mit Nutzungen -----------------------------------------------------------
        var flurstuecke = FlurstueckeAusMeldung(m);
        if (flurstuecke.Count == 0)
        {
            hinweise.Add("Anlage GW3: Es ist kein Flurstück des Betriebs erfasst.");
        }
        else
        {
            var liste = new XElement(fach + "Ang_Flurstuecke");
            var nummer = 0;

            foreach (var f in flurstuecke)
            {
                nummer++;
                var eintrag = new XElement(fach + "Flurstueck");
                Feld(eintrag, fach, ElsterFeld.LufFlurstueckNr,
                    nummer.ToString(CultureInfo.InvariantCulture), hinweise);
                Feld(eintrag, fach, ElsterFeld.LufGemarkung, GemarkungVon(f, m), hinweise, 999);
                Feld(eintrag, fach, ElsterFeld.LufGemarkungsnummer,
                    ElsterFormate.NurZiffern(f.Gemarkungsnummer), hinweise, 999);
                // Bayern und Hamburg führen im GW3 keine Flur (E7402112 fehlt in ihren Schemata).
                if (info.Datenart is not ("GrundsteuerBY" or "GrundsteuerHH"))
                    Feld(eintrag, fach, ElsterFeld.LufFlur, ElsterFormate.NurZiffern(f.Flur), hinweise, 5);
                Feld(eintrag, fach, ElsterFeld.LufZaehler, ElsterFormate.NurZiffern(f.Zaehler), hinweise, 5);
                Feld(eintrag, fach, ElsterFeld.LufNenner, ElsterFormate.NurZiffern(f.Nenner), hinweise, 4);
                Feld(eintrag, fach, ElsterFeld.LufAmtlicheFlaeche, HektarArQuadratmeter(f.Flaeche), hinweise);

                if (f.Nutzungen.Count == 0)
                    hinweise.Add($"Anlage GW3: Flurstück {f.Zaehler ?? nummer.ToString(CultureInfo.InvariantCulture)} " +
                                 "hat keine Nutzung - ELSTER erwartet mindestens eine je Flurstück.");

                foreach (var nutzung in f.Nutzungen)
                {
                    var e = new XElement(fach + "Nutzung");
                    Feld(e, fach, ElsterFeld.LufNutzungArt,
                        ((int)nutzung.Art).ToString(CultureInfo.InvariantCulture), hinweise);
                    Feld(e, fach, ElsterFeld.LufNutzungFlaeche, HektarArQuadratmeter(nutzung.FlaecheM2), hinweise);

                    if (nutzung.Ertragsmesszahl is > 0 && nutzung.Art == NutzungsartLuF.Landwirtschaft)
                        Feld(e, fach, ElsterFeld.LufErtragsmesszahl,
                            nutzung.Ertragsmesszahl.Value.ToString(CultureInfo.InvariantCulture), hinweise);

                    Feld(e, fach, ElsterFeld.LufBruttogrundflaeche,
                        HektarArQuadratmeter(nutzung.BruttogrundflaecheM2), hinweise);

                    if (nutzung.DurchflussmengeLProSekunde is > 0 && nutzung.Art == NutzungsartLuF.WasserflaecheFliessend)
                        Feld(e, fach, ElsterFeld.LufDurchflussmenge,
                            ElsterWerte.Ganzzahl(nutzung.DurchflussmengeLProSekunde.Value), hinweise);

                    eintrag.Add(e);
                }

                liste.Add(eintrag);
            }

            grundsteuerwert.Add(liste);
        }

        // Befreiung der Anlage GW3 (E7431362) - steht vor Ang_Grundsteuerwert.
        if (BefreiungenGw3.IstGueltig(m.Zusatzangaben.BefreiungArtGw3))
        {
            gw3.Add(new XElement(fach + "Ang_Befreiung",
                new XElement(fach + "Gesamt",
                    new XElement(fach + "E7431362", m.Zusatzangaben.BefreiungArtGw3))));
        }

        gw3.Add(grundsteuerwert);
        return gw3;
    }

    /// <summary>
    /// Anlage GW3A: Flächenausstattung (Eigentum, Pacht) und Tierbestand. Die Tierarten werden in
    /// der Reihenfolge des Schemas ausgegeben - innerhalb eines Blocks ist sie nicht numerisch
    /// (E7402250 steht zwischen E7402224 und E7402225), deshalb steht sie hier als feste Liste.
    /// </summary>
    private static XElement BaueGw3A(GrundsteuerMeldungDto m, XNamespace fach, List<string> hinweise)
    {
        var gw3a = new XElement(fach + "GW3A");
        var landwirtschaft = m.Landwirtschaft ?? new LandwirtschaftDto();

        // ---- Flächen ----------------------------------------------------------------------------
        var flaechen = new XElement(fach + "Landw_Nutzung");
        Feld(flaechen, fach, ElsterFeld.LufEigentumsflaeche,
            HektarArQuadratmeter(landwirtschaft.EigentumsflaecheM2), hinweise);
        Feld(flaechen, fach, ElsterFeld.LufVerpachtet,
            HektarArQuadratmeter(landwirtschaft.VerpachteteFlaecheM2), hinweise);
        Feld(flaechen, fach, ElsterFeld.LufZugepachtet,
            HektarArQuadratmeter(landwirtschaft.ZugepachteteFlaecheM2), hinweise);

        var selbst = landwirtschaft.SelbstbewirtschaftetM2;
        if (selbst is > 0)
            Feld(flaechen, fach, ElsterFeld.LufSelbstbewirtschaftet, HektarArQuadratmeter(selbst), hinweise);

        if (flaechen.HasElements) gw3a.Add(flaechen);
        else hinweise.Add("Anlage GW3A: Ohne Flächenausstattung bleibt der Betrieb unvollständig erklärt.");

        // ---- Tierbestand --------------------------------------------------------------------------
        var bestand = landwirtschaft.Tierbestand.Where(t => t.Anzahl > 0).ToList();
        if (bestand.Count > 0)
        {
            var nachFeld = bestand
                .GroupBy(t => t.Art)
                .ToDictionary(g => g.Key, g => g.Sum(t => t.Anzahl));

            var durchschnitt = new XElement(fach + "Tierarten_Durchschnitt");
            var erzeugung = new XElement(fach + "Tierarten_Erzeugung");
            var zukauf = new XElement(fach + "Zukauf");

            foreach (var (art, feld) in ElsterLandwirtschaft.TierartenInSchemafolge)
            {
                if (!nachFeld.TryGetValue(art, out var anzahl) || anzahl <= 0) continue;

                var ziel = art.Block() switch
                {
                    Tierbestandsblock.Erzeugung => erzeugung,
                    Tierbestandsblock.Zukauf => zukauf,
                    _ => durchschnitt
                };

                Feld(ziel, fach, feld, anzahl.ToString(CultureInfo.InvariantCulture), hinweise);
            }

            if (durchschnitt.HasElements) gw3a.Add(durchschnitt);
            if (erzeugung.HasElements) gw3a.Add(erzeugung);
            if (zukauf.HasElements) gw3a.Add(zukauf);
        }

        return gw3a;
    }

    /// <summary>
    /// Fläche in der ELSTER-Notation ha/a/m². Numerisch identisch mit der Quadratmeterzahl
    /// (1 ha = 10000, 1 a = 100, 1 m² = 1) - deshalb genügt eine gerundete Ganzzahl.
    /// </summary>
    private static string? HektarArQuadratmeter(decimal? quadratmeter) =>
        quadratmeter is null ? null : ElsterWerte.Ganzzahl(quadratmeter.Value);
}
