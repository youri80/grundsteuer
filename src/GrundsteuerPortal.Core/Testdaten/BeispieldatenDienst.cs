using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;

namespace GrundsteuerPortal.Core.Testdaten;

/// <summary>
/// Füllt eine Meldung mit semantisch und syntaktisch passenden Beispieldaten, damit sich der
/// Wizard ohne Handeingaben durchklicken lässt.
///
/// Die Werte stammen aus <see cref="TestdatenFactory"/> - also aus derselben Quelle, die auch die
/// Testdatensätze der Übersicht erzeugt und die gegen die ELSTER-Formate geprüft wird. Dadurch
/// kann das Feature keine ungültigen Nummern erzeugen.
///
/// Abschaltbar über die Umgebungsvariable <c>GRUNDSTEUER_AUTOFILL</c> (false/0 = aus); die
/// Auswertung der Variable passiert in der Komposition (Program.cs).
/// </summary>
public sealed class BeispieldatenDienst
{
    public const string SchalterName = "GRUNDSTEUER_AUTOFILL";

    public BeispieldatenDienst(bool aktiv) => Aktiv = aktiv;

    /// <summary>Ist das Feature aktiv?</summary>
    public bool Aktiv { get; }

    /// <summary>
    /// Füllt die fachlichen Felder der Meldung. Vorhandene Identifikationsangaben
    /// (Finanzamt, Aktenzeichen, Steuernummer) bleiben erhalten; fehlen sie, werden sie ergänzt.
    /// </summary>
    public void Ausfuellen(GrundsteuerMeldungDto ziel)
    {
        if (!Aktiv) return;

        var vorlage = VorlageFuer(ziel);

        ziel.Grundstuecksart = vorlage.Grundstuecksart;
        ziel.Gemarkung = vorlage.Gemarkung;
        ziel.Gemarkungsnummer = vorlage.Gemarkungsnummer;
        ziel.Flur = vorlage.Flur;
        ziel.FlurstueckZaehler = vorlage.FlurstueckZaehler;
        ziel.FlurstueckNenner = vorlage.FlurstueckNenner;
        ziel.Grundbuchblatt = vorlage.Grundbuchblatt;
        ziel.Grundstuecksflaeche = vorlage.Grundstuecksflaeche;
        ziel.Wohnflaeche = vorlage.Wohnflaeche;
        ziel.Nutzflaeche = vorlage.Nutzflaeche;
        ziel.Bodenrichtwert = vorlage.Bodenrichtwert;
        ziel.DurchschnittlicherBodenrichtwert = vorlage.DurchschnittlicherBodenrichtwert;
        ziel.Baujahr = vorlage.Baujahr;
        ziel.Wohnlage = vorlage.Wohnlage;
        ziel.IstDenkmalgeschuetzt = vorlage.IstDenkmalgeschuetzt;
        ziel.IstSozialerWohnungsbau = vorlage.IstSozialerWohnungsbau;

        ziel.Lage.Strasse = vorlage.Lage.Strasse;
        ziel.Lage.Hausnummer = vorlage.Lage.Hausnummer;
        ziel.Lage.HausnummerZusatz = vorlage.Lage.HausnummerZusatz;
        ziel.Lage.Postleitzahl = vorlage.Lage.Postleitzahl;
        ziel.Lage.Ort = vorlage.Lage.Ort;

        ziel.Flurstuecke = vorlage.Flurstuecke;
        ziel.Eigentuemer = vorlage.Eigentuemer;

        // Der Betrieb erklärt ausschließlich für juristische Personen: Firmenname in Zeile 1,
        // keine IdNr (die wird für juristische Personen nicht übermittelt).
        for (var i = 0; i < ziel.Eigentuemer.Count; i++)
        {
            var eigentuemer = ziel.Eigentuemer[i];
            eigentuemer.Art = EigentuemerArt.JuristischePerson;
            eigentuemer.Anrede = Anrede.Firma;
            eigentuemer.Vorname = null;
            eigentuemer.Name = ziel.Eigentuemer.Count == 1
                ? "Beispiel Grundbesitz GmbH"
                : $"Beispiel Grundbesitz {i + 1} GmbH";
            eigentuemer.IdNummer = null;
            eigentuemer.WirtschaftsIdNr = $"DE12345678{i % 10}";
        }

        ziel.Zusatzangaben = vorlage.Zusatzangaben;

        // Identifikation nur ergänzen, nichts Überschriebenes verlieren.
        if (string.IsNullOrWhiteSpace(ziel.Bundesfinanzamtsnummer))
            ziel.Bundesfinanzamtsnummer = vorlage.Bundesfinanzamtsnummer;
        if (string.IsNullOrWhiteSpace(ziel.FinanzamtName))
            ziel.FinanzamtName = vorlage.FinanzamtName;

        var gleichesLand = ziel.Bundesland == vorlage.Bundesland;
        if (string.IsNullOrWhiteSpace(ziel.Aktenzeichen) && string.IsNullOrWhiteSpace(ziel.Steuernummer))
        {
            if (gleichesLand)
            {
                ziel.Aktenzeichen = vorlage.Aktenzeichen;
                ziel.Steuernummer = vorlage.Steuernummer;
            }
            else if (ziel.BundeslandInfo.Ordnungskriterium == Ordnungskriterium.Steuernummer)
            {
                ziel.Steuernummer = TestdatenFactory.Steuernummer(
                    ziel.Bundesland, ziel.Bundesfinanzamtsnummer![..2], "001", "0001");
            }
            else
            {
                ziel.Aktenzeichen = TestdatenFactory.Aktenzeichen(
                    ziel.Bundesland, ziel.Bundesfinanzamtsnummer![..2]);
            }
        }
    }

    /// <summary>
    /// Vorlage mit demselben Bundesland, sonst dieselbe Datenart (Modell). So bekommen auch
    /// Länder ohne eigenen Testdatensatz stimmige Werte.
    /// </summary>
    private static GrundsteuerMeldungDto VorlageFuer(GrundsteuerMeldungDto ziel)
    {
        var alle = TestdatenFactory.Alle().Select(t => t.Meldung).ToList();

        return alle.FirstOrDefault(m => m.Bundesland == ziel.Bundesland)
               ?? alle.FirstOrDefault(m => m.BundeslandInfo.Datenart == ziel.BundeslandInfo.Datenart)
               ?? alle.First();
    }
}
