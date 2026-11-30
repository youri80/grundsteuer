using System.Xml.Linq;

namespace GrundsteuerPortal.Core.Elster;

/// <summary>
/// Steuernde Angaben für den XML-Aufbau, die nicht aus der Meldung selbst kommen:
/// Herstellerkennung, Testmerker und die Wahl zwischen Steuernummer und Aktenzeichen.
/// </summary>
public sealed class ElsterXmlOptionen
{
    /// <summary>Hersteller-ID aus der ELSTER-Entwicklervereinbarung. 74931 ist die Test-ID von ERiC.</summary>
    public string HerstellerId { get; init; } = "74931";

    /// <summary>Produktname und -version, wie sie im Nutzdatenkopf an das Finanzamt gemeldet werden.</summary>
    public string ProduktName { get; init; } = "GrundsteuerPortal";
    public string ProduktVersion { get; init; } = "1.0/0";

    /// <summary>Name des Datenlieferanten (erscheint in der Eingangsbestätigung).</summary>
    public string DatenLieferant { get; init; } = "GrundsteuerPortal";

    /// <summary>Testmerker für Testübermittlungen (z. B. 700000004). <c>null</c> = Echtfall.</summary>
    public string? Testmerker { get; init; }

    /// <summary>Copyright-Vermerk im Vorsatz. Bei Eigenerstellung leer lassen.</summary>
    public string? Copyright { get; init; }

    /// <summary>
    /// Grund der Feststellung (1 Hauptfeststellung, 2 Nachfeststellung, 3 Artfortschreibung,
    /// 4 Wertfortschreibung, 5 Art- und Wertfortschreibung). Bleibt leer, dann wird er aus der
    /// Erklärungsart abgeleitet - was bei Nach- und Fortschreibungen nicht immer passt.
    /// </summary>
    public string? GrundDerFeststellung { get; init; }

    /// <summary>Optionale Nutzdaten-Ticketnummer (Eindeutigkeit je Übermittlung). Leer = neue GUID.</summary>
    public string? NutzdatenTicket { get; init; }

    /// <summary>Jahr des Hauptfeststellungszeitpunkts, wenn die Meldung keines trägt (Vorgabe 2022).</summary>
    public int ZeitraumFallback { get; init; } = 2022;
}

/// <summary>Ergebnis des XML-Aufbaus: das Dokument plus alles, was nicht abgebildet werden konnte.</summary>
public sealed class ElsterXmlErgebnis
{
    public ElsterXmlErgebnis(XDocument dokument, string datenArt, string fachNamespace,
        IReadOnlyList<string> hinweise)
    {
        Dokument = dokument;
        DatenArt = datenArt;
        FachNamespace = fachNamespace;
        Hinweise = hinweise;
    }

    public XDocument Dokument { get; }

    /// <summary>ELSTER-Datenart, z. B. Grundsteuerwert oder GrundsteuerHE.</summary>
    public string DatenArt { get; }

    /// <summary>XML-Namespace der Fachdaten (je Datenart verschieden).</summary>
    public string FachNamespace { get; }

    /// <summary>
    /// Felder der Meldung, für die das Schema kein Gegenstück hat oder die nur unvollständig
    /// abgebildet werden konnten. Die UI zeigt sie vor der Übermittlung an.
    /// </summary>
    public IReadOnlyList<string> Hinweise { get; }

    /// <summary>Das vollständige XML als Zeichenkette (UTF-8-Deklaration, eingerückt).</summary>
    public string Xml => Dokument.Declaration + Environment.NewLine +
                         Dokument.ToString(SaveOptions.None);
}
