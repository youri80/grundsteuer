using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Persistence.Abstractions;

namespace GrundsteuerPortal.Web.Services;

/// <summary>
/// Fassade für die wirtschaftseinheit-zentrischen Bestandsdaten: Personen (Master) und
/// Wirtschaftseinheiten (Bestand) samt der Erstellung einer Meldung aus einer Einheit.
///
/// Bewusst getrennt vom <see cref="GrundsteuerService"/>: dieser hier arbeitet ausschließlich
/// lokal (keine ELSTER-WebAPI). Die Meldung selbst bleibt im <see cref="GrundsteuerService"/>.
/// </summary>
public sealed class BestandsService
{
    private readonly IGrundsteuerRepository _repo;
    private readonly ILogger<BestandsService> _logger;

    public BestandsService(IGrundsteuerRepository repo, ILogger<BestandsService> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    // -----------------------------------------------------------------------------------------
    //  Personen
    // -----------------------------------------------------------------------------------------
    public Task<List<PersonUebersichtDto>> GetPersonenAsync(CancellationToken ct = default) =>
        _repo.GetPersonenAsync(ct);

    public Task<PersonDto?> GetPersonAsync(Guid id, CancellationToken ct = default) =>
        _repo.GetPersonAsync(id, ct);

    public Task<ApiResponse> SpeicherePersonAsync(PersonDto dto, CancellationToken ct = default) =>
        _repo.SpeicherePersonAsync(dto, ct);

    // -----------------------------------------------------------------------------------------
    //  Wirtschaftseinheiten
    // -----------------------------------------------------------------------------------------
    public Task<List<WirtschaftseinheitUebersichtDto>> GetWirtschaftseinheitenAsync(
        CancellationToken ct = default) => _repo.GetWirtschaftseinheitenAsync(ct);

    public Task<WirtschaftseinheitDto?> GetWirtschaftseinheitAsync(Guid id,
        CancellationToken ct = default) => _repo.GetWirtschaftseinheitAsync(id, ct);

    public Task<ApiResponse> SpeichereWirtschaftseinheitAsync(WirtschaftseinheitDto dto,
        CancellationToken ct = default) => _repo.SpeichereWirtschaftseinheitAsync(dto, ct);

    // -----------------------------------------------------------------------------------------
    //  Meldung aus einer Wirtschaftseinheit erzeugen (Snapshot)
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Baut aus einer Wirtschaftseinheit einen Meldungs-Entwurf als Snapshot, <b>ohne ihn zu
    /// speichern</b>. Der Wizard nutzt das, um Stammdaten, Flurstücke und Eigentümer zu
    /// übernehmen; die Meldung bleibt eine Neuanlage (Id leer).
    /// </summary>
    /// <param name="einheitId">Quelle.</param>
    /// <param name="meldendePersonId">
    /// Meldende Stelle; ohne Angabe wird der erste Eigentümer vorgeschlagen.
    /// </param>
    /// <returns>Der Entwurf oder eine verständliche Fehlermeldung.</returns>
    public async Task<(GrundsteuerMeldungDto? Meldung, string? Fehler)> ErzeugeEntwurfAusEinheitAsync(
        Guid einheitId, Guid? meldendePersonId = null, CancellationToken ct = default)
    {
        var einheit = await _repo.GetWirtschaftseinheitAsync(einheitId, ct);
        if (einheit is null)
            return (null, "Die Wirtschaftseinheit wurde nicht gefunden.");

        if (einheit.Status == EinheitStatus.Archiviert)
            return (null, "Eine archivierte Wirtschaftseinheit kann nicht gemeldet werden. "
                + "Bitte zuerst reaktivieren.");

        var aktiveMeldung = await _repo.GetAktiveMeldungAsync(einheitId, ct);
        if (aktiveMeldung is not null)
            return (null, "Zu dieser Wirtschaftseinheit existiert bereits eine aktive Meldung "
                + $"({aktiveMeldung.Anzeige}). Erst nach deren Abschluss ist eine weitere "
                + "Erklärung möglich.");

        // Meldende Stelle: die gewählte Person, sonst der erste Eigentümer.
        var personId = meldendePersonId
            ?? einheit.Eigentuemer.Select(z => z.PersonId).FirstOrDefault();
        if (personId == Guid.Empty)
            return (null, "Der Wirtschaftseinheit ist kein Eigentümer zugeordnet.");

        var meldendePerson = await _repo.GetPersonAsync(personId, ct);
        if (meldendePerson is null)
            return (null, "Die meldende Stelle wurde nicht gefunden.");

        // Snapshot: Einheit-Felder + Flurstücke übernehmen, dann die Eigentümer.
        var meldung = MeldungAusEinheit.Erzeuge(einheit, meldendePerson);

        var personen = new Dictionary<Guid, PersonDto>();
        foreach (var zuordnung in einheit.Eigentuemer)
        {
            if (personen.ContainsKey(zuordnung.PersonId)) continue;
            var person = await _repo.GetPersonAsync(zuordnung.PersonId, ct);
            if (person is not null) personen[zuordnung.PersonId] = person;
        }

        MeldungAusEinheit.UebernimmEigentuemer(meldung, einheit, personen);

        if (meldung.Eigentuemer.Count == 0)
            return (null, "Die Wirtschaftseinheit hat keinen Eigentümer. "
                + "Bitte zuerst einen Eigentümer zuordnen.");

        return (meldung, null);
    }

    /// <summary>
    /// Erzeugt eine neue Meldung als Snapshot aus einer Wirtschaftseinheit und speichert sie als
    /// Entwurf. Die meldende Stelle ist ein freier Personen-Verweis (auch Nicht-Eigentümer).
    /// </summary>
    public async Task<ApiResponse> ErstelleMeldungAsync(Guid einheitId, Guid meldendePersonId,
        CancellationToken ct = default)
    {
        var (meldung, fehler) = await ErzeugeEntwurfAusEinheitAsync(einheitId, meldendePersonId, ct);
        if (meldung is null)
            return ApiResponse.Fehler(fehler ?? "Die Meldung konnte nicht erzeugt werden.",
                "NICHT_MOEGLICH");

        var antwort = await _repo.SpeichernAsync(meldung, ct);
        if (antwort.Erfolg)
        {
            _logger.LogInformation("Meldung {Id} aus Wirtschaftseinheit {Einheit} erzeugt.",
                antwort.Id, einheitId);
        }

        return antwort;
    }
}
