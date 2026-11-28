using System.Security.Cryptography;
using System.Text;

namespace GrundsteuerPortal.Persistence.Security;

/// <summary>
/// Verschlüsselt das ELSTER-Zertifikat (PKCS#12 mit privatem Schlüssel) und die zugehörige PIN
/// für die Ablage in der SQLite-Datei.
///
/// Warum: Eine .pfx-Datei enthält den <b>privaten Schlüssel</b>, mit dem Erklärungen signiert
/// werden. Sie darf - genau wie die PIN - nicht im Klartext auf der Platte liegen. Die Datenbank
/// hält deshalb nur AES-256-GCM-Chiffrat; der Schlüssel kommt aus der Konfiguration
/// (<c>Datenbank:ZertifikatMasterKey</c>, im Container <c>Datenbank__ZertifikatMasterKey</c>).
///
/// Format je Wert: <c>[12 Byte Nonce][16 Byte Tag][Chiffrat]</c>. Der Nonce ist zufällig und
/// wird mitgespeichert; das Tag erkennt Manipulationen an der Datei.
///
/// Grenze dieser Lösung (bewusst): Wer den Master-Key <b>und</b> die Datenbankdatei hat, kann
/// das Zertifikat benutzen. Das ist bei einem Server-Portal unvermeidlich, wenn es ohne
/// Nutzerinteraktion übermitteln soll. Der Master-Key gehört daher in ein Secret (nicht ins
/// Image) und muss von der Datenbank getrennt aufbewahrt werden.
/// </summary>
public static class ZertifikatVerschluesselung
{
    private const int NonceGroesse = 12; // AES-GCM-Standard
    private const int TagGroesse = 16;

    /// <summary>
    /// Master-Key als Konfigurationswert. Wird beim Start gesetzt; ein leerer Wert deaktiviert
    /// das Hinterlegen von Zertifikaten mit klarer Meldung, statt im Klartext zu speichern.
    /// </summary>
    public static string? MasterKey { get; set; }

    public static bool IstKonfiguriert => !string.IsNullOrWhiteSpace(MasterKey);

    /// <summary>Verschlüsselt Klartext-Bytes. Wirft, wenn kein Master-Key konfiguriert ist.</summary>
    public static byte[] Verschluesseln(byte[] klartext)
    {
        ArgumentNullException.ThrowIfNull(klartext);
        var schluessel = Schluessel();
        var nonce = RandomNumberGenerator.GetBytes(NonceGroesse);
        var chiffrat = new byte[klartext.Length];
        var tag = new byte[TagGroesse];

        using var aes = new AesGcm(schluessel, TagGroesse);
        aes.Encrypt(nonce, klartext, chiffrat, tag);

        var ergebnis = new byte[NonceGroesse + TagGroesse + chiffrat.Length];
        nonce.CopyTo(ergebnis, 0);
        tag.CopyTo(ergebnis, NonceGroesse);
        chiffrat.CopyTo(ergebnis, NonceGroesse + TagGroesse);
        return ergebnis;
    }

    /// <summary>Entschlüsselt einen mit <see cref="Verschluesseln"/> erzeugten Wert.</summary>
    public static byte[] Entschluesseln(byte[] geheim)
    {
        ArgumentNullException.ThrowIfNull(geheim);
        if (geheim.Length < NonceGroesse + TagGroesse)
            throw new CryptographicException("Der gespeicherte Wert ist zu kurz für ein AES-GCM-Chiffrat.");

        var schluessel = Schluessel();
        var nonce = geheim.AsSpan(0, NonceGroesse);
        var tag = geheim.AsSpan(NonceGroesse, TagGroesse);
        var chiffrat = geheim.AsSpan(NonceGroesse + TagGroesse);
        var klartext = new byte[chiffrat.Length];

        using var aes = new AesGcm(schluessel, TagGroesse);
        aes.Decrypt(nonce, chiffrat, tag, klartext);
        return klartext;
    }

    /// <summary>Verschlüsselt die PIN (UTF-8) und liefert das Chiffrat.</summary>
    public static byte[] VerschluesselePin(string pin) =>
        Verschluesseln(Encoding.UTF8.GetBytes(pin));

    /// <summary>Entschlüsselt eine gespeicherte PIN.</summary>
    public static string EntschluesselePin(byte[] geheim) =>
        Encoding.UTF8.GetString(Entschluesseln(geheim));

    private static byte[] Schluessel()
    {
        if (!IstKonfiguriert)
            throw new InvalidOperationException(
                "Kein Zertifikat-Master-Key konfiguriert (Datenbank:ZertifikatMasterKey). "
                + "Ohne Schlüssel darf kein Zertifikat gespeichert werden.");

        var roh = MasterKey!.Trim();

        // Bevorzugt: ein 32-Byte-Wert als Base64 (z. B. `openssl rand -base64 32`).
        try
        {
            var bytes = Convert.FromBase64String(roh);
            if (bytes.Length == 32) return bytes;
        }
        catch (FormatException)
        {
            // Kein Base64 - dann als Passphrase über SHA-256 ableiten.
        }

        if (roh.Length < 16)
            throw new InvalidOperationException(
                "Der Zertifikat-Master-Key ist zu kurz. Bitte 32 Byte Base64 "
                + "(openssl rand -base64 32) oder eine Passphrase mit mindestens 16 Zeichen verwenden.");

        return SHA256.HashData(Encoding.UTF8.GetBytes(roh));
    }
}
