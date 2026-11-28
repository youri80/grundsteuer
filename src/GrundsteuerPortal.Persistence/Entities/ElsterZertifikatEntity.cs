namespace GrundsteuerPortal.Persistence.Entities;

/// <summary>
/// Das für die ELSTER-Übermittlung hinterlegte Zertifikat (PKCS#12, inklusive privatem Schlüssel).
///
/// <b>Nur das Zertifikat wird gespeichert - und zwar ausschließlich als AES-GCM-Chiffrat.</b>
/// Die zugehörige PIN wird bewusst <b>nicht</b> persistiert: sie wird bei jeder Übermittlung vom
/// Anwender eingegeben und bleibt nur im Speicher (siehe <c>GrundsteuerFormularSitzung</c>).
/// Damit kann niemand allein mit Master-Key und Datenbankdatei Erklärungen signieren.
///
/// Die Metadaten (Subject, Aussteller, Gültigkeit, Fingerprint) dienen nur der Anzeige.
/// Es gibt bewusst <b>eine</b> Zeile: das Übermittlungszertifikat der Installation.
/// </summary>
public class ElsterZertifikatEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Verschlüsselter Inhalt der .pfx/.p12-Datei.</summary>
    public byte[] PfxVerschluesselt { get; set; } = Array.Empty<byte>();

    /// <summary>Subject des Zertifikats (Anzeige).</summary>
    public string? Subject { get; set; }

    /// <summary>Aussteller (Anzeige).</summary>
    public string? Aussteller { get; set; }

    /// <summary>Gültig bis (UTC).</summary>
    public DateTime? GueltigBis { get; set; }

    /// <summary>SHA-1-Fingerabdruck (Anzeige/Wiedererkennung).</summary>
    public string? Fingerprint { get; set; }

    /// <summary>Enthält die Datei den privaten Schlüssel?</summary>
    public bool HatPrivatenSchluessel { get; set; }

    public DateTime HinterlegtAm { get; set; } = DateTime.UtcNow;
    public DateTime ZuletztGeaendertAm { get; set; } = DateTime.UtcNow;
}
