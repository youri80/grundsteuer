using System.Collections.Concurrent;
using GrundsteuerPortal.Elster.Api.Contracts;

namespace GrundsteuerPortal.Elster.Api.Services;

/// <summary>
/// Ablage der Vorgänge und der Idempotenzschlüssel.
///
/// Vorerst im Arbeitsspeicher: ein Neustart verliert Vorgänge, und mehrere Instanzen teilen sich
/// nichts. Für den Betrieb kommt das in eine Tabelle (Vorgangs-ID, ClientReferenz, Status,
/// Quittung, XML) bzw. in einen verteilten Cache für die Schlüssel - siehe
/// <c>docs/konzept-elster-api.md</c>, Abschnitt 9.
/// </summary>
public sealed class VorgangsAblage
{
    private readonly ConcurrentDictionary<string, ElsterAntwort> _vorgaenge = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _schluessel = new(StringComparer.Ordinal);
    private long _laufendeNummer;

    /// <summary>Legt einen Vorgang an und liefert seine Kennung (V-JJJJ-NNNNNN).</summary>
    public string Anlegen(Guid clientReferenz, string datenArt, string xml)
    {
        var nummer = Interlocked.Increment(ref _laufendeNummer);
        var vorgangsId = $"V-{DateTime.UtcNow:yyyy}-{nummer:D6}";

        _vorgaenge[vorgangsId] = new ElsterAntwort
        {
            VorgangsId = vorgangsId,
            ClientReferenz = clientReferenz,
            DatenArt = datenArt,
            Status = "Angenommen"
        };

        return vorgangsId;
    }

    public ElsterAntwort? Hole(string vorgangsId) =>
        _vorgaenge.TryGetValue(vorgangsId, out var antwort) ? antwort : null;

    /// <summary>Antwort zu einem bereits verwendeten Idempotenzschlüssel (oder null).</summary>
    public ElsterAntwort? VersuchMitSchluessel(string schluessel, Guid clientReferenz)
    {
        if (!_schluessel.TryGetValue(schluessel, out var vorgangsId)) return null;
        return Hole(vorgangsId) is { } vorhanden && vorhanden.ClientReferenz == clientReferenz
            ? vorhanden
            : null;
    }

    public void SchluesselMerken(string schluessel, Guid clientReferenz, ElsterAntwort antwort)
    {
        if (antwort.VorgangsId is null) return;
        _schluessel[schluessel] = antwort.VorgangsId;
    }

    /// <summary>Aktualisiert den Status eines Vorgangs (nach Quittung, Storno, Messbescheid).</summary>
    public void Aktualisiere(string vorgangsId, Action<ElsterAntwort> aenderung)
    {
        if (_vorgaenge.TryGetValue(vorgangsId, out var vorhanden)) aenderung(vorhanden);
    }
}
