using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.ElsterApi;

namespace GrundsteuerPortal.Elster.Api.Mapping;

/// <summary>
/// Übersetzt den ELSTER-Auftrag (JSON-Vertrag v1) in das Meldungsmodell, das der XML-Builder kennt.
///
/// Diese Datei ist bewusst die einzige Stelle mit dieser Abbildung: solange der Builder noch im
/// Core liegt und <c>GrundsteuerMeldungDto</c> erwartet, ist sie der Übergang. Nach Schritt 1 der
/// Migration arbeitet der Builder direkt auf dem Auftrag, und der Mapper entfällt.
/// </summary>
public static class ElsterAuftragMapper
{
    /// <summary>Bundesland aus dem Kurzzeichen (ELSTER: BW, BY, BE, …).</summary>
    public static Bundesland? BundeslandAusKuerzel(string? kuerzel)
    {
        if (string.IsNullOrWhiteSpace(kuerzel)) return null;

        foreach (var land in Enum.GetValues<Bundesland>())
        {
            if (string.Equals(land.KurzName(), kuerzel.Trim(), StringComparison.OrdinalIgnoreCase))
                return land;
        }

        return null;
    }

    public static GrundsteuerMeldungDto ZuMeldung(ElsterAuftrag auftrag, Bundesland land)
    {
        var dto = new GrundsteuerMeldungDto
        {
            Id = auftrag.ClientReferenz,
            Bundesland = land,
            Hauptfeststellungszeitpunkt = auftrag.Erklaerung.Zeitraum,
            Bundesfinanzamtsnummer = auftrag.Erklaerung.Finanzamt?.Bundesfinanzamtsnummer,
            FinanzamtName = auftrag.Erklaerung.Finanzamt?.Name,
            Gemarkung = auftrag.Grundstueck.Gemarkung,
            Flur = auftrag.Grundstueck.Flur,
            Grundbuchblatt = auftrag.Grundstueck.Grundbuchblatt,
            Grundstuecksflaeche = auftrag.Grundstueck.GrundstuecksflaecheM2,
            Grundstuecksart = GrundstuecksartAusName(auftrag.Grundstueck.Art),
            Lage = new AdresseDto
            {
                Strasse = auftrag.Grundstueck.Lage.Strasse ?? string.Empty,
                Hausnummer = auftrag.Grundstueck.Lage.Hausnummer ?? string.Empty,
                HausnummerZusatz = auftrag.Grundstueck.Lage.HausnummerZusatz,
                Postleitzahl = auftrag.Grundstueck.Lage.Postleitzahl ?? string.Empty,
                Ort = auftrag.Grundstueck.Lage.Ort ?? string.Empty
            }
        };

        // Ordnungskriterium: die Art kommt mit, der Wert ist Aktenzeichen oder Steuernummer.
        if (string.Equals(auftrag.Erklaerung.Ordnungsbegriff.Art, "S", StringComparison.OrdinalIgnoreCase))
            dto.Steuernummer = auftrag.Erklaerung.Ordnungsbegriff.Wert;
        else
            dto.Aktenzeichen = auftrag.Erklaerung.Ordnungsbegriff.Wert;

        if (auftrag.Gebaeude is { } gebaeude)
        {
            dto.Wohnflaeche = gebaeude.WohnflaecheM2;
            dto.Nutzflaeche = gebaeude.NutzflaecheM2;
            dto.Baujahr = gebaeude.Baujahr;
            dto.Bodenrichtwert = gebaeude.Bodenrichtwert;
            dto.DurchschnittlicherBodenrichtwert = gebaeude.DurchschnittlicherBodenrichtwert;
            dto.Wohnlage = gebaeude.Wohnlage?.Equals("Gut", StringComparison.OrdinalIgnoreCase) == true
                ? Wohnlage.Gut
                : gebaeude.Wohnlage is null ? null : Wohnlage.Normal;
            dto.IstDenkmalgeschuetzt = gebaeude.IstDenkmalgeschuetzt;
            dto.IstSozialerWohnungsbau = gebaeude.IstSozialerWohnungsbau;
        }

        foreach (var f in auftrag.Grundstueck.Flurstuecke)
        {
            dto.Flurstuecke.Add(new FlurstueckDto
            {
                Gemarkung = f.Gemarkung ?? auftrag.Grundstueck.Gemarkung,
                Flur = f.Flur,
                Zaehler = f.Zaehler,
                Nenner = f.Nenner,
                Flaeche = f.FlaecheM2,
                AnteilZaehler = f.Anteil.Zaehler,
                AnteilNenner = f.Anteil.Nenner,
                Anteil = f.Anteil.Nenner == 0 ? 1m : (decimal)f.Anteil.Zaehler / f.Anteil.Nenner,
                Nutzungen = f.Nutzungen.Select(n => new NutzungDto
                {
                    Art = NutzungsartAusName(n.Art),
                    FlaecheM2 = n.FlaecheM2,
                    Ertragsmesszahl = n.Ertragsmesszahl,
                    BruttogrundflaecheM2 = n.BruttogrundflaecheM2,
                    DurchflussmengeLProSekunde = n.DurchflussmengeLProSekunde
                }).ToList()
            });
        }

        if (auftrag.Landwirtschaft is { } luf)
        {
            dto.Landwirtschaft = new LandwirtschaftDto
            {
                EigentumsflaecheM2 = luf.EigentumsflaecheM2,
                VerpachteteFlaecheM2 = luf.VerpachteteFlaecheM2,
                ZugepachteteFlaecheM2 = luf.ZugepachteteFlaecheM2,
                Tierbestand = luf.Tierbestand
                    .Select(t => new TierbestandDto { Art = TierartAusName(t.Art), Anzahl = t.Anzahl })
                    .ToList()
            };
        }

        foreach (var e in auftrag.Eigentuemer)
        {
            dto.Eigentuemer.Add(new EigentuemerDto
            {
                Art = EigentuemerArtAusName(e.Art),
                Anrede = AnredeAusName(e.Anrede),
                Vorname = e.Vorname,
                Name = e.Name,
                IdNummer = e.IdNr,
                Steuernummer = e.Steuernummer,
                Strasse = e.Anschrift.Strasse ?? string.Empty,
                Hausnummer = e.Anschrift.Hausnummer ?? string.Empty,
                HausnummerZusatz = e.Anschrift.HausnummerZusatz,
                Postleitzahl = e.Anschrift.Postleitzahl ?? string.Empty,
                Ort = e.Anschrift.Ort ?? string.Empty,
                Geburtsdatum = e.Geburtsdatum?.ToDateTime(TimeOnly.MinValue),
                // Exakter Bruch: der Builder schreibt ihn unverändert ins XML.
                AnteilZaehler = e.Anteil.Zaehler,
                AnteilNenner = e.Anteil.Nenner,
                Anteil = e.Anteil.Nenner == 0 ? 1m : (decimal)e.Anteil.Zaehler / e.Anteil.Nenner
            });
        }

        if (auftrag.Empfangsbevollmaechtigter is { } bevollmaechtigter)
        {
            var anrede = AnredeAusName(bevollmaechtigter.Anrede);
            dto.Empfangsbevollmaechtigter = new EmpfangsbevollmaechtigterDto
            {
                Vorhanden = true,
                // Die Zeilenlogik (Firma in Zeile 1) hängt an der Art, nicht an der Anrede.
                Art = anrede == Anrede.Firma ? EigentuemerArt.JuristischePerson : EigentuemerArt.NatuerlichePerson,
                Anrede = anrede,
                Titel = bevollmaechtigter.Titel,
                Vorname = bevollmaechtigter.Vorname,
                Name = bevollmaechtigter.Name,
                Strasse = bevollmaechtigter.Anschrift.Strasse,
                Hausnummer = bevollmaechtigter.Anschrift.Hausnummer,
                HausnummerZusatz = bevollmaechtigter.Anschrift.HausnummerZusatz,
                Postleitzahl = bevollmaechtigter.Anschrift.Postleitzahl,
                Ort = bevollmaechtigter.Anschrift.Ort,
                Postfach = bevollmaechtigter.Postfach,
                ImAusland = bevollmaechtigter.ImAusland,
                AuslandsPostleitzahl = bevollmaechtigter.AuslandsPostleitzahl,
                Land = bevollmaechtigter.Land,
                Telefon = bevollmaechtigter.Telefon,
                IstBruchteilsgemeinschaft = bevollmaechtigter.IstBruchteilsgemeinschaft
            };
        }

        return dto;
    }

    public static Grundstuecksart GrundstuecksartAusName(string? name) =>
        Enum.TryParse<Grundstuecksart>(name, ignoreCase: true, out var art) ? art : Grundstuecksart.Einfamilienhaus;

    public static EigentuemerArt EigentuemerArtAusName(string? name) =>
        Enum.TryParse<EigentuemerArt>(name, ignoreCase: true, out var art) ? art : EigentuemerArt.NatuerlichePerson;

    public static NutzungsartLuF NutzungsartAusName(string? name) =>
        Enum.TryParse<NutzungsartLuF>(name, ignoreCase: true, out var art) ? art : NutzungsartLuF.Landwirtschaft;

    public static TierartLuF TierartAusName(string? name) =>
        Enum.TryParse<TierartLuF>(name, ignoreCase: true, out var art) ? art : TierartLuF.Kuehe;

    public static Anrede AnredeAusName(string? name) =>
        Enum.TryParse<Anrede>(name, ignoreCase: true, out var anrede) ? anrede : Anrede.Keine;
}
