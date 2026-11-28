using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using GrundsteuerPortal.Core.Api;

namespace GrundsteuerPortal.Persistence.Security;

/// <summary>
/// Prüft eine hochgeladene PKCS#12-Datei (.pfx/.p12) samt PIN und liest die Anzeige-Metadaten.
///
/// Die Datei wird mit <see cref="X509KeyStorageFlags.EphemeralKeySet"/> geladen: der private
/// Schlüssel bleibt dann im Speicher und wird <b>nicht</b> in einen Schlüsselbund auf der Platte
/// geschrieben. Das ist auf Linux/Containern der einzige verlässliche Weg, den Schlüssel nicht
/// versehentlich dauerhaft abzulegen.
///
/// Die PIN-Prüfung ist die eigentliche Validierung: stimmt sie nicht, wirft das Laden eine
/// <see cref="CryptographicException"/>.
/// </summary>
public static class ZertifikatPruefer
{
    /// <summary>Ergebnis einer Prüfung: entweder gültig mit Metadaten oder ungültig mit Grund.</summary>
    public readonly record struct Ergebnis(bool Erfolg, ZertifikatInfoDto? Info, string? Fehler);

    public static Ergebnis Pruefe(byte[] pfxBytes, string? pin)
    {
        if (pfxBytes is null || pfxBytes.Length == 0)
            return new Ergebnis(false, null, "Die Zertifikatsdatei ist leer.");

        if (string.IsNullOrEmpty(pin))
            return new Ergebnis(false, null, "Bitte die PIN der Zertifikatsdatei angeben.");

        try
        {
            using var zertifikat = X509CertificateLoader.LoadPkcs12(
                pfxBytes, pin, X509KeyStorageFlags.EphemeralKeySet);

            var info = new ZertifikatInfoDto
            {
                Vorhanden = true,
                Subject = zertifikat.Subject,
                Aussteller = zertifikat.Issuer,
                GueltigBis = zertifikat.NotAfter.ToUniversalTime(),
                Fingerprint = zertifikat.Thumbprint,
                HatPrivatenSchluessel = zertifikat.HasPrivateKey
            };

            if (!zertifikat.HasPrivateKey)
                return new Ergebnis(false, info,
                    "Das Zertifikat enthält keinen privaten Schlüssel. Für die Übermittlung wird "
                    + "eine Datei mit Schlüssel benötigt (Export mit privatem Schlüssel).");

            if (zertifikat.NotAfter.ToUniversalTime() <= DateTime.UtcNow)
                return new Ergebnis(false, info,
                    $"Das Zertifikat ist am {zertifikat.NotAfter:dd.MM.yyyy} abgelaufen.");

            return new Ergebnis(true, info, null);
        }
        catch (CryptographicException)
        {
            // Falsche PIN oder beschädigte/verschlüsselte Datei - bewusst nicht unterscheiden,
            // um kein Orakel über die PIN zu bauen.
            return new Ergebnis(false, null,
                "Die Zertifikatsdatei konnte mit dieser PIN nicht geöffnet werden. "
                + "Bitte PIN prüfen oder eine gültige .pfx/.p12-Datei auswählen.");
        }
    }
}
