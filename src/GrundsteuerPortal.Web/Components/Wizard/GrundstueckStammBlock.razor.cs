using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Core.Domain;
using GrundsteuerPortal.Core.Validation;
using GrundsteuerPortal.Web.Services;
using Microsoft.AspNetCore.Components;

namespace GrundsteuerPortal.Web.Components.Wizard;

/// <summary>Katasterangaben, Art der Einheit und Adresse des Grundstücks (Schritt 2).</summary>
public partial class GrundstueckStammBlock : ComponentBase, IDisposable
{
    [Inject] private GrundsteuerFormularSitzung Sitzung { get; set; } = default!;

    private bool _gemarkungsnummerFehler;
    private string? _gemarkungsnummerFehlertext;
    private bool _flurstueckFehler;
    private string? _flurstueckFehlertext;
    private bool _plzFehler;
    private string? _plzFehlertext;

    protected override void OnInitialized() => Sitzung.Geaendert += NeuRendern;

    public void Dispose() => Sitzung.Geaendert -= NeuRendern;

    private void NeuRendern() => InvokeAsync(StateHasChanged);

    private void GemarkungGeaendert(string? wert)
    {
        Sitzung.Meldung.Gemarkung = wert ?? string.Empty;
        Sitzung.NeuValidieren();
    }

    private void GemarkungsnummerGeaendert(string? wert)
    {
        Sitzung.Meldung.Gemarkungsnummer = wert;
        var pruefung = ElsterFormate.PruefeGemarkungsnummer(wert);
        _gemarkungsnummerFehler = !pruefung.IstGueltig;
        _gemarkungsnummerFehlertext = pruefung.Meldung;
        Sitzung.NeuValidieren();
    }

    private void FlurGeaendert(string? wert)
    {
        Sitzung.Meldung.Flur = wert;
        Sitzung.NeuValidieren();
    }

    private void ZaehlerGeaendert(string? wert)
    {
        Sitzung.Meldung.FlurstueckZaehler = wert;
        FlurstueckPruefen();
    }

    private void NennerGeaendert(string? wert)
    {
        Sitzung.Meldung.FlurstueckNenner = wert;
        FlurstueckPruefen();
    }

    private void FlurstueckPruefen()
    {
        var pruefung = ElsterFormate.PruefeFlurstueck(
            Sitzung.Meldung.FlurstueckZaehler, Sitzung.Meldung.FlurstueckNenner);
        _flurstueckFehler = !pruefung.IstGueltig;
        _flurstueckFehlertext = pruefung.Meldung;
        Sitzung.NeuValidieren();
    }

    private void GrundbuchblattGeaendert(string? wert)
    {
        Sitzung.Meldung.Grundbuchblatt = wert;
        Sitzung.NeuValidieren();
    }

    /// <summary>Die GW2-Grundstücksart gibt es nur im Bundesmodell und nur bei bebauten Grundstücken.</summary>
    private bool ZeigtGrundstuecksart =>
        Sitzung.Meldung.BundeslandInfo.Datenart == "Grundsteuerwert"
        && Sitzung.Meldung.ArtDerEinheit == ArtDerWirtschaftlichenEinheit.Bebaut;

    /// <summary>
    /// BW erklärt in GW2 nur ein Ja/Nein: „bebaut und überwiegend zu Wohnzwecken" (E7421322).
    /// Es wird aus der Grundstücksart abgeleitet; der Schalter setzt sie auf EFH bzw. Geschäft.
    /// </summary>
    private bool WohnnutzungBw =>
        Sitzung.Meldung.Grundstuecksart is Grundstuecksart.Einfamilienhaus
            or Grundstuecksart.Zweifamilienhaus
            or Grundstuecksart.Mietwohngrundstueck
            or Grundstuecksart.Wohnungseigentum;

    private void WohnnutzungBwGeaendert(bool wert)
    {
        Sitzung.Meldung.Grundstuecksart = wert
            ? Grundstuecksart.Einfamilienhaus
            : Grundstuecksart.Geschaeftsgrundstueck;

        Sitzung.NeuValidieren();
    }

    private void StrasseGeaendert(string? wert) { Sitzung.Meldung.Lage.Strasse = wert ?? string.Empty; Sitzung.NeuValidieren(); }
    private void HausnummerGeaendert(string? wert) { Sitzung.Meldung.Lage.Hausnummer = wert ?? string.Empty; Sitzung.NeuValidieren(); }
    private void HausnummerZusatzGeaendert(string? wert) { Sitzung.Meldung.Lage.HausnummerZusatz = wert; Sitzung.NeuValidieren(); }
    private void OrtGeaendert(string? wert) { Sitzung.Meldung.Lage.Ort = wert ?? string.Empty; Sitzung.NeuValidieren(); }

    private void PlzGeaendert(string? wert)
    {
        Sitzung.Meldung.Lage.Postleitzahl = wert ?? string.Empty;
        var pruefung = ElsterFormate.PruefePostleitzahl(wert);
        _plzFehler = !string.IsNullOrWhiteSpace(wert) && !pruefung.IstGueltig;
        _plzFehlertext = pruefung.Meldung;
        Sitzung.NeuValidieren();
    }
}
