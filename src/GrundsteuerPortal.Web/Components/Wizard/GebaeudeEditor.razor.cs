using GrundsteuerPortal.Core.Api;
using GrundsteuerPortal.Web.Services;

namespace GrundsteuerPortal.Web.Components.Wizard;

/// <summary>
/// Code-Behind für <see cref="GebaeudeEditor"/>. Die drei Größenklassen werden als Adapter
/// angeboten, damit das Markup sie in einer Schleife rendern kann - die Felder selbst liegen
/// flach im <see cref="WohnflaechenDto"/>.
/// </summary>
public partial class GebaeudeEditor
{
    private ZusatzangabenDto Z => Sitzung.Meldung.Zusatzangaben;

    private sealed class Wohnklasse
    {
        public required string Titel { get; init; }
        public required Func<int?> Anzahl { get; init; }
        public required Action<int?> SetzeAnzahl { get; init; }
        public required Func<decimal?> Flaeche { get; init; }
        public required Action<decimal?> SetzeFlaeche { get; init; }
    }

    private IEnumerable<Wohnklasse> Klassen
    {
        get
        {
            yield return new Wohnklasse
            {
                Titel = "< 60 m²",
                Anzahl = () => Z.Wohnflaechen.AnzahlUnter60,
                SetzeAnzahl = wert => Z.Wohnflaechen.AnzahlUnter60 = wert,
                Flaeche = () => Z.Wohnflaechen.FlaecheUnter60,
                SetzeFlaeche = wert => Z.Wohnflaechen.FlaecheUnter60 = wert
            };
            yield return new Wohnklasse
            {
                Titel = "60–100 m²",
                Anzahl = () => Z.Wohnflaechen.Anzahl60Bis100,
                SetzeAnzahl = wert => Z.Wohnflaechen.Anzahl60Bis100 = wert,
                Flaeche = () => Z.Wohnflaechen.Flaeche60Bis100,
                SetzeFlaeche = wert => Z.Wohnflaechen.Flaeche60Bis100 = wert
            };
            yield return new Wohnklasse
            {
                Titel = "≥ 100 m²",
                Anzahl = () => Z.Wohnflaechen.AnzahlAb100,
                SetzeAnzahl = wert => Z.Wohnflaechen.AnzahlAb100 = wert,
                Flaeche = () => Z.Wohnflaechen.FlaecheAb100,
                SetzeFlaeche = wert => Z.Wohnflaechen.FlaecheAb100 = wert
            };
            yield return new Wohnklasse
            {
                Titel = "Weitere",
                Anzahl = () => Z.Wohnflaechen.AnzahlWeitere,
                SetzeAnzahl = wert => Z.Wohnflaechen.AnzahlWeitere = wert,
                Flaeche = () => Z.Wohnflaechen.FlaecheWeitere,
                SetzeFlaeche = wert => Z.Wohnflaechen.FlaecheWeitere = wert
            };
        }
    }
}
