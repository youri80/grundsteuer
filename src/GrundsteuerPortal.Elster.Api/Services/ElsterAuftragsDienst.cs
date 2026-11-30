using System.Numerics;
using System.Security.Cryptography.X509Certificates;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Elster;
using GrundsteuerPortal.Core.ElsterApi;
using GrundsteuerPortal.Elster.Api.Mapping;

namespace GrundsteuerPortal.Elster.Api.Services;

/// <summary>
/// Fachliche Bearbeitung eines ELSTER-Auftrags: prüfen, XML erzeugen, gegen das amtliche Schema
/// validieren - und (sobald ERiC eingebunden ist) übermitteln.
///
/// Der Dienst enthält bewusst keine HTTP-Belange; die Endpunkte übersetzen nur Status und Rumpf.
/// </summary>
public sealed class ElsterAuftragsDienst
{
    /// <summary>Vertragsversion, die diese API versteht.</summary>
    public const string Vertragsversion = "1.0";

    private readonly ElsterSchemaPruefer _schema;
    private readonly VorgangsAblage _ablage;
    private readonly IConfiguration _konfiguration;
    private readonly ILogger<ElsterAuftragsDienst> _logger;

    public ElsterAuftragsDienst(ElsterSchemaPruefer schema, VorgangsAblage ablage,
        IConfiguration konfiguration, ILogger<ElsterAuftragsDienst> logger)
    {
        _schema = schema;
        _ablage = ablage;
        _konfiguration = konfiguration;
        _logger = logger;
    }

    /// <summary>Trockenlauf: prüfen und bauen, aber nicht an ELSTER senden (Vorgabe: an).</summary>
    private bool Trockenlauf => _konfiguration.GetValue("Elster:Trockenlauf", true);

    /// <summary>Ist die ERiC-Anbindung aktiv? Ohne ERiC wird nie ein Echtfall gesendet.</summary>
    private bool EricAktiv => _konfiguration.GetValue("Elster:EricAktiv", false);

    // ---------------------------------------------------------------------------------------------
    //  Prüfen (kein Versand)
    // ---------------------------------------------------------------------------------------------

    public (int Status, ElsterAntwort Antwort) Pruefen(ElsterAuftrag auftrag)
    {
        var antwort = new ElsterAntwort { ClientReferenz = auftrag.ClientReferenz };

        var (land, fehler) = PruefeAuftrag(auftrag);
        if (land is null || fehler.Count > 0)
        {
            antwort.Fehler = fehler;
            antwort.Code = fehler.Count > 0 ? "AUFTRAG_UNGUELTIG" : "BUNDESLAND_UNBEKANNT";
            antwort.Status = "Fehlgeschlagen";
            return (422, antwort);
        }

        var (xml, datenArt, hinweise, schemaFehler) = ErzeugeXml(auftrag, land);
        antwort.DatenArt = datenArt;
        antwort.Hinweise = hinweise;
        antwort.Fehler = schemaFehler;
        antwort.Xml = xml;

        if (schemaFehler.Count > 0)
        {
            antwort.Code = "SCHEMA_VERLETZT";
            antwort.Status = "Fehlgeschlagen";
            return (422, antwort);
        }

        antwort.Status = "Geprueft";
        return (200, antwort);
    }

    // ---------------------------------------------------------------------------------------------
    //  Übermitteln
    // ---------------------------------------------------------------------------------------------

    public (int Status, ElsterAntwort Antwort) Uebermitteln(ElsterAuftrag auftrag, string? idempotenzSchluessel)
    {
        // Wiederholter Aufruf mit demselben Schlüssel: die erste Antwort zurückgeben, nichts erneut senden.
        if (!string.IsNullOrWhiteSpace(idempotenzSchluessel)
            && _ablage.VersuchMitSchluessel(idempotenzSchluessel, auftrag.ClientReferenz) is { } vorhanden)
            return (200, vorhanden);

        var antwort = new ElsterAntwort { ClientReferenz = auftrag.ClientReferenz };

        var (land, fehler) = PruefeAuftrag(auftrag);
        if (land is null || fehler.Count > 0)
        {
            antwort.Fehler = fehler;
            antwort.Code = "AUFTRAG_UNGUELTIG";
            antwort.Status = "Fehlgeschlagen";
            return (422, antwort);
        }

        var (xml, datenArt, hinweise, schemaFehler) = ErzeugeXml(auftrag, land);
        antwort.DatenArt = datenArt;
        antwort.Hinweise = hinweise;
        antwort.Fehler = schemaFehler;

        if (schemaFehler.Count > 0)
        {
            antwort.Code = "SCHEMA_VERLETZT";
            antwort.Status = "Fehlgeschlagen";
            return (422, antwort);
        }

        // Zertifikat bleibt in der Anwendung und kommt je Aufruf mit - hier nur prüfen, nicht ablegen.
        var zertifikatFehler = PruefeZertifikat(auftrag.Zertifikat, hinweise);
        if (zertifikatFehler is not null)
        {
            antwort.Fehler.Add(zertifikatFehler);
            antwort.Code = "ZERTIFIKAT_UNGUELTIG";
            antwort.Status = "Fehlgeschlagen";
            return (400, antwort);
        }

        if (!EricAktiv)
        {
            // Ohne ERiC gibt es keine Quittung. Statt eine zu erfinden: Vorgang anlegen, als
            // angenommen kennzeichnen und offen sagen, dass nichts das Haus verlassen hat.
            var vorgang = _ablage.Anlegen(auftrag.ClientReferenz, datenArt, xml);
            antwort.VorgangsId = vorgang;
            antwort.Status = "Angenommen";
            antwort.Hinweise.Add(new ElsterFeldHinweis
            {
                Meldung = "Trockenlauf: Das XML wurde erzeugt und geprüft, aber nicht an ELSTER gesendet. " +
                          "Für den Echtversand muss die ERiC-Anbindung aktiviert werden (Elster:EricAktiv).",
                Schwere = "Hinweis"
            });

            _logger.LogInformation(
                "ELSTER-Vorgang {Vorgang} (Datenart {DatenArt}, Meldung {ClientReferenz}) geprüft, Trockenlauf.",
                vorgang, datenArt, auftrag.ClientReferenz);

            var ergebnis = Merken(idempotenzSchluessel, auftrag.ClientReferenz, antwort);
            return (202, ergebnis);
        }

        // ERiC ist als nativ geladene Bibliothek (liberic) anzubinden; das ist der nächste Schritt.
        antwort.Fehler.Add(new ElsterFeldHinweis
        {
            Meldung = "Die ERiC-Anbindung ist noch nicht implementiert (Elster:EricAktiv=true). " +
                      "Es wurde nichts übermittelt.",
            Schwere = "Fehler"
        });
        antwort.Code = "ERIC_NICHT_INTEGRIERT";
        antwort.Status = "Fehlgeschlagen";
        return (503, antwort);
    }

    public ElsterAntwort? Vorgang(string vorgangsId) => _ablage.Hole(vorgangsId);

    // ---------------------------------------------------------------------------------------------
    //  Fachliche Prüfungen
    // ---------------------------------------------------------------------------------------------

    private (Bundesland? Land, List<ElsterFeldHinweis> Fehler) PruefeAuftrag(ElsterAuftrag a)
    {
        var fehler = new List<ElsterFeldHinweis>();

        if (!string.Equals(a.SchemaVersion, Vertragsversion, StringComparison.Ordinal))
            fehler.Add(Fehler("schemaVersion",
                $"Vertragsversion \"{a.SchemaVersion}\" wird nicht unterstützt (erwartet: {Vertragsversion}).",
                "SCHEMA_VERSION_UNBEKANNT"));

        var land = ElsterAuftragMapper.BundeslandAusKuerzel(a.Erklaerung.Bundesland);
        if (land is null)
        {
            fehler.Add(Fehler("erklaerung.bundesland",
                $"Unbekanntes Bundesland \"{a.Erklaerung.Bundesland}\".", "BUNDESLAND_UNBEKANNT"));
            return (null, fehler);
        }

        var info = BundeslandKatalog.Fuer(land.Value);
        var erwarteteArt = info.Ordnungskriterium == Ordnungskriterium.Steuernummer ? "S" : "A";

        if (!string.Equals(a.Erklaerung.Ordnungsbegriff.Art, erwarteteArt, StringComparison.OrdinalIgnoreCase))
            fehler.Add(Fehler("erklaerung.ordnungsbegriff.art",
                $"{info.AnzeigeName} verwendet als Ordnungskriterium " +
                $"{(erwarteteArt == "S" ? "die Steuernummer (S)" : "das Aktenzeichen (A)")}.",
                "ORDNUNGSBEGRIFF_FALSCH"));

        if (string.IsNullOrWhiteSpace(a.Erklaerung.Ordnungsbegriff.Wert))
            fehler.Add(Fehler("erklaerung.ordnungsbegriff.wert",
                "Aktenzeichen bzw. Steuernummer fehlt.", "ORDNUNGSBEGRIFF_FEHLT"));

        if (a.Grundstueck.Flurstuecke.Count == 0)
            fehler.Add(Fehler("grundstueck.flurstuecke", "Es ist kein Flurstück erfasst.", "FLURSTUECK_FEHLT"));

        // Grundsteuer A hat eigene Vordrucke (GW3/GW3A) und wird nicht über GW2 erklärt.
        var istLandwirtschaft = string.Equals(a.Grundstueck.Art,
            nameof(Grundstuecksart.LandForstwirtschaft), StringComparison.OrdinalIgnoreCase);

        if (istLandwirtschaft)
            fehler.AddRange(PruefeLandwirtschaft(a));

        if (a.Eigentuemer.Count == 0)
            fehler.Add(Fehler("eigentuemer", "Es ist kein Eigentümer erfasst.", "EIGENTUEMER_FEHLT"));
        else if (!AnteileErgebenEins(a.Eigentuemer))
            fehler.Add(Fehler("eigentuemer[].anteil",
                "Die Eigentumsanteile ergeben zusammen nicht 1.", "ANTEILE_UNVOLLSTAENDIG"));

        // Bewertungsrelevante Pflichtangaben - bewusst nach Modell, nicht nach Katalog-Flag.
        if (!istLandwirtschaft
            && info.Modell is GrundsteuerModell.Bundesmodell or GrundsteuerModell.ModifiziertesBodenwertmodell
            && a.Gebaeude?.Bodenrichtwert is null)
            fehler.Add(Fehler("gebaeude.bodenrichtwert",
                $"Der Bodenrichtwert ist in {info.AnzeigeName} Pflichtangabe.", "BODENRICHTWERT_FEHLT"));

        if (!istLandwirtschaft && info.Modell == GrundsteuerModell.ModifiziertesBodenwertmodell
            && a.Grundstueck.GrundstuecksflaecheM2 is null)
            fehler.Add(Fehler("grundstueck.grundstuecksflaecheM2",
                "Die Grundstücksfläche ist in Baden-Württemberg die Bewertungsgrundlage.",
                "GRUNDSTUECKSFLAECHE_FEHLT"));

        // Applikationsbedingung von ERiC: Summe(Flurstücksfläche × Anteil) muss die erklärte
        // Grundstücksfläche treffen. Ohne diese Prüfung fällt es erst beim Finanzamt auf.
        // Für Grundsteuer A gilt sie nicht - dort gibt es kein GW2 mit Flächenangabe.
        var flaechen = istLandwirtschaft
            ? new ElsterAuftragPruefer.Flaechenvergleich(false, 0m, null, string.Empty)
            : ElsterAuftragPruefer.VergleicheBodenflaechen(a);
        if (!flaechen.Stimmig)
            fehler.Add(Fehler("grundstueck.grundstuecksflaecheM2",
                $"Die Summe der Flurstücksflächen × Anteil ergibt {flaechen.SummeGewichtet:0.##} m², "
                + $"die Grundstücksfläche ist mit {flaechen.Grundstuecksflaeche:0.##} m² angegeben "
                + $"(Abweichung {flaechen.Abweichung:0.##} m², zulässig {ElsterAuftragPruefer.ToleranzM2:0} m²). "
                + "ELSTER weist eine solche Erklärung zurück.",
                "BODENFLAECHEN_UNSTIMMIG"));

        return (land, fehler);
    }

    /// <summary>
    /// Prüfungen für den Betrieb der Land- und Forstwirtschaft: ohne Nutzungen je Flurstück und ohne
    /// Flächen- oder Tierangaben ist die Anlage GW3/GW3A nicht erklärbar.
    /// </summary>
    private static List<ElsterFeldHinweis> PruefeLandwirtschaft(ElsterAuftrag a)
    {
        var fehler = new List<ElsterFeldHinweis>();

        if (a.Landwirtschaft is null)
            fehler.Add(Fehler("landwirtschaft",
                "Für Grundsteuer A fehlen die Betriebsangaben (Anlage GW3A).",
                "LANDWIRTSCHAFT_FEHLT"));

        for (var i = 0; i < a.Grundstueck.Flurstuecke.Count; i++)
        {
            var f = a.Grundstueck.Flurstuecke[i];
            if (f.Nutzungen.Count == 0)
            {
                fehler.Add(Fehler($"grundstueck.flurstuecke[{i}].nutzungen",
                    $"Flurstück {f.Zaehler ?? (i + 1).ToString()} hat keine Nutzung - "
                    + "ELSTER verlangt für jedes Flurstück mindestens eine (Anlage GW3).",
                    "NUTZUNG_FEHLT"));
                continue;
            }

            if (f.Nutzungen.Any(n => n.FlaecheM2 is null or <= 0))
                fehler.Add(Fehler($"grundstueck.flurstuecke[{i}].nutzungen",
                    $"Flurstück {f.Zaehler ?? (i + 1).ToString()}: jede Nutzung braucht eine Fläche.",
                    "NUTZUNGSFLAECHE_FEHLT"));
        }

        var hatFlaechen = a.Landwirtschaft is not null
                          && (a.Landwirtschaft.EigentumsflaecheM2 is > 0
                              || a.Landwirtschaft.ZugepachteteFlaecheM2 is > 0);
        var hatTiere = a.Landwirtschaft?.Tierbestand.Any(t => t.Anzahl > 0) == true;

        if (a.Landwirtschaft is not null && !hatFlaechen && !hatTiere)
            fehler.Add(Fehler("landwirtschaft",
                "Der Betrieb hat weder Flächen noch Tierbestand - eine der beiden Angaben ist erforderlich.",
                "BETRIEB_OHNE_ANGABEN"));

        return fehler;
    }

    /// <summary>Summe der Brüche exakt gegen 1 prüfen - ohne Rundung, sonst wäre 1/3 + 1/3 + 1/3 ≠ 1.</summary>
    private static bool AnteileErgebenEins(IReadOnlyList<EigentuemerAuftrag> eigentuemer)
    {
        foreach (var e in eigentuemer)
            if (e.Anteil.Nenner <= 0 || e.Anteil.Zaehler <= 0) return false;

        var hauptnenner = BigInteger.One;
        foreach (var e in eigentuemer)
            hauptnenner = KleinstesGemeinsamesVielfaches(hauptnenner, e.Anteil.Nenner);

        var summe = BigInteger.Zero;
        foreach (var e in eigentuemer)
            summe += e.Anteil.Zaehler * (hauptnenner / e.Anteil.Nenner);

        return summe == hauptnenner;
    }

    private static BigInteger KleinstesGemeinsamesVielfaches(BigInteger a, BigInteger b) =>
        a / BigInteger.GreatestCommonDivisor(a, b) * b;

    /// <summary>
    /// Prüft das Zertifikat soweit möglich, ohne es zu speichern: Base64, PKCS#12 und PIN. Der
    /// entschlüsselte Schlüssel wird sofort verworfen.
    /// </summary>
    private ElsterFeldHinweis? PruefeZertifikat(ZertifikatAuftrag? zertifikat, List<ElsterFeldHinweis> hinweise)
    {
        if (zertifikat is null || string.IsNullOrWhiteSpace(zertifikat.PfxBase64)
            || string.IsNullOrEmpty(zertifikat.Pin))
        {
            if (Trockenlauf)
            {
                hinweise.Add(new ElsterFeldHinweis
                {
                    Meldung = "Kein Zertifikat übergeben - im Trockenlauf zulässig, für den Echtversand nicht.",
                    Schwere = "Warnung"
                });
                return null;
            }

            return Fehler("zertifikat", "Für die Übermittlung ist ein Zertifikat mit PIN erforderlich.",
                "ZERTIFIKAT_FEHLT");
        }

        byte[] pfx;
        try
        {
            pfx = Convert.FromBase64String(zertifikat.PfxBase64);
        }
        catch (FormatException)
        {
            return Fehler("zertifikat.pfxBase64", "Das Zertifikat ist kein gültiges Base64.", "ZERTIFIKAT_UNGUELTIG");
        }

        try
        {
            using var x509 = X509CertificateLoader.LoadPkcs12(pfx, zertifikat.Pin);
            if (!x509.HasPrivateKey)
                return Fehler("zertifikat", "Das Zertifikat enthält keinen privaten Schlüssel.",
                    "ZERTIFIKAT_OHNE_SCHLUESSEL");

            if (x509.NotAfter < DateTime.UtcNow)
                return Fehler("zertifikat", $"Das Zertifikat ist seit {x509.NotAfter:dd.MM.yyyy} abgelaufen.",
                    "ZERTIFIKAT_ABGELAUFEN");
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or ArgumentException)
        {
            return Fehler("zertifikat", "Zertifikat oder PIN sind nicht verwendbar.", "ZERTIFIKAT_UNGUELTIG");
        }

        return null;
    }

    // ---------------------------------------------------------------------------------------------
    //  XML und Ablage
    // ---------------------------------------------------------------------------------------------

    private (string Xml, string DatenArt, List<ElsterFeldHinweis> Hinweise, List<ElsterFeldHinweis> SchemaFehler)
        ErzeugeXml(ElsterAuftrag auftrag, Bundesland? land)
    {
        var dto = ElsterAuftragMapper.ZuMeldung(auftrag, land!.Value);

        var optionen = new ElsterXmlOptionen
        {
            Testmerker = auftrag.Testmerker,
            GrundDerFeststellung = auftrag.Erklaerung.GrundDerFeststellung,
            Copyright = _konfiguration["Elster:Copyright"],
            HerstellerId = _konfiguration["Elster:HerstellerId"] ?? "74931",
            DatenLieferant = _konfiguration["Elster:DatenLieferant"] ?? "GrundsteuerPortal",
            ProduktName = _konfiguration["Elster:ProduktName"] ?? "GrundsteuerPortal",
            ProduktVersion = _konfiguration["Elster:ProduktVersion"] ?? "1.0/0"
        };

        var ergebnis = GrundsteuerXmlBuilder.Erzeuge(dto, optionen);

        var hinweise = ergebnis.Hinweise
            .Select(h => new ElsterFeldHinweis { Meldung = h, Schwere = "Hinweis" })
            .ToList();

        var schemaFehler = _schema.Pruefe(ergebnis.DatenArt, ergebnis.Xml).ToList();

        return (ergebnis.Xml, ergebnis.DatenArt, hinweise, schemaFehler);
    }

    private ElsterAntwort Merken(string? schluessel, Guid clientReferenz, ElsterAntwort antwort)
    {
        if (!string.IsNullOrWhiteSpace(schluessel))
            _ablage.SchluesselMerken(schluessel, clientReferenz, antwort);

        return antwort;
    }

    private static ElsterFeldHinweis Fehler(string feld, string meldung, string code) => new()
    {
        Feld = feld,
        Meldung = meldung,
        Schwere = "Fehler",
        ECode = code
    };
}
