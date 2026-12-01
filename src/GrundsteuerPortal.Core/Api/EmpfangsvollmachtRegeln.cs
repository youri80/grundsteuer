namespace GrundsteuerPortal.Core.Api;

/// <summary>
/// Regeln für die Empfangsvollmacht: Übernahme aus den Stammdaten (Standard-Person) oder aus
/// einem Eigentümer. Die Methoden sind zustandslos, damit Vorbelegung und Wizard dieselbe
/// Abbildung nutzen und testbar bleiben.
/// </summary>
public static class EmpfangsvollmachtRegeln
{
    /// <summary>
    /// Übernimmt eine Person aus den Stammdaten. Die Felder werden 1:1 abgebildet; die
    /// Zeilenlogik (Vorname vs. Firma) entscheidet der XML-Builder anhand der Art.
    /// </summary>
    public static EmpfangsbevollmaechtigterDto AusPerson(PersonDto person, bool vorhanden = true) => new()
    {
        Vorhanden = vorhanden,
        PersonId = person.Id == Guid.Empty ? null : person.Id,
        Art = person.Art,
        Anrede = person.Anrede,
        Vorname = person.Vorname,
        Name = person.Name,
        Strasse = person.Strasse,
        Hausnummer = person.Hausnummer,
        Postleitzahl = person.Postleitzahl,
        Ort = person.Ort,
        Land = person.Land
    };

    /// <summary>Übernimmt einen Eigentümer als Empfangsbevollmächtigten („aus Eigentümer 1").</summary>
    public static EmpfangsbevollmaechtigterDto AusEigentuemer(EigentuemerDto eigentuemer) => new()
    {
        Vorhanden = true,
        Art = eigentuemer.Art,
        Anrede = eigentuemer.Anrede,
        Vorname = eigentuemer.Vorname,
        Name = eigentuemer.Name,
        Strasse = eigentuemer.Strasse,
        Hausnummer = eigentuemer.Hausnummer,
        Postleitzahl = eigentuemer.Postleitzahl,
        Postfach = eigentuemer.Postfach,
        Ort = eigentuemer.Ort,
        ImAusland = eigentuemer.ImAusland,
        AuslandsPostleitzahl = eigentuemer.AuslandsPostleitzahl,
        Land = eigentuemer.Land,
        IstBruchteilsgemeinschaft = true
    };

    /// <summary>Abwählen im Wizard: Der Block bleibt erhalten, wird aber nicht übermittelt.</summary>
    public static void Zuruecksetzen(EmpfangsbevollmaechtigterDto ziel) => ziel.Vorhanden = false;
}
