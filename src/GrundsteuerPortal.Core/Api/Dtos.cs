using System.ComponentModel.DataAnnotations;
using GrundsteuerPortal.Core.Domain;

namespace GrundsteuerPortal.Core.Api;

// ---------------------------------------------------------------------------------------------
//  Übertragungsmodelle zur vorhandenen ELSTER-WebAPI.
//  Grundsatz: Diese DTOs sind die EINZIGE Schnittstelle zum Backend. Die UI kennt keine anderen
//  Typen. Für die Anzeige (Tabellen, Zusammenfassung) werden bewusst berechnete Eigenschaften
//  mitgeliefert, damit das Frontend keine Fachlogik duplizieren muss.
// ---------------------------------------------------------------------------------------------

/// <summary>Zeile in der Dashboard-Übersicht.</summary>
public sealed class GrundsteuerUebersichtDto
{
    public Guid Id { get; set; }
    public string? Aktenzeichen { get; set; }
    public string Steuernummer { get; set; } = string.Empty;
    public Bundesland Bundesland { get; set; }
    public GrundsteuerModell Modell { get; set; }
    public MeldungStatus Status { get; set; }
    public string Grundstuecksbezeichnung { get; set; } = string.Empty;
    public string Strasse { get; set; } = string.Empty;
    public string Hausnummer { get; set; } = string.Empty;
    public string Postleitzahl { get; set; } = string.Empty;
    public string Ort { get; set; } = string.Empty;
    public string HauptEigentuemer { get; set; } = string.Empty;
    public decimal? FestgestellterMessbetrag { get; set; }
    public DateTime ErstelltAm { get; set; }
    public DateTime ZuletztGeaendertAm { get; set; }
    public DateTime? UebermitteltAm { get; set; }
    public DateTime? MessbescheidAm { get; set; }
    public string? UebermittlungsReferenz { get; set; }
    public string? LetzteFehlermeldung { get; set; }
    public int AnzahlHinweise { get; set; }

    public string Anschrift => string.Join(' ',
        new[] { Strasse, Hausnummer }.Where(t => !string.IsNullOrWhiteSpace(t)))
        .Trim();

    public string OrtZeile => string.Join(' ', new[] { Postleitzahl, Ort }.Where(t => !string.IsNullOrWhiteSpace(t)));

    public string AktenzeichenAnzeige => string.IsNullOrWhiteSpace(Aktenzeichen)
        ? (string.IsNullOrWhiteSpace(Steuernummer) ? "—" : SteuernummerAnzeige)
        : AkteZeichenMitLand;

    private string SteuernummerAnzeige => Steuernummer;
    private string AkteZeichenMitLand => $"{Aktenzeichen} ({Bundesland.KurzName()})";

    public string ModellAnzeige => Modell.AnzeigeName();
    public string StatusAnzeige => Status.AnzeigeName();
}

/// <summary>Vollständige Grundsteuermeldung - Ein-/Ausgabemodell des Wizards.</summary>
public sealed class GrundsteuerMeldungDto
{
    public Guid Id { get; set; }

    /// <summary>Optimistische Nebenläufigkeit: kommt von der API, wird beim Speichern zurückgegeben.</summary>
    public byte[]? RowVersion { get; set; }

    public MeldungStatus Status { get; set; } = MeldungStatus.Entwurf;

    // ---- Schritt 1: Allgemeine Angaben -------------------------------------------------------
    public Bundesland Bundesland { get; set; } = Domain.Bundesland.Hessen;
    public Erklaerungsart Erklaerungsart { get; set; } = Erklaerungsart.Erstmalig;
    public int? Hauptfeststellungszeitpunkt { get; set; } = 2022;

    /// <summary>Bundesfinanzamtsnummer (4-stellig) des Lage-Finanzamts - nicht das Wohnsitz-Finanzamt!</summary>
    [Required(ErrorMessage = "Bitte das Lage-Finanzamt auswählen.")]
    public string? Bundesfinanzamtsnummer { get; set; }

    public string? FinanzamtName { get; set; }

    /// <summary>Das Ordnungskriterium: Aktenzeichen (11 Länder) ODER Steuernummer (BE, HB, HH, SH).</summary>
    public string? Aktenzeichen { get; set; }

    /// <summary>Aktenzeichen im 13-stelligen ELSTER-Format (nur für Anzeige/Übermittlung der API).</summary>
    public string? AktenzeichenElster { get; set; }

    public string? Steuernummer { get; set; }

    // ---- Herkunft (wirtschaftseinheit-zentrisches Modell) -----------------------------------
    /// <summary>Herkunfts-Einheit, aus der diese Meldung erzeugt wurde (Snapshot).</summary>
    public Guid? WirtschaftseinheitId { get; set; }

    /// <summary>Meldende Stelle (freier Verweis auf eine Person, auch Nicht-Eigentümer).</summary>
    public Guid? MeldendePersonId { get; set; }

    /// <summary>Snapshot des Anzeigenamens der meldenden Stelle.</summary>
    public string? MeldendePersonName { get; set; }

    // ---- Schritt 2: Grundstücksdaten ---------------------------------------------------------
    public string Gemarkung { get; set; } = string.Empty;
    public string? Gemarkungsnummer { get; set; }
    public string? Flur { get; set; }
    public string? FlurstueckZaehler { get; set; }
    public string? FlurstueckNenner { get; set; }
    public string? Grundbuchblatt { get; set; }
    public Grundstuecksart Grundstuecksart { get; set; } = Grundstuecksart.Einfamilienhaus;

    /// <summary>
    /// Steuerart, abgeleitet aus der Grundstuecksart: Land- und forstwirtschaftliches Vermögen ist
    /// Grundsteuer A (ELSTER „Art der Einheit" 3), alles übrige Grundvermögen Grundsteuer B.
    /// Bewusst berechnet statt gespeichert - so kann es keinen Widerspruch geben.
    /// </summary>
    public Grundsteuerart Steuerart => Grundstuecksart == Grundstuecksart.LandForstwirtschaft
        ? Grundsteuerart.A
        : Grundsteuerart.B;

    /// <summary>
    /// Art der wirtschaftlichen Einheit nach ELSTER GW1 (E7401310), abgeleitet aus der
    /// Grundstücksart: Land-/Forstwirtschaft → 3, unbebaut → 1, sonst bebaut → 2.
    /// In Baden-Württemberg entspricht „bebaut" dem Grundvermögen (Code 1).
    /// </summary>
    public ArtDerWirtschaftlichenEinheit ArtDerEinheit => Grundstuecksart switch
    {
        Grundstuecksart.LandForstwirtschaft => ArtDerWirtschaftlichenEinheit.LandForstwirtschaft,
        Grundstuecksart.Unbebaut => ArtDerWirtschaftlichenEinheit.Unbebaut,
        _ => ArtDerWirtschaftlichenEinheit.Bebaut
    };
    public decimal? Grundstuecksflaeche { get; set; }
    public decimal? Wohnflaeche { get; set; }
    public decimal? Nutzflaeche { get; set; }
    public int? Baujahr { get; set; }
    public decimal? Bodenrichtwert { get; set; }
    public decimal? DurchschnittlicherBodenrichtwert { get; set; }
    public Wohnlage? Wohnlage { get; set; }
    public bool IstDenkmalgeschuetzt { get; set; }
    public bool IstSozialerWohnungsbau { get; set; }

    /// <summary>Gebäudeangaben und Entwicklungszustand (Bundesmodell); siehe <see cref="ZusatzangabenDto"/>.</summary>
    public ZusatzangabenDto Zusatzangaben { get; set; } = new();
    public List<FlurstueckDto> Flurstuecke { get; set; } = new();

    public AdresseDto Lage { get; set; } = new();

    // ---- Schritt 3: Eigentümer ---------------------------------------------------------------
    public List<EigentuemerDto> Eigentuemer { get; set; } = new();

    /// <summary>Angaben zum Betrieb der Land- und Forstwirtschaft (nur Grundsteuer A).</summary>
    public LandwirtschaftDto? Landwirtschaft { get; set; }

    /// <summary>
    /// Empfangsbevollmächtigter (§ 183a AO) – GW1/Empfangsv. Ohne <c>Vorhanden</c> bleibt der
    /// Block leer und der Bescheid geht an den Eigentümer.
    /// </summary>
    public EmpfangsbevollmaechtigterDto Empfangsbevollmaechtigter { get; set; } = new();

    // ---- Ergebnis (nur lesend, von API/ERiC gefüllt) ----------------------------------------
    public GrundsteuerBerechnungDto? Berechnung { get; set; }
    public List<ValidierungsHinweisDto> Hinweise { get; set; } = new();
    public string? UebermittlungsReferenz { get; set; }
    public DateTime? UebermitteltAm { get; set; }
    public DateTime? ZuletztGeaendertAm { get; set; }
    public DateTime? ErstelltAm { get; set; }

    /// <summary>Fachliche Kenndaten des gewählten Bundeslandes (Modell, Messzahlen, Ordnungskriterium, Pflichtfelder).</summary>
    public BundeslandInfo BundeslandInfo => BundeslandKatalog.Fuer(Bundesland);

    /// <summary>Reine Anzeige-Hilfe: der Faktor, den das Landesschema vorsieht.</summary>
    public string ModellAnzeige => BundeslandInfo.Modell.AnzeigeName();
}

/// <summary>Ein Flurstück innerhalb der wirtschaftlichen Einheit.</summary>
public sealed class FlurstueckDto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Gemarkung { get; set; } = string.Empty;
    public string? Gemarkungsnummer { get; set; }
    public string? Flur { get; set; }
    public string? Zaehler { get; set; }
    public string? Nenner { get; set; }

    /// <summary>Amtliche Fläche des Flurstücks in m².</summary>
    public decimal? Flaeche { get; set; }

    /// <summary>Anteil, zu dem das Flurstück zur wirtschaftlichen Einheit gehört (1 = ganz, 0,5 = zur Hälfte).</summary>
    public decimal Anteil { get; set; } = 1m;

    /// <summary>
    /// Nutzungen dieses Flurstücks im Betrieb der Land- und Forstwirtschaft (Anlage GW3). Nur bei
    /// Grundsteuer A befüllt; beim Grundvermögen bleibt die Liste leer.
    /// </summary>
    public List<NutzungDto> Nutzungen { get; set; } = new();

    /// <summary>Exakter Anteil als Bruch - hat Vorrang vor <see cref="Anteil"/> (siehe EigentuemerDto).</summary>
    public int? AnteilZaehler { get; set; }
    public int? AnteilNenner { get; set; }

    public string Bezeichnung
    {
        get
        {
            var flurstueck = string.IsNullOrWhiteSpace(Nenner) ? Zaehler : $"{Zaehler}/{Nenner}";
            var flur = string.IsNullOrWhiteSpace(Flur) ? null : $"Flur {Flur}";
            return string.Join(", ", new[] { Gemarkung, flur, $"Flurstück {flurstueck}" }
                .Where(t => !string.IsNullOrWhiteSpace(t)));
        }
    }
}

/// <summary>Lageadresse des Grundstücks.</summary>
public sealed class AdresseDto
{
    public string Strasse { get; set; } = string.Empty;
    public string Hausnummer { get; set; } = string.Empty;
    public string? HausnummerZusatz { get; set; }
    public string Postleitzahl { get; set; } = string.Empty;
    public string Ort { get; set; } = string.Empty;
    public string? Ortsteil { get; set; }
    public string? Land { get; set; } = "Deutschland";

    public string Einzeilig => string.Join(", ", new[]
    {
        string.Join(' ', new[] { Strasse, Hausnummer, HausnummerZusatz }.Where(t => !string.IsNullOrWhiteSpace(t))),
        string.Join(' ', new[] { Postleitzahl, Ort }.Where(t => !string.IsNullOrWhiteSpace(t)))
    }.Where(t => !string.IsNullOrWhiteSpace(t)));
}

/// <summary>
/// Empfangsbevollmächtigter nach § 183a AO (GW1/Empfangsv). Die Felder entsprechen den
/// ELSTER-Kennungen E7404610–E7412901; Hessen bildet sie im Block <c>Bescheidadresse</c> ab.
/// </summary>
public sealed class EmpfangsbevollmaechtigterDto
{
    /// <summary>Schalter im Wizard – ohne ihn wird kein Empfangsv-Block übermittelt.</summary>
    public bool Vorhanden { get; set; }

    /// <summary>Herkunft aus den Stammdaten, falls die Person dort gepflegt ist.</summary>
    public Guid? PersonId { get; set; }

    public EigentuemerArt Art { get; set; } = EigentuemerArt.JuristischePerson;
    public Anrede Anrede { get; set; } = Anrede.Firma;
    public string? Titel { get; set; }

    /// <summary>Vorname bei natürlichen Personen, Firma Zeile 1 sonst (E7404613).</summary>
    public string? Vorname { get; set; }

    /// <summary>Nachname bzw. Firma Zeile 2 (E7404611).</summary>
    public string? Name { get; set; }

    public string? Strasse { get; set; }
    public string? Hausnummer { get; set; }
    public string? HausnummerZusatz { get; set; }
    public string? Postleitzahl { get; set; }
    public string? Postfach { get; set; }
    public string? Ort { get; set; }
    public bool ImAusland { get; set; }
    public string? AuslandsPostleitzahl { get; set; }
    public string? Land { get; set; } = "Deutschland";
    public string? Telefon { get; set; }

    /// <summary>E7412901 (Bundesmodell u. a.) bzw. E7411601 (HE) – Bruchteilsgemeinschaft.</summary>
    public bool IstBruchteilsgemeinschaft { get; set; }

    /// <summary>Ist genug für einen zustellfähigen Bescheid vorhanden?</summary>
    public bool IstVollstaendig =>
        !string.IsNullOrWhiteSpace(Name)
        && !string.IsNullOrWhiteSpace(Strasse)
        && !string.IsNullOrWhiteSpace(Ort)
        && (!string.IsNullOrWhiteSpace(Postleitzahl) || !string.IsNullOrWhiteSpace(AuslandsPostleitzahl));
}

/// <summary>Eigentümer oder Miteigentümer mit Anteil.</summary>
public sealed class EigentuemerDto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public EigentuemerArt Art { get; set; } = EigentuemerArt.NatuerlichePerson;
    public Anrede Anrede { get; set; } = Anrede.Keine;

    /// <summary>Vor- und Nachname bzw. Firmenname.</summary>
    public string Name { get; set; } = string.Empty;
    public string? Vorname { get; set; }

    /// <summary>11-stellige Steueridentifikationsnummer (§ 139 AO) - Pflicht zur ELSTER-Übermittlung.</summary>
    public string? IdNummer { get; set; }

    public string? Steuernummer { get; set; }
    public string? WirtschaftsIdNr { get; set; }
    public string Strasse { get; set; } = string.Empty;
    public string Hausnummer { get; set; } = string.Empty;

    /// <summary>Hausnummerzusatz (E7404526) – Buchstaben gehören hierhin, nicht in die Nummer.</summary>
    public string? HausnummerZusatz { get; set; }
    public string Postleitzahl { get; set; } = string.Empty;

    /// <summary>Anschrift liegt im Ausland - dann E7404520 statt E7404540.</summary>
    public bool ImAusland { get; set; }

    /// <summary>Postleitzahl bei Auslandsanschrift (E7404520).</summary>
    public string? AuslandsPostleitzahl { get; set; }

    /// <summary>Postfach (E7404527) - alternative Zustellanschrift.</summary>
    public string? Postfach { get; set; }

    public string Ort { get; set; } = string.Empty;
    public string? Land { get; set; } = "Deutschland";
    public DateTime? Geburtsdatum { get; set; }

    /// <summary>Eigentumsanteil als Bruch (1 = Alleineigentum, 0,5 = hälftig).</summary>
    public decimal Anteil { get; set; } = 1m;

    /// <summary>
    /// Exakter Eigentumsanteil als Bruch - hat Vorrang vor <see cref="Anteil"/>. Ein Dezimalwert
    /// lässt sich nicht immer verlustfrei zurückrechnen (1/3 → 0,3333 ergäbe 3333/10000). Gefüllt,
    /// wenn der Anteil über eine Schnittstelle kommt, die ihn als Bruch liefert.
    /// </summary>
    public int? AnteilZaehler { get; set; }
    public int? AnteilNenner { get; set; }

    public bool IstBevollmaechtigt { get; set; }

    public string AnzeigeName => Art == EigentuemerArt.NatuerlichePerson
        ? string.Join(' ', new[] { Vorname, Name }.Where(t => !string.IsNullOrWhiteSpace(t)))
        : Name;

    public string AnteilAnzeige => Anteil == decimal.Truncate(Anteil)
        ? Anteil.ToString("0")
        : Anteil.ToString("0.####");
}

/// <summary>Ergebnis der Steuermessbetragsberechnung, wie sie die API zurückliefert (ERiC-Vorprüfung).</summary>
public sealed class GrundsteuerBerechnungDto
{
    public GrundsteuerModell Modell { get; set; }
    public decimal? AequivalenzbetragBoden { get; set; }
    public decimal? AequivalenzbetragGebaeude { get; set; }
    public decimal? Flaechenbetrag { get; set; }
    public decimal? Ausgangsbetrag { get; set; }
    public decimal? LageFaktor { get; set; }
    public decimal? Grundsteuerwert { get; set; }
    public decimal? Steuermesszahl { get; set; }
    public decimal? Steuermessbetrag { get; set; }
    public string? Berechnungsweg { get; set; }
}

/// <summary>Ein Validierungshinweis, der aus der API/ERiC-Vorprüfung zurückkommt.</summary>
public sealed class ValidierungsHinweisDto
{
    public HinweisSchwere Schwere { get; set; }
    public string Feld { get; set; } = string.Empty;
    public string Meldung { get; set; } = string.Empty;
    public string? Rechtsgrundlage { get; set; }
    public string? Vorschlag { get; set; }

    public string SchwereAnzeige => Schwere.AnzeigeName();
}

/// <summary>Antwort einer schreibenden API-Operation.</summary>
public sealed class ApiResponse
{
    public bool Erfolg { get; set; }
    public string? Meldung { get; set; }
    public string? FehlerCode { get; set; }
    public Guid? Id { get; set; }
    public byte[]? RowVersion { get; set; }
    public List<ValidierungsHinweisDto> Hinweise { get; set; } = new();
    public GrundsteuerBerechnungDto? Berechnung { get; set; }

    public static ApiResponse Ok(string? meldung = null, Guid? id = null) =>
        new() { Erfolg = true, Meldung = meldung, Id = id };

    public static ApiResponse Fehler(string meldung, string? code = null,
        List<ValidierungsHinweisDto>? hinweise = null) =>
        new() { Erfolg = false, Meldung = meldung, FehlerCode = code, Hinweise = hinweise ?? new() };
}

/// <summary>Ergebnis des Statusabrufs beim Finanzamt (Messbescheid prüfen).</summary>
public sealed class StatusPruefungDto
{
    public Guid Id { get; set; }
    public MeldungStatus Status { get; set; }
    public decimal? FestgestellterMessbetrag { get; set; }
    public DateTime? MessbescheidAm { get; set; }
    public string? Aktenzeichen { get; set; }
    public string? Nachricht { get; set; }
}

/// <summary>Finanzamt für die Auswahlliste (kommt von der API, Fallback im Mock).</summary>
public sealed class FinanzamtDto
{
    public string Bundesfinanzamtsnummer { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Bundesland Bundesland { get; set; }
    public string? Ort { get; set; }

    public string Anzeige => $"{Bundesfinanzamtsnummer} – {Name}";
}

/// <summary>Vorschlagswert für eine PLZ (nur Anzeige-Hilfe im Wizard).</summary>
public sealed class PlzZuordnungDto
{
    public string Postleitzahl { get; set; } = string.Empty;
    public string Ort { get; set; } = string.Empty;
    public Bundesland Bundesland { get; set; }
}

// =============================================================================================
//  Wirtschaftseinheit-zentrisches Modell: Person (Master) + Wirtschaftseinheit (Bestand).
//  Die Meldung bleibt ein Vorgang, der sich auf eine Einheit bezieht (Snapshot).
// =============================================================================================

/// <summary>
/// Ein Eigentümer-Anteil an einer Wirtschaftseinheit: verweist auf eine Person und trägt den
/// Anteil (Miteigentum 1/2 + 1/2). Die Person selbst ist ein wiederverwendbarer Master.
/// </summary>
public sealed class EinheitEigentuemerDto
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Verweis auf die Person (Master).</summary>
    public Guid PersonId { get; set; }

    /// <summary>Eigentumsanteil (1 = allein, 0,5 = hälftig).</summary>
    public decimal Anteil { get; set; } = 1m;

    // Anzeige-Hilfen werden beim Laden aus der Person befüllt (kein zusätzlicher Join in der UI).
    public string AnzeigeName { get; set; } = string.Empty;
    public EigentuemerArt Art { get; set; } = EigentuemerArt.NatuerlichePerson;
}

/// <summary>
/// Eine natürliche oder juristische Person als wiederverwendbarer Master. Eine Person kann
/// Eigentümer mehrerer Wirtschaftseinheiten (auch in verschiedenen Bundesländern) sein und als
/// meldende Stelle beliebiger Meldungen auftreten - auch ohne je Eigentümer zu sein
/// (z. B. eine Steuerberatungs-GmbH).
/// </summary>
public sealed class PersonDto
{
    public Guid Id { get; set; }
    public byte[]? RowVersion { get; set; }

    public PersonStatus Status { get; set; } = PersonStatus.Aktiv;

    public EigentuemerArt Art { get; set; } = EigentuemerArt.NatuerlichePerson;
    public Anrede Anrede { get; set; } = Anrede.Keine;

    /// <summary>Nachname bei natürlichen Personen, sonst vollständiger Firmenname.</summary>
    public string Name { get; set; } = string.Empty;
    public string? Vorname { get; set; }

    /// <summary>11-stellige Steueridentifikationsnummer (§ 139 AO) - wird nicht im Klartext gespeichert.</summary>
    public string? IdNummer { get; set; }

    /// <summary>Steuernummer der Person (natürliche wie juristische).</summary>
    public string? Steuernummer { get; set; }

    /// <summary>
    /// Wirtschafts-Identifikationsnummer (W-IdNr) wirtschaftlich Tätiger. Eigenes Merkmal neben
    /// der Steuernummer - wird vom Bundeszentralamt für Steuern vergeben und steht auf
    /// Geschäftsdokumenten, ist also kein Geheimnis wie die persönliche IdNr.
    /// </summary>
    public string? WirtschaftsIdNr { get; set; }
    public string Strasse { get; set; } = string.Empty;
    public string Hausnummer { get; set; } = string.Empty;
    public string Postleitzahl { get; set; } = string.Empty;
    public string Ort { get; set; } = string.Empty;
    public string? Land { get; set; } = "Deutschland";
    public DateTime? Geburtsdatum { get; set; }

    /// <summary>Standard-Empfangsbevollmächtigter – wird beim Anlegen einer Meldung vorbelegt.</summary>
    public bool IstStandardEmpfangsvollmacht { get; set; }

    public string AnzeigeName => Art == EigentuemerArt.NatuerlichePerson
        ? string.Join(' ', new[] { Vorname, Name }.Where(t => !string.IsNullOrWhiteSpace(t)))
        : Name;
}

/// <summary>Zeile in der Personen-Übersicht.</summary>
public sealed class PersonUebersichtDto
{
    public Guid Id { get; set; }
    public PersonStatus Status { get; set; }
    public EigentuemerArt Art { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Vorname { get; set; }
    public string Ort { get; set; } = string.Empty;
    public bool IstStandardEmpfangsvollmacht { get; set; }

    public string AnzeigeName => Art == EigentuemerArt.NatuerlichePerson
        ? string.Join(' ', new[] { Vorname, Name }.Where(t => !string.IsNullOrWhiteSpace(t)))
        : Name;
}

/// <summary>
/// Eine Wirtschaftseinheit: der stabile Grundstücks-Bestand (Lage, Flurstücke, Eigentümer,
/// Flächen, zuständiges Finanzamt). Aus ihr werden bei Bedarf Meldungen erzeugt (Snapshot).
/// </summary>
public sealed class WirtschaftseinheitDto
{
    public Guid Id { get; set; }
    public byte[]? RowVersion { get; set; }

    public EinheitStatus Status { get; set; } = EinheitStatus.Aktiv;

    /// <summary>Profit-Center zur Identifikation der Einheit (z. B. Kostenstelle des Eigentümers).</summary>
    public string? ProfitCenter { get; set; }

    /// <summary>Bezeichnung/Kennung der Wirtschaftseinheit zur Identifikation.</summary>
    public string? Wirtschaftseinheit { get; set; }

    public Bundesland Bundesland { get; set; } = Bundesland.Hessen;

    /// <summary>Bundesfinanzamtsnummer des Lage-Finanzamts.</summary>
    public string? Bundesfinanzamtsnummer { get; set; }
    public string? FinanzamtName { get; set; }

    public string Gemarkung { get; set; } = string.Empty;
    public string? Gemarkungsnummer { get; set; }
    public string? Flur { get; set; }
    public string? FlurstueckZaehler { get; set; }
    public string? FlurstueckNenner { get; set; }
    public string? Grundbuchblatt { get; set; }
    public Grundstuecksart Grundstuecksart { get; set; } = Grundstuecksart.Einfamilienhaus;
    public decimal? Grundstuecksflaeche { get; set; }
    public decimal? Wohnflaeche { get; set; }
    public decimal? Nutzflaeche { get; set; }
    public int? Baujahr { get; set; }
    public decimal? Bodenrichtwert { get; set; }
    public decimal? DurchschnittlicherBodenrichtwert { get; set; }
    public Wohnlage? Wohnlage { get; set; }
    public bool IstDenkmalgeschuetzt { get; set; }
    public bool IstSozialerWohnungsbau { get; set; }

    public AdresseDto Lage { get; set; } = new();
    public List<FlurstueckDto> Flurstuecke { get; set; } = new();
    public List<EinheitEigentuemerDto> Eigentuemer { get; set; } = new();

    public BundeslandInfo BundeslandInfo => BundeslandKatalog.Fuer(Bundesland);

    /// <summary>Gibt es aktuell eine aktive (noch nicht abgeschlossene) Meldung zu dieser Einheit?</summary>
    public bool HatAktiveMeldung { get; set; }

    public string AnzeigeName => string.Join(", ",
        new[] { Gemarkung, string.IsNullOrWhiteSpace(Flur) ? null : $"Flur {Flur}" }
        .Where(t => !string.IsNullOrWhiteSpace(t)));
}

/// <summary>Zeile in der Wirtschaftseinheiten-Übersicht.</summary>
public sealed class WirtschaftseinheitUebersichtDto
{
    public Guid Id { get; set; }
    public EinheitStatus Status { get; set; }

    /// <summary>Profit-Center zur Identifikation (ganz links in der Übersicht).</summary>
    public string? ProfitCenter { get; set; }

    /// <summary>Bezeichnung/Kennung der Wirtschaftseinheit (ganz links in der Übersicht).</summary>
    public string? Wirtschaftseinheit { get; set; }

    /// <summary>Gibt es eine aktive Meldung, die diese Einheit belegt?</summary>
    public bool HatAktiveMeldung { get; set; }

    /// <summary>Id der aktiven Meldung (für einen direkten Sprung).</summary>
    public Guid? AktiveMeldungId { get; set; }

    /// <summary>Aktenzeichen bzw. Steuernummer der aktiven Meldung.</summary>
    public string? AktiveMeldungNummer { get; set; }

    /// <summary>Status der aktiven Meldung.</summary>
    public MeldungStatus? AktiveMeldungStatus { get; set; }

    /// <summary>
    /// Hinweis für die Auswahl: in welcher Meldung die Einheit gerade verwendet wird.
    /// <c>null</c>, wenn die Einheit frei ist.
    /// </summary>
    public string? AktiveMeldungAnzeige => HatAktiveMeldung
        ? $"in Meldung {AktiveMeldungNummer ?? "ohne Nummer"} ({AktiveMeldungStatus?.AnzeigeName() ?? "aktiv"})"
        : null;

    public Bundesland Bundesland { get; set; }
    public string Gemarkung { get; set; } = string.Empty;
    public string? Flur { get; set; }
    public string Strasse { get; set; } = string.Empty;
    public string Hausnummer { get; set; } = string.Empty;
    public string Ort { get; set; } = string.Empty;
    public string HauptEigentuemer { get; set; } = string.Empty;
    public int AnzahlEigentuemer { get; set; }
    public int AnzahlFlurstuecke { get; set; }
    public DateTime ZuletztGeaendertAm { get; set; }

    public string AnzeigeName => string.Join(", ",
        new[] { Gemarkung, string.IsNullOrWhiteSpace(Flur) ? null : $"Flur {Flur}" }
        .Where(t => !string.IsNullOrWhiteSpace(t)));
}

/// <summary>
/// Kurzinfo zur aktiven Meldung einer Wirtschaftseinheit - für Hinweise in der Auswahl, ohne die
/// ganze Meldung zu laden.
/// </summary>
public sealed class AktiveMeldungInfoDto
{
    public Guid Id { get; set; }

    /// <summary>Aktenzeichen bzw. Steuernummer der Meldung.</summary>
    public string? Nummer { get; set; }

    public MeldungStatus Status { get; set; }

    public string Anzeige => $"Meldung {Nummer ?? "ohne Nummer"} ({Status.AnzeigeName()})";
}

// =============================================================================================
//  Grundsteuer A: Betrieb der Land- und Forstwirtschaft (Anlagen GW3 und GW3A)
// =============================================================================================

/// <summary>
/// Eine Nutzung eines Flurstücks (Anlage GW3, Zeilen je Flurstück). Ein Flurstück kann mehrere
/// Nutzungen tragen - etwa Ackerland und Hofstelle.
/// </summary>
public sealed class NutzungDto
{
    public NutzungsartLuF Art { get; set; } = NutzungsartLuF.Landwirtschaft;

    /// <summary>Fläche dieser Nutzung in m² (ELSTER führt sie als ha/a/m²).</summary>
    public decimal? FlaecheM2 { get; set; }

    /// <summary>Ertragsmesszahl - nur bei landwirtschaftlicher Nutzung.</summary>
    public int? Ertragsmesszahl { get; set; }

    /// <summary>Bruttogrundfläche der Wirtschaftsgebäude in m² (nur bei Wirtschaftsgebäuden).</summary>
    public decimal? BruttogrundflaecheM2 { get; set; }

    /// <summary>Durchflussmenge in l/s - nur bei Wasserflächen mit fließendem Gewässer.</summary>
    public decimal? DurchflussmengeLProSekunde { get; set; }

    public string Anzeige => $"{Art.AnzeigeName()}: {FlaecheM2:0} m²";
}

/// <summary>
/// Angaben zum Betrieb der Land- und Forstwirtschaft (Anlage GW3A): Flächenausstattung und
/// Tierbestand. Alle Flächen in m²; ELSTER rechnet sie in ha/a/m² um.
/// </summary>
public sealed class LandwirtschaftDto
{
    /// <summary>Eigentumsflächen des Betriebs.</summary>
    public decimal? EigentumsflaecheM2 { get; set; }

    /// <summary>abzüglich verpachteter Flächen.</summary>
    public decimal? VerpachteteFlaecheM2 { get; set; }

    /// <summary>zuzüglich zugepachteter Flächen.</summary>
    public decimal? ZugepachteteFlaecheM2 { get; set; }

    /// <summary>Tierbestand je Tierart (durchschnittlicher Bestand, Erzeugung, Zukauf).</summary>
    public List<TierbestandDto> Tierbestand { get; set; } = new();

    /// <summary>Selbstbewirtschaftete Fläche: Eigentum − verpachtet + zugepachtet.</summary>
    public decimal? SelbstbewirtschaftetM2 =>
        EigentumsflaecheM2 is null && ZugepachteteFlaecheM2 is null && VerpachteteFlaecheM2 is null
            ? null
            : (EigentumsflaecheM2 ?? 0m) - (VerpachteteFlaecheM2 ?? 0m) + (ZugepachteteFlaecheM2 ?? 0m);
}

/// <summary>Anzahl Tiere einer Art.</summary>
public sealed class TierbestandDto
{
    public TierartLuF Art { get; set; } = TierartLuF.Kuehe;
    public int Anzahl { get; set; }
}
