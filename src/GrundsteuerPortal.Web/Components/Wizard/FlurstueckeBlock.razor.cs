using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Web.Services;
using Microsoft.AspNetCore.Components;

namespace GrundsteuerPortal.Web.Components.Wizard;

/// <summary>Weitere Flurstücke der wirtschaftlichen Einheit (Schritt 2).</summary>
public partial class FlurstueckeBlock : ComponentBase

{
    [Inject] private GrundsteuerFormularSitzung Sitzung { get; set; } = default!;

    private void FlurstueckHinzufuegen()
    {
        Sitzung.Meldung.Flurstuecke.Add(new FlurstueckDto
        {
            Gemarkung = Sitzung.Meldung.Gemarkung,
            Gemarkungsnummer = Sitzung.Meldung.Gemarkungsnummer
        });
        Sitzung.NeuValidieren();
    }

    /// <summary>Änderung an einem Flurstück der dynamischen Liste.</summary>
    private void FlurstueckGeaendert(FlurstueckDto flurstueck, Action<FlurstueckDto> aenderung)
    {
        aenderung(flurstueck);
        Sitzung.NeuValidieren();
    }

    private void FlurstueckEntfernen(FlurstueckDto flurstueck)
    {
        Sitzung.Meldung.Flurstuecke.Remove(flurstueck);
        Sitzung.NeuValidieren();
    }
}
