using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Validation;
using GrundsteuerPortal.Web.Services;
using Microsoft.AspNetCore.Components;

namespace GrundsteuerPortal.Web.Components.Wizard;

/// <summary>Flächen und Wert des Grundstücks (Schritt 2): Grundstücks-, Wohn- und Nutzfläche,
/// Bodenrichtwert mit Lagefaktor-Vorschau, Baujahr, Wohnlage und Vergünstigungen.</summary>
public partial class FlaechenBlock : ComponentBase, IDisposable
{
    [Inject] private GrundsteuerFormularSitzung Sitzung { get; set; } = default!;

    private bool _grundflaecheFehler;
    private string? _grundflaecheFehlertext;
    private bool _baujahrFehler;
    private string? _baujahrFehlertext;

    protected override void OnInitialized() => Sitzung.Geaendert += NeuRendern;

    public void Dispose() => Sitzung.Geaendert -= NeuRendern;

    private void NeuRendern() => InvokeAsync(StateHasChanged);

    private void GrundstuecksflaecheGeaendert(decimal? wert)
    {
        Sitzung.Meldung.Grundstuecksflaeche = wert;
        var pruefung = ElsterFormate.PruefeFlaeche(wert, "Die Grundstücksfläche");
        _grundflaecheFehler = wert is not null && !pruefung.IstGueltig;
        _grundflaecheFehlertext = pruefung.Meldung;
        Sitzung.NeuValidieren();
    }

    private void WohnflaecheGeaendert(decimal? wert)
    {
        Sitzung.Meldung.Wohnflaeche = wert;
        Sitzung.NeuValidieren();
    }

    private void NutzflaecheGeaendert(decimal? wert)
    {
        Sitzung.Meldung.Nutzflaeche = wert;
        Sitzung.NeuValidieren();
    }

    private void BodenrichtwertGeaendert(decimal? wert)
    {
        Sitzung.Meldung.Bodenrichtwert = wert;
        Sitzung.NeuValidieren();
    }

    private void DurchschnittsBodenrichtwertGeaendert(decimal? wert)
    {
        Sitzung.Meldung.DurchschnittlicherBodenrichtwert = wert;
        Sitzung.NeuValidieren();
    }

    private void BaujahrGeaendert(int? wert)
    {
        Sitzung.Meldung.Baujahr = wert;
        var pruefung = ElsterFormate.PruefeBaujahr(wert);
        _baujahrFehler = wert is not null && !pruefung.IstGueltig;
        _baujahrFehlertext = pruefung.Meldung;
        Sitzung.NeuValidieren();
    }

    private void WohnlageGeaendert(Wohnlage? lage)
    {
        Sitzung.Meldung.Wohnlage = lage;
        Sitzung.NeuValidieren();
    }

    private void DenkmalGeaendert(bool wert)
    {
        Sitzung.Meldung.IstDenkmalgeschuetzt = wert;
        Sitzung.NeuValidieren();
    }

    private void SozialbauGeaendert(bool wert)
    {
        Sitzung.Meldung.IstSozialerWohnungsbau = wert;
        Sitzung.NeuValidieren();
    }

    private decimal? Lagefaktor() =>
        MessbetragRechner.Lagefaktor(Sitzung.Meldung.Bodenrichtwert,
            Sitzung.Meldung.DurchschnittlicherBodenrichtwert);
}
