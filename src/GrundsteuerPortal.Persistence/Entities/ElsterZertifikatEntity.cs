namespace GrundsteuerPortal.Persistence.Entities;

/// <summary>
/// Das für die ELSTER-Übermittlung hinterlegte Zertifikat (PKCS#12, inklusive privatem Schlüssel)
/// samt PIN.
///
/// <b>Beide Werte liegen ausschließlich als AES-GCM-Chiffrat vor.</b> Die Klartextfelder einer
/// .pfx-Datei und die PIN werden nie in dieser Tabelle abgelegt (siehe
/// <c>ZertifikatVerschluesselung</c>). Die Metadaten (Subject, Aussteller, Gültigkeit,
/// Fingerprint) dienen nur der Anzeige.
///
/// Es gibt bewusst <b>eine</b> Zeile: das Übermittlungszertifikat der Installation. Ein zweites
/// Zertifikat (z. B. für eine andere Organisation) braucht eine eigene Installation mit eigener
/// Datenbank und eigenem Volume.
/// </summary>
public class ElsterZertifikatEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Verschlüsselter Inhalt der .pfx/.p12-Datei.</summary>
    public byte[] PfxVerschluesselt { get; set; } = Array.Empty<byte>();

    /// <summary>Verschlüsselte PIN (UTF-8, AES-GCM).</summary>
    public byte[] PinVerschluesselt { get; set; } = Array.Empty<byte>();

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
