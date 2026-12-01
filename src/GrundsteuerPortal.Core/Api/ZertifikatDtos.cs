namespace GrundsteuerPortal.Core.Api;

/// <summary>
/// Metadaten eines hinterlegten ELSTER-Übermittlungszertifikats. Enthält bewusst <b>keine</b>
/// sensiblen Werte: weder die Zertifikatsdatei (PFX) noch die PIN verlassen die Persistenzschicht
/// in Klartext. Die Oberfläche zeigt nur, was zur Wiedererkennung nötig ist.
/// </summary>
public sealed class ZertifikatInfoDto
{
    /// <summary>Gibt es überhaupt ein hinterlegtes Zertifikat?</summary>
    public bool Vorhanden { get; set; }

    /// <summary>
    /// Lässt sich der gespeicherte Inhalt mit dem aktuellen Master-Key entschlüsseln? Nach einem
    /// Keywechsel bleibt das Zertifikat vorhanden, ist aber für die Übermittlung unbrauchbar.
    /// </summary>
    public bool Lesbar { get; set; }

    /// <summary>Subject des Zertifikats (z. B. "CN=Max Mustermann, O=...").
    public string? Subject { get; set; }

    /// <summary>Aussteller (in der Regel die ELSTER-Zertifizierungsstelle).</summary>
    public string? Aussteller { get; set; }

    /// <summary>Gültig bis (UTC).</summary>
    public DateTime? GueltigBis { get; set; }

    /// <summary>SHA-1-Fingerabdruck zur Wiedererkennung.</summary>
    public string? Fingerprint { get; set; }

    /// <summary>Enthält das Zertifikat den privaten Schlüssel? (Nur dann ist eine Übermittlung möglich.)</summary>
    public bool HatPrivatenSchluessel { get; set; }

    /// <summary>Zeitpunkt der Hinterlegung (UTC).</summary>
    public DateTime? HinterlegtAm { get; set; }

    /// <summary>Ist das Zertifikat zum angegebenen Zeitpunkt noch gültig?</summary>
    public bool IstGueltig => Vorhanden && GueltigBis is { } bis && bis > DateTime.UtcNow;
}

/// <summary>
/// Eingabe zum Hinterlegen eines Zertifikats: die rohe PKCS#12-Datei (.pfx/.p12) und die PIN.
/// Beides wird nur im Speicher verarbeitet und verschlüsselt persistiert.
/// </summary>
public sealed class ZertifikatUploadDto
{
    /// <summary>Inhalt der .pfx/.p12-Datei (bereits als Bytes gelesen).</summary>
    public byte[] PfxBytes { get; set; } = Array.Empty<byte>();

    /// <summary>PIN/Passwort der Zertifikatsdatei.</summary>
    public string Pin { get; set; } = string.Empty;
}

/// <summary>
/// Das entschlüsselte Zertifikat <b>für einen einzelnen Übermittlungsaufruf</b>. Die PIN kommt vom
/// Anwender (nicht aus der Datenbank) und wird nur im Speicher gehalten; das Objekt wird nach dem
/// Aufruf verworfen.
/// </summary>
public sealed class ElsterZertifikatDto
{
    public byte[] PfxBytes { get; set; } = Array.Empty<byte>();
    public string Pin { get; set; } = string.Empty;
}
