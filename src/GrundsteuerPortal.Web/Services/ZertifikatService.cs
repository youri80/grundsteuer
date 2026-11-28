using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Persistence.Abstractions;
using GrundsteuerPortal.Persistence.Security;

namespace GrundsteuerPortal.Web.Services;

/// <summary>
/// Fassade für das ELSTER-Übermittlungszertifikat: Hinterlegen, Anzeigen und Entfernen.
/// Die Prüfung von PFX und PIN sowie die Verschlüsselung liegen im Persistence-Repository;
/// diese Klasse reicht nur durch und meldet, ob das Feature überhaupt konfiguriert ist.
/// </summary>
public sealed class ZertifikatService
{
    private readonly IGrundsteuerRepository _repo;
    private readonly ILogger<ZertifikatService> _logger;

    public ZertifikatService(IGrundsteuerRepository repo, ILogger<ZertifikatService> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    /// <summary>Ist ein Master-Key konfiguriert? Ohne ihn kann kein Zertifikat hinterlegt werden.</summary>
    public static bool IstKonfiguriert => ZertifikatVerschluesselung.IstKonfiguriert;

    public async Task<ZertifikatInfoDto?> GetInfoAsync(CancellationToken ct = default) =>
        await _repo.GetZertifikatInfoAsync(ct);

    public async Task<ApiResponse> HinterlegeAsync(byte[] pfxBytes, string pin,
        CancellationToken ct = default)
    {
        if (pfxBytes.Length == 0)
            return ApiResponse.Fehler("Bitte eine .pfx/.p12-Datei auswählen.", "KEINE_DATEI");

        var antwort = await _repo.SpeichereZertifikatAsync(new ZertifikatUploadDto
        {
            PfxBytes = pfxBytes,
            Pin = pin
        }, ct);

        if (!antwort.Erfolg)
            _logger.LogWarning("Zertifikat nicht hinterlegt: {Code}", antwort.FehlerCode);

        return antwort;
    }

    public async Task<bool> LoeschenAsync(CancellationToken ct = default) =>
        await _repo.LoescheZertifikatAsync(ct);
}
