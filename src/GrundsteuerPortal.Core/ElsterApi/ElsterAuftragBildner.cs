using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;

namespace GrundsteuerPortal.Core.ElsterApi;

/// <summary>
/// Baut den ELSTER-Auftrag (JSON-Vertrag v1) aus einer Meldung.
///
/// Das ist die Portalseite des Vertrags: fachliche Begriffe, keine Feldkennungen, keine Schemata.
/// Was hier nicht steht, weiß das Portal über ELSTER nicht - und muss es auch nicht.
///
/// Der Bruch-Umrechner steht bewusst hier und nicht in <c>Core.Elster</c>: dieses Paket wandert in
/// die API, der Auftragsbildner bleibt im Portal. Zwei Implementierungen derselben 15 Zeilen sind
/// billiger als eine Abhängigkeit, die den Umzug blockiert.
/// </summary>
public static class ElsterAuftragBildner
{
    public static ElsterAuftrag Bilde(GrundsteuerMeldungDto meldung)
    {
        ArgumentNullException.ThrowIfNull(meldung);

        var info = meldung.BundeslandInfo;
        var verwendetSteuernummer = info.Ordnungskriterium == Ordnungskriterium.Steuernummer;

        return new ElsterAuftrag
        {
            SchemaVersion = "1.0",
            ClientReferenz = meldung.Id,
            Testmerker = null,
            Erklaerung = new ErklaerungAuftrag
            {
                Bundesland = meldung.Bundesland.KurzName(),
                // Bleibt leer: den Grund der Feststellung leitet die API aus der Erklärungsart ab.
                GrundDerFeststellung = null,
                Zeitraum = meldung.Hauptfeststellungszeitpunkt,
                Ordnungsbegriff = new OrdnungsbegriffAuftrag
                {
                    Art = verwendetSteuernummer ? "S" : "A",
                    Wert = NurZiffern(verwendetSteuernummer ? meldung.Steuernummer : meldung.Aktenzeichen)
                },
                Finanzamt = new FinanzamtAuftrag
                {
                    Bundesfinanzamtsnummer = meldung.Bundesfinanzamtsnummer,
                    Name = meldung.FinanzamtName
                }
            },
            Grundstueck = new GrundstueckAuftrag
            {
                Art = meldung.Grundstuecksart.ToString(),
                Lage = new AdresseAuftrag
                {
                    Strasse = meldung.Lage.Strasse,
                    Hausnummer = meldung.Lage.Hausnummer,
                    HausnummerZusatz = meldung.Lage.HausnummerZusatz,
                    Postleitzahl = meldung.Lage.Postleitzahl,
                    Ort = meldung.Lage.Ort
                },
                Gemarkung = meldung.Gemarkung,
                Flur = meldung.Flur,
                Grundbuchblatt = meldung.Grundbuchblatt,
                Flurstuecke = FlurstueckeAus(meldung),
                GrundstuecksflaecheM2 = meldung.Grundstuecksflaeche
            },
            Gebaeude = new GebaeudeAuftrag
            {
                WohnflaecheM2 = meldung.Wohnflaeche,
                NutzflaecheM2 = meldung.Nutzflaeche,
                Baujahr = meldung.Baujahr,
                Bodenrichtwert = meldung.Bodenrichtwert,
                DurchschnittlicherBodenrichtwert = meldung.DurchschnittlicherBodenrichtwert,
                Wohnlage = meldung.Wohnlage?.ToString(),
                IstDenkmalgeschuetzt = meldung.IstDenkmalgeschuetzt,
                IstSozialerWohnungsbau = meldung.IstSozialerWohnungsbau
            },
            Eigentuemer = meldung.Eigentuemer.Select(e => new EigentuemerAuftrag
            {
                Art = e.Art.ToString(),
                Anrede = e.Anrede.ToString(),
                Vorname = e.Vorname,
                Name = e.Name,
                Geburtsdatum = e.Geburtsdatum is { } geburt ? DateOnly.FromDateTime(geburt) : null,
                IdNr = UebermittelbareIdNr(e.IdNummer),
                Steuernummer = NurZiffernOderNull(e.Steuernummer),
                Anschrift = new AdresseAuftrag
                {
                    Strasse = e.Strasse,
                    Hausnummer = e.Hausnummer,
                    HausnummerZusatz = e.HausnummerZusatz,
                    Postleitzahl = e.Postleitzahl,
                    Ort = e.Ort
                },
                Anteil = Bruch(e)
            }).ToList(),
            Landwirtschaft = LandwirtschaftAus(meldung),
            Empfangsbevollmaechtigter = EmpfangsbevollmaechtigterAus(meldung),
            // Das Zertifikat wird erst beim Absenden ergänzt - es gehört nicht in eine Vorschau.
            Zertifikat = null
        };
    }

    /// <summary>Empfangsbevollmächtigter im Auftrag – null, wenn keiner gewählt ist.</summary>
    private static BevollmaechtigterAuftrag? EmpfangsbevollmaechtigterAus(GrundsteuerMeldungDto meldung)
    {
        var e = meldung.Empfangsbevollmaechtigter;
        if (!e.Vorhanden) return null;

        return new BevollmaechtigterAuftrag
        {
            Anrede = e.Anrede.ToString(),
            Titel = e.Titel,
            Vorname = e.Vorname,
            Name = e.Name ?? string.Empty,
            Anschrift = new AdresseAuftrag
            {
                Strasse = e.Strasse,
                Hausnummer = e.Hausnummer,
                HausnummerZusatz = e.HausnummerZusatz,
                Postleitzahl = e.Postleitzahl,
                Ort = e.Ort
            },
            Postfach = e.Postfach,
            ImAusland = e.ImAusland,
            AuslandsPostleitzahl = e.AuslandsPostleitzahl,
            Land = e.Land,
            Telefon = e.Telefon,
            IstBruchteilsgemeinschaft = e.IstBruchteilsgemeinschaft
        };
    }

    /// <summary>Betriebsdaten nur bei Grundsteuer A - sonst bleibt der Block leer.</summary>
    private static LandwirtschaftAuftrag? LandwirtschaftAus(GrundsteuerMeldungDto meldung)
    {
        if (meldung.Grundstuecksart != Grundstuecksart.LandForstwirtschaft) return null;

        var luf = meldung.Landwirtschaft;
        return new LandwirtschaftAuftrag
        {
            EigentumsflaecheM2 = luf?.EigentumsflaecheM2,
            VerpachteteFlaecheM2 = luf?.VerpachteteFlaecheM2,
            ZugepachteteFlaecheM2 = luf?.ZugepachteteFlaecheM2,
            Tierbestand = (luf?.Tierbestand ?? new List<TierbestandDto>())
                .Where(t => t.Anzahl > 0)
                .Select(t => new TierbestandAuftrag { Art = t.Art.ToString(), Anzahl = t.Anzahl })
                .ToList()
        };
    }

    private static List<FlurstueckAuftrag> FlurstueckeAus(GrundsteuerMeldungDto meldung)
    {
        if (meldung.Flurstuecke.Count > 0)
        {
            return meldung.Flurstuecke.Select(f => new FlurstueckAuftrag
            {
                Gemarkung = string.IsNullOrWhiteSpace(f.Gemarkung) ? meldung.Gemarkung : f.Gemarkung,
                Flur = f.Flur,
                Zaehler = f.Zaehler,
                Nenner = f.Nenner,
                FlaecheM2 = f.Flaeche,
                Anteil = f.AnteilZaehler is > 0 && f.AnteilNenner is > 0
                    ? new BruchAuftrag { Zaehler = f.AnteilZaehler.Value, Nenner = f.AnteilNenner.Value }
                    : BruchAus(f.Anteil),
                Nutzungen = f.Nutzungen.Select(n => new NutzungAuftrag
                {
                    Art = n.Art.ToString(),
                    FlaecheM2 = n.FlaecheM2,
                    Ertragsmesszahl = n.Ertragsmesszahl,
                    BruttogrundflaecheM2 = n.BruttogrundflaecheM2,
                    DurchflussmengeLProSekunde = n.DurchflussmengeLProSekunde
                }).ToList()
            }).ToList();
        }

        if (string.IsNullOrWhiteSpace(meldung.Gemarkung) && string.IsNullOrWhiteSpace(meldung.FlurstueckZaehler))
            return new List<FlurstueckAuftrag>();

        return new List<FlurstueckAuftrag>
        {
            new()
            {
                Gemarkung = meldung.Gemarkung,
                Flur = meldung.Flur,
                Zaehler = meldung.FlurstueckZaehler,
                Nenner = meldung.FlurstueckNenner,
                FlaecheM2 = meldung.Grundstuecksflaeche
            }
        };
    }

    /// <summary>Ein exakt vorliegender Bruch hat Vorrang; sonst wird der Dezimalanteil umgerechnet.</summary>
    private static BruchAuftrag Bruch(EigentuemerDto eigentuemer)
    {
        if (eigentuemer.AnteilZaehler is > 0 && eigentuemer.AnteilNenner is > 0)
            return new BruchAuftrag { Zaehler = eigentuemer.AnteilZaehler.Value, Nenner = eigentuemer.AnteilNenner.Value };

        return BruchAus(eigentuemer.Anteil);
    }

    /// <summary>Dezimalanteil als gekürzter Bruch, ohne Rundung: 0,5 → 1/2, 0,3333 → 3333/10000.</summary>
    private static BruchAuftrag BruchAus(decimal anteil)
    {
        if (anteil <= 0m) return new BruchAuftrag { Zaehler = 0, Nenner = 1 };

        var zaehler = (int)(decimal.Round(anteil, 6) * 1_000_000m);
        var nenner = 1_000_000;
        var teiler = Ggt(zaehler, nenner);
        return new BruchAuftrag { Zaehler = zaehler / teiler, Nenner = nenner / teiler };
    }

    private static int Ggt(int a, int b)
    {
        while (b != 0) (a, b) = (b, a % b);
        return a == 0 ? 1 : a;
    }

    /// <summary>
    /// Nur echte Identifikationsnummern weitergeben. In der Datenbank steht nach dem Speichern nur
    /// ein Platzhalter („…471") - der darf nie in einem Auftrag landen.
    /// </summary>
    private static string? UebermittelbareIdNr(string? idNr)
    {
        if (string.IsNullOrWhiteSpace(idNr) || idNr.StartsWith('…')) return null;

        var ziffern = NurZiffern(idNr);
        return ziffern.Length == 11 ? ziffern : null;
    }

    private static string NurZiffern(string? eingabe) =>
        new((eingabe ?? string.Empty).Where(char.IsDigit).ToArray());

    private static string? NurZiffernOderNull(string? eingabe)
    {
        var ziffern = NurZiffern(eingabe);
        return ziffern.Length == 0 ? null : ziffern;
    }
}
