using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Persistence;
using GrundsteuerPortal.Persistence.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace GrundsteuerPortal.Tests;

/// <summary>
/// Tests für das ELSTER-Übermittlungszertifikat: AES-GCM-Verschlüsselung, PFX-/PIN-Prüfung und
/// die verschlüsselte Ablage im Repository.
/// </summary>
public class ZertifikatTests : PersistenzTestBasis
{
    // Ein fester, gültiger 32-Byte-Master-Key für die Testläufe. Statisch, weil die
    // Verschlüsselungsklasse den Schlüssel applikationsweit hält; andere Tests nutzen ihn nicht.
    private static readonly string TestKey = Convert.ToBase64String(
        Enumerable.Range(0, 32).Select(i => (byte)(i + 1)).ToArray());

    static ZertifikatTests() => ZertifikatVerschluesselung.MasterKey = TestKey;

    // -----------------------------------------------------------------------------------------
    //  Verschlüsselung
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void Verschluesselung_RoundTrip_LiefertOriginal()
    {
        var klartext = System.Text.Encoding.UTF8.GetBytes("Ein sehr geheimes Zertifikat mit Umlauten: äöüß");

        var chiffrat = ZertifikatVerschluesselung.Verschluesseln(klartext);
        var zurueck = ZertifikatVerschluesselung.Entschluesseln(chiffrat);

        Assert.Equal(klartext, zurueck);
        Assert.NotEqual(klartext, chiffrat); // wirklich verschlüsselt
    }

    [Fact]
    public void Verschluesselung_ZweiLaeufe_LiefernUnterschiedlicheChiffrate()
    {
        var klartext = new byte[] { 1, 2, 3, 4 };
        var a = ZertifikatVerschluesselung.Verschluesseln(klartext);
        var b = ZertifikatVerschluesselung.Verschluesseln(klartext);

        // Zufälliger Nonce: gleicher Klartext ergibt unterschiedliche Chiffrate.
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Verschluesselung_ManipuliertesChiffrat_WirdErkannt()
    {
        var chiffrat = ZertifikatVerschluesselung.Verschluesseln(new byte[] { 1, 2, 3 });
        chiffrat[^1] ^= 0xFF; // letztes Byte verändern

        Assert.ThrowsAny<CryptographicException>(() => ZertifikatVerschluesselung.Entschluesseln(chiffrat));
    }

    // -----------------------------------------------------------------------------------------
    //  PFX-/PIN-Prüfung
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void Pruefer_MitRichtigerPin_ErkenntGueltigesZertifikat()
    {
        var (pfx, pin) = ErzeugeZertifikat("1234");

        var ergebnis = ZertifikatPruefer.Pruefe(pfx, pin);

        Assert.True(ergebnis.Erfolg, ergebnis.Fehler);
        Assert.NotNull(ergebnis.Info);
        Assert.True(ergebnis.Info!.HatPrivatenSchluessel);
        Assert.Contains("Testuser", ergebnis.Info.Subject);
    }

    [Fact]
    public void Pruefer_MitFalscherPin_LiefertFehler()
    {
        var (pfx, _) = ErzeugeZertifikat("1234");

        var ergebnis = ZertifikatPruefer.Pruefe(pfx, "falsch");

        Assert.False(ergebnis.Erfolg);
        Assert.NotNull(ergebnis.Fehler);
    }

    [Fact]
    public void Pruefer_LeereDatei_LiefertFehler()
    {
        var ergebnis = ZertifikatPruefer.Pruefe(Array.Empty<byte>(), "1234");
        Assert.False(ergebnis.Erfolg);
    }

    // -----------------------------------------------------------------------------------------
    //  Repository: verschlüsselte Ablage
    // -----------------------------------------------------------------------------------------

    [Fact]
    public async Task Repository_SpeichertUndLaedtZertifikat()
    {
        await Repo.InitialisierenAsync();
        var (pfx, pin) = ErzeugeZertifikat("1234");

        var antwort = await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto
        {
            PfxBytes = pfx,
            Pin = pin
        });

        Assert.True(antwort.Erfolg, antwort.Meldung);

        var info = await Repo.GetZertifikatInfoAsync();
        Assert.NotNull(info);
        Assert.True(info!.Vorhanden);
        Assert.Contains("Testuser", info.Subject);

        // Die Rohdaten dürfen NICHT im Klartext in der Tabelle liegen.
        var entity = await Db.ElsterZertifikate.AsNoTracking().FirstAsync();
        Assert.False(entity.PfxVerschluesselt.SequenceEqual(pfx));

        // Für die Übermittlung lässt sich das Zertifikat wieder entschlüsseln.
        var pfxZurueck = await Repo.GetZertifikatPfxAsync();
        Assert.NotNull(pfxZurueck);
        Assert.Equal(pfx, pfxZurueck);
    }

    [Fact]
    public async Task Repository_ZertifikatUeberlebtEinenNeuenKontext()
    {
        await Repo.InitialisierenAsync();
        var (pfx, pin) = ErzeugeZertifikat("1234");
        Assert.True((await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto
        {
            PfxBytes = pfx,
            Pin = pin
        })).Erfolg);

        // Neuer DbContext auf derselben Datei - entspricht dem Neuladen nach einem Neustart.
        var verbindung = Db.Database.GetConnectionString()!;
        var optionen = new DbContextOptionsBuilder<GrundsteuerDbContext>().UseSqlite(verbindung).Options;
        await using var zweiterContext = new GrundsteuerDbContext(optionen);
        var zweitesRepo = new GrundsteuerRepository(zweiterContext, NullLogger<GrundsteuerRepository>.Instance);

        var info = await zweitesRepo.GetZertifikatInfoAsync();
        Assert.NotNull(info);
        Assert.True(info!.Vorhanden);
        Assert.Equal(pfx, await zweitesRepo.GetZertifikatPfxAsync());
    }

    [Fact]
    public async Task Bestandsdatenbank_OhneZertifikatstabelle_WirdNachgezogen()
    {
        await Repo.InitialisierenAsync();

        // Bestand simulieren: die Tabelle existiert noch nicht.
        await Db.Database.ExecuteSqlRawAsync("DROP TABLE \"ElsterZertifikate\"");

        await Repo.InitialisierenAsync();

        var (pfx, pin) = ErzeugeZertifikat("1234");
        var antwort = await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto
        {
            PfxBytes = pfx,
            Pin = pin
        });

        Assert.True(antwort.Erfolg, $"{antwort.FehlerCode}: {antwort.Meldung}");
        Assert.True((await Repo.GetZertifikatInfoAsync())!.Vorhanden);
    }

    [Fact]
    public async Task Bestandsdatenbank_MitAlterZertifikatstabelle_BekommtFehlendeSpalten()
    {
        await Repo.InitialisierenAsync();

        // Alte Tabelle ohne die später ergänzten Spalten.
        await Db.Database.ExecuteSqlRawAsync("DROP TABLE \"ElsterZertifikate\"");
        await Db.Database.ExecuteSqlRawAsync(
            "CREATE TABLE \"ElsterZertifikate\" (\"Id\" TEXT NOT NULL PRIMARY KEY, \"Subject\" TEXT NULL)");

        await Repo.InitialisierenAsync();

        var (pfx, pin) = ErzeugeZertifikat("1234");
        var antwort = await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto
        {
            PfxBytes = pfx,
            Pin = pin
        });

        Assert.True(antwort.Erfolg, $"{antwort.FehlerCode}: {antwort.Meldung}");
        Assert.Equal(pfx, await Repo.GetZertifikatPfxAsync());
    }

    [Fact]
    public async Task Zertifikat_NachKeyWechsel_BleibtVorhandenAberNichtLesbar()
    {
        await Repo.InitialisierenAsync();
        var urspruenglicherKey = ZertifikatVerschluesselung.MasterKey;
        try
        {
            var (pfx, pin) = ErzeugeZertifikat("1234");
            Assert.True((await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto
            {
                PfxBytes = pfx,
                Pin = pin
            })).Erfolg);

            // Neuer Master-Key (z. B. neues Secret beim Deployment).
            ZertifikatVerschluesselung.MasterKey =
                Convert.ToBase64String(Enumerable.Repeat((byte)7, 32).ToArray());

            // Die Info bleibt lesbar (keine Entschlüsselung), das PFX nicht mehr.
            var info = await Repo.GetZertifikatInfoAsync();
            Assert.True(info!.Vorhanden);
            Assert.False(info.Lesbar);
            Assert.Null(await Repo.GetZertifikatPfxAsync());
        }
        finally
        {
            ZertifikatVerschluesselung.MasterKey = urspruenglicherKey;
        }
    }

    [Fact]
    public async Task Repository_FalschePin_SpeichertNichts()
    {
        await Repo.InitialisierenAsync();
        var (pfx, _) = ErzeugeZertifikat("1234");

        var antwort = await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto
        {
            PfxBytes = pfx,
            Pin = "falsch"
        });

        Assert.False(antwort.Erfolg);
        Assert.Equal(0, await Db.ElsterZertifikate.CountAsync());
    }

    [Fact]
    public async Task Repository_ErsetztVorhandenesZertifikat()
    {
        await Repo.InitialisierenAsync();
        var (pfx1, pin1) = ErzeugeZertifikat("1111");
        var (pfx2, pin2) = ErzeugeZertifikat("2222");

        await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto { PfxBytes = pfx1, Pin = pin1 });
        await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto { PfxBytes = pfx2, Pin = pin2 });

        Assert.Equal(1, await Db.ElsterZertifikate.CountAsync());

        var pfxZurueck = await Repo.GetZertifikatPfxAsync();
        Assert.Equal(pfx2, pfxZurueck);
    }

    [Fact]
    public async Task Repository_Loeschen_EntferntZertifikat()
    {
        await Repo.InitialisierenAsync();
        var (pfx, pin) = ErzeugeZertifikat("1234");
        await Repo.SpeichereZertifikatAsync(new ZertifikatUploadDto { PfxBytes = pfx, Pin = pin });

        Assert.True(await Repo.LoescheZertifikatAsync());
        Assert.False(await Repo.LoescheZertifikatAsync()); // zweites Mal: nichts mehr da
        Assert.Null(await Repo.GetZertifikatInfoAsync());
    }

    // -----------------------------------------------------------------------------------------
    //  Übermittlung: Zertifikat ist Pflicht
    // -----------------------------------------------------------------------------------------

    [Fact]
    public async Task Uebermittlung_OhneZertifikat_WirdAbgelehnt()
    {
        var mock = new MockGrundsteuerApiService();
        // Die Seed-Meldung des Mocks ist vollständig und übermittlungsfähig.
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var antwort = await mock.SubmitToElsterAsync(id);

        Assert.False(antwort.Erfolg);
        Assert.Equal("ZERTIFIKAT_FEHLT", antwort.FehlerCode);
    }

    [Fact]
    public async Task Uebermittlung_MitZertifikat_IstErfolgreich()
    {
        var mock = new MockGrundsteuerApiService();
        var dto = BeispielMeldung();
        // Gültige IdNr (Prüfziffer), sonst lehnt der Validator die Meldung ab.
        dto.Eigentuemer[0].IdNummer = "02476291358";
        var gespeichert = await mock.SaveDraftAsync(dto);
        Assert.True(gespeichert.Erfolg, gespeichert.Meldung);

        var antwort = await mock.SubmitToElsterAsync(dto.Id, new ElsterZertifikatDto
        {
            PfxBytes = new byte[] { 1, 2, 3 },
            Pin = "1234"
        });

        Assert.True(antwort.Erfolg, antwort.Meldung);
    }

    // -----------------------------------------------------------------------------------------
    private static (byte[] pfx, string pin) ErzeugeZertifikat(string pin)
    {
        using var rsa = RSA.Create(2048);
        var anfrage = new CertificateRequest(
            "CN=Testuser, O=GrundsteuerPortal, C=DE", rsa, HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        using var zertifikat = anfrage.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));

        return (zertifikat.Export(X509ContentType.Pfx, pin), pin);
    }
}
