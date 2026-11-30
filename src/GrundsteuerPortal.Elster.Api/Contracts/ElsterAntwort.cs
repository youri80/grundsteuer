namespace GrundsteuerPortal.Elster.Api.Contracts;

/// <summary>Antwort der API auf Prüfung oder Übermittlung (Vertrag v1).</summary>
public sealed class ElsterAntwort
{
    /// <summary>Kennung des Vorgangs in der API. Im Portal zur Meldung speichern.</summary>
    public string? VorgangsId { get; set; }

    public Guid ClientReferenz { get; set; }

    /// <summary>ELSTER-Datenart, z. B. GrundsteuerHE. Von der API aus dem Bundesland abgeleitet.</summary>
    public string? DatenArt { get; set; }

    /// <summary>Angenommen, Uebermittelt, InPruefung, Festgestellt, Fehlgeschlagen, Storniert.</summary>
    public string Status { get; set; } = "Angenommen";

    public QuittungAntwort? Quittung { get; set; }

    /// <summary>Fachlich nicht abbildbare Angaben - kein Fehler, aber vor dem Absenden zu sehen.</summary>
    public List<ElsterFeldHinweis> Hinweise { get; set; } = new();

    /// <summary>Ablehnungsgründe. Ist die Liste gefüllt, wurde nichts übermittelt.</summary>
    public List<ElsterFeldHinweis> Fehler { get; set; } = new();

    /// <summary>Maschinenlesbarer Gesamtfehler, z. B. ERIC_NICHT_KONFIGURIERT, BUNDESLAND_UNBEKANNT.</summary>
    public string? Code { get; set; }

    /// <summary>Erzeugtes XML - nur beim Prüfaufruf bzw. mit ?mitXml=true (enthält den Steuerfall).</summary>
    public string? Xml { get; set; }

    /// <summary>Version der ERiC-Schnittstelle, mit der das XML erzeugt wurde.</summary>
    public string? EricVersion { get; set; } = "56.0";

    public bool IstErfolg => Fehler.Count == 0;
}

public sealed class QuittungAntwort
{
    public string? Referenz { get; set; }
    public DateTime? UebermitteltAm { get; set; }
    public decimal? FestgestellterMessbetrag { get; set; }
    public DateTime? MessbescheidAm { get; set; }
}

/// <summary>Ein Hinweis oder Fehler zu genau einem Feld - die Oberfläche setzt ihn dort ab.</summary>
public sealed class ElsterFeldHinweis
{
    /// <summary>Pfad im Auftrag, z. B. "grundstueck.flurstuecke[0].flaecheM2".</summary>
    public string? Feld { get; set; }

    /// <summary>ELSTER-Feldkennung, falls der Fehler aus dem Schema kommt (z. B. E7403011).</summary>
    public string? ECode { get; set; }

    public string Meldung { get; set; } = string.Empty;

    /// <summary>Hinweis, Warnung oder Fehler.</summary>
    public string Schwere { get; set; } = "Fehler";
}
