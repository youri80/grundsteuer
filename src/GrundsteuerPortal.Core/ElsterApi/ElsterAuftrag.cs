namespace GrundsteuerPortal.Core.ElsterApi;

/// <summary>
/// Der ELSTER-Auftrag, den das Portal an die API schickt (Vertrag v1).
///
/// Bewusst NICHT der <c>GrundsteuerMeldungDto</c> des Portals: kein RowVersion, kein Status,
/// keine Berechnung, keine internen Verweise. Die Datenart wird nicht mitgesendet - sie ergibt sich
/// aus dem Bundesland, damit Portal und API nicht widersprechende Angaben führen können.
/// Zahlen sind JSON-Zahlen; die ELSTER-Formatierung (Dezimalkomma, zwei Nachkommastellen) ist
/// Sache der API.
/// </summary>
public sealed class ElsterAuftrag
{
    /// <summary>Vertragsversion. Additive Änderungen erhöhen die Nachkommastelle.</summary>
    public string SchemaVersion { get; set; } = "1.0";

    /// <summary>Id der Meldung im Portal. Dient der Zuordnung und der Idempotenz.</summary>
    public Guid ClientReferenz { get; set; }

    /// <summary>Testmerker für Testübermittlungen, z. B. "700000004". <c>null</c> = Echtfall.</summary>
    public string? Testmerker { get; set; }

    public ErklaerungAuftrag Erklaerung { get; set; } = new();

    public GrundstueckAuftrag Grundstueck { get; set; } = new();

    public GebaeudeAuftrag? Gebaeude { get; set; }

    public List<EigentuemerAuftrag> Eigentuemer { get; set; } = new();

    /// <summary>Betrieb der Land- und Forstwirtschaft (Anlage GW3A). Nur bei Grundsteuer A.</summary>
    public LandwirtschaftAuftrag? Landwirtschaft { get; set; }

    /// <summary>Empfangsbevollmächtigter. Nur senden, wenn eine vollständige Anschrift vorliegt.</summary>
    public BevollmaechtigterAuftrag? Empfangsbevollmaechtigter { get; set; }

    /// <summary>
    /// Übermittlungszertifikat. Liegt im Portal (Entscheidung: das Zertifikat bleibt in der
    /// Anwendung) und wird je Aufruf mitgeschickt - die API speichert es nicht.
    /// </summary>
    public ZertifikatAuftrag? Zertifikat { get; set; }
}

public sealed class ErklaerungAuftrag
{
    /// <summary>Kurzzeichen des Bundeslandes: BW, BY, BE, BB, HB, HH, HE, MV, NI, NW, RP, SL, SN, ST, SH, TH.</summary>
    public string Bundesland { get; set; } = string.Empty;

    /// <summary>1 Hauptfeststellung, 2 Nachfeststellung, 3 Art-/Wertfortschreibung (länderspezifisch).</summary>
    public string? GrundDerFeststellung { get; set; }

    /// <summary>Jahr des Feststellungszeitpunkts (Vorgabe 2022).</summary>
    public int? Zeitraum { get; set; }

    public OrdnungsbegriffAuftrag Ordnungsbegriff { get; set; } = new();

    public FinanzamtAuftrag? Finanzamt { get; set; }
}

/// <summary>
/// Das Ordnungskriterium des Landes: Aktenzeichen (A) oder Steuernummer (S). Welche Art zulässig
/// ist, entscheidet die API anhand des Bundeslandes - ein falsches Paar wird abgelehnt.
/// </summary>
public sealed class OrdnungsbegriffAuftrag
{
    /// <summary>"A" = Aktenzeichen, "S" = Steuernummer.</summary>
    public string Art { get; set; } = "A";

    public string Wert { get; set; } = string.Empty;
}

public sealed class FinanzamtAuftrag
{
    public string? Bundesfinanzamtsnummer { get; set; }
    public string? Name { get; set; }
}

public sealed class GrundstueckAuftrag
{
    /// <summary>Enum-Name des Portals, z. B. "Einfamilienhaus", "Unbebaut", "LandForstwirtschaft".</summary>
    public string Art { get; set; } = "Einfamilienhaus";

    public AdresseAuftrag Lage { get; set; } = new();

    public string Gemarkung { get; set; } = string.Empty;
    public string? Flur { get; set; }
    public string? Grundbuchblatt { get; set; }

    public List<FlurstueckAuftrag> Flurstuecke { get; set; } = new();

    /// <summary>Grundstücksfläche in m² (Grund und Boden).</summary>
    public decimal? GrundstuecksflaecheM2 { get; set; }
}

public sealed class FlurstueckAuftrag
{
    public string? Gemarkung { get; set; }
    public string? Flur { get; set; }
    public string? Zaehler { get; set; }
    public string? Nenner { get; set; }

    /// <summary>Amtliche Fläche des Flurstücks in m².</summary>
    public decimal? FlaecheM2 { get; set; }

    /// <summary>Nutzungen im Betrieb der Land- und Forstwirtschaft (Anlage GW3, nur Grundsteuer A).</summary>
    public List<NutzungAuftrag> Nutzungen { get; set; } = new();

    /// <summary>
    /// Anteil, zu dem das Flurstück zur wirtschaftlichen Einheit gehört (1 = ganz). Wird als
    /// Zähler/Nenner übertragen, weil ELSTER die Fläche damit gewichtet: die Summe aus
    /// Fläche × Anteil muss die Grundstücksfläche ergeben.
    /// </summary>
    public BruchAuftrag Anteil { get; set; } = new();
}

public sealed class GebaeudeAuftrag
{
    public decimal? WohnflaecheM2 { get; set; }
    public decimal? NutzflaecheM2 { get; set; }
    public int? Baujahr { get; set; }

    /// <summary>Bodenrichtwert je m² - nur Bundesmodell und Baden-Württemberg fragen ihn ab.</summary>
    public decimal? Bodenrichtwert { get; set; }

    public decimal? DurchschnittlicherBodenrichtwert { get; set; }

    /// <summary>"Normal" oder "Gut" (nur Hamburg rechnet damit; kein ELSTER-Feld).</summary>
    public string? Wohnlage { get; set; }

    public bool IstDenkmalgeschuetzt { get; set; }
    public bool IstSozialerWohnungsbau { get; set; }
}

public sealed class EigentuemerAuftrag
{
    /// <summary>"NatuerlichePerson", "JuristischePerson", "Personengesellschaft", "Erbengemeinschaft", "Weg".</summary>
    public string Art { get; set; } = "NatuerlichePerson";

    /// <summary>"Keine", "Herr", "Frau", "Divers", "Firma".</summary>
    public string Anrede { get; set; } = "Keine";

    public string? Vorname { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Geburtsdatum als ISO-Datum (yyyy-MM-dd).</summary>
    public DateOnly? Geburtsdatum { get; set; }

    /// <summary>11-stellige Steueridentifikationsnummer (§ 139 AO).</summary>
    public string? IdNr { get; set; }

    public string? Steuernummer { get; set; }
    public string? WirtschaftsIdNr { get; set; }

    public AdresseAuftrag Anschrift { get; set; } = new();

    /// <summary>Eigentumsanteil als Bruch - ein Dezimalwert (0,5) wäre nicht verlustfrei rückrechenbar.</summary>
    public BruchAuftrag Anteil { get; set; } = new();
}

public sealed class BevollmaechtigterAuftrag
{
    /// <summary>Anredeschlüssel als Name (Herr, Frau, Firma, …) – steuert E7404510.</summary>
    public string? Anrede { get; set; }
    public string? Titel { get; set; }
    public string? Vorname { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? IdNr { get; set; }
    public AdresseAuftrag Anschrift { get; set; } = new();
    public string? Postfach { get; set; }
    public bool ImAusland { get; set; }
    public string? AuslandsPostleitzahl { get; set; }
    public string? Land { get; set; }
    public string? Telefon { get; set; }

    /// <summary>E7412901 bzw. E7411601 (Hessen) – Bevollmächtigter ist einer der Eigentümer.</summary>
    public bool IstBruchteilsgemeinschaft { get; set; }
}

public sealed class BruchAuftrag
{
    public int Zaehler { get; set; } = 1;
    public int Nenner { get; set; } = 1;
}

public sealed class AdresseAuftrag
{
    public string? Strasse { get; set; }
    public string? Hausnummer { get; set; }
    public string? HausnummerZusatz { get; set; }
    public string? Postleitzahl { get; set; }
    public string? Ort { get; set; }
}

/// <summary>
/// Übermittlungszertifikat. PKCS#12-Bytes (Base64) und PIN werden nur im Speicher verarbeitet,
/// nicht gespeichert und nicht protokolliert.
/// </summary>
public sealed class ZertifikatAuftrag
{
    public string PfxBase64 { get; set; } = string.Empty;
    public string Pin { get; set; } = string.Empty;
}

/// <summary>
/// Eine Nutzung eines Flurstücks (Anlage GW3). Die Art wird als Enum-Name übertragen, nicht als
/// ELSTER-Code - die Zuordnung 1–34 ist Sache der API.
/// </summary>
public sealed class NutzungAuftrag
{
    /// <summary>Enum-Name des Portals, z. B. "Landwirtschaft", "Forstwirtschaft", "Hofstelle".</summary>
    public string Art { get; set; } = "Landwirtschaft";

    /// <summary>Fläche dieser Nutzung in m² (ELSTER rechnet in ha/a/m² um).</summary>
    public decimal? FlaecheM2 { get; set; }

    /// <summary>Ertragsmesszahl - nur bei landwirtschaftlicher Nutzung.</summary>
    public int? Ertragsmesszahl { get; set; }

    public decimal? BruttogrundflaecheM2 { get; set; }
    public decimal? DurchflussmengeLProSekunde { get; set; }
}

/// <summary>Flächen und Tierbestand des Betriebs (Anlage GW3A). Alle Flächen in m².</summary>
public sealed class LandwirtschaftAuftrag
{
    public decimal? EigentumsflaecheM2 { get; set; }
    public decimal? VerpachteteFlaecheM2 { get; set; }
    public decimal? ZugepachteteFlaecheM2 { get; set; }

    public List<TierbestandAuftrag> Tierbestand { get; set; } = new();
}

/// <summary>Tierbestand einer Art (durchschnittlicher Bestand, Erzeugung oder Zukauf).</summary>
public sealed class TierbestandAuftrag
{
    /// <summary>Enum-Name der Tierart, z. B. "Kuehe", "Mastschweine", "ZukaufLeichteFerkel".</summary>
    public string Art { get; set; } = string.Empty;

    public int Anzahl { get; set; }
}
