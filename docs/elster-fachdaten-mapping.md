# ELSTER-Fachdaten: Zuordnung Portal-Modell → XML-Feldkennung

Diese Tabelle ist die verbindliche Zuordnung zwischen dem Datenmodell des Portals
(`GrundsteuerMeldungDto`) und den Feldkennungen der ELSTER-Fachdaten. Sie ist aus den amtlichen
Schemata abgeleitet, nicht aus der Erinnerung – Grundlage sind die XSD-Dateien in
`tests/GrundsteuerPortal.Tests/Elster/Schemas/` (Stand: ElsterRules 55.0.0, Fachschema
`Grundsteuerwert - 2 - 56.0`) und die zugehörigen Jahresdokumentationen (Feldkataloge) des
ELSTER-Schemadokumentationspakets.

Der Code dazu liegt in `src/GrundsteuerPortal.Core/Elster/`:

| Datei | Inhalt |
|---|---|
| `ElsterFeld.cs` | alle verwendeten Feldkennungen (E-Nummern) als Konstanten, mit amtlichem Feldnamen im Kommentar |
| `ElsterWerte.cs` | Formate (Betrag, Ganzzahl, Datum, Bruch) und Schlüsselwerte (Anrede, Grundstücksart, Eigentumsverhältnis) |
| `GrundsteuerXmlBuilder.cs` | Umschlag, GW1, Vorsatz, Hilfsfunktionen |
| `GrundsteuerXmlGw2.cs` | Anlage Grundstück je Datenart |
| `tests/…/ElsterXmlBuilderTests.cs` | Schemavalidierung, Golden Files, Formatregeln |

---

## 1. Aufbau der Nutzdaten

```
<Elster xmlns="http://www.elster.de/elsterxml/schema/v11">
  <TransferHeader version="11">        Verfahren, DatenArt, Vorgang, Testmerker, HerstellerID, Datei
  <DatenTeil><Nutzdatenblock>
      <NutzdatenHeader version="11">   NutzdatenTicket, Empfaenger (BUFA), Hersteller, DatenLieferant
      <Nutzdaten>
        <E88 version="2" xmlns="…/elstererklaerung/{datenart}/e88/v2">
           <GW1/>   Hauptvordruck
           <GW2/>   Anlage Grundstück
           <GW3/> <GW3A/>   Land- und Forstwirtschaft (nicht abgedeckt)
           <Vorsatz/>       Unterfallart 88, Vorgang 01, Ordnungsbegriff, Zeitraum, Absender, OrdNrArt
```

Der Fachdaten-Namespace enthält die Datenart in Kleinbuchstaben:
`http://finkonsens.de/elster/elstererklaerung/grundsteuerwert/e88/v2`,
`…/grundsteuerbw/…`, `…/grundsteuerby/…`, `…/grundsteuerhe/…`, `…/grundsteuerhh/…`, `…/grundsteuerni/…`.

**GW1 ist nicht in allen Datenarten gleich aufgebaut.** Zwei Fehler, die man beim Abschreiben
ähnlicher Beispiele macht:

* Hessen führt Flurstückdaten in `Lage/Gemarkungen` unter **eigenen** Kennungen (`E7401133`–`E7401137`)
  und den Grund der Feststellung unter `E7401314`.
* Bayern, Hamburg und Niedersachsen führen das Flurstück der Lage in `Lage/Einz` (`E7403511`,
  `E7403512`, `E7403514/15`); die vollständige Flurstücksliste steht in **GW2/Aufstellung**.
* Baden-Württemberg kennt bei `E7401310` (Art der wirtschaftlichen Einheit) nur die Codes **1** und
  **3** – ein bebautes Grundstück wird dort über `E7421322` (Ja/Nein) in GW2 erklärt.

---

## 2. GW1 – Hauptvordruck

### 2.1 Angaben zur Feststellung

| Portal-Feld | Bundesmodell, BW | BY/HH/NI | HE | Werte |
|---|---|---|---|---|
| `Erklaerungsart`, `ElsterXmlOptionen.GrundDerFeststellung` | `E7401311` | `E7401313` | `E7401314` | 1 Hauptfeststellung, 2 Nachfeststellung, (3 Art-/Wert-/Fortschreibung, 4/5 nur Bundesmodell) |
| `Grundstuecksart` | `E7401310` | `E7401310` | `E7401310` | 1 unbebaut, 2 bebaut, 3 Land-/Forstwirtschaft (BW: nur 1 und 3) |

### 2.2 Lage

| Portal-Feld | Feldkennung | Hinweis |
|---|---|---|
| `Lage.Strasse` | `E7401124` | max. 25 Zeichen |
| `Lage.Hausnummer` | `E7401125` | max. 4 |
| `Lage.HausnummerZusatz` | `E7401126` | max. 10 |
| `Lage.Postleitzahl` | `E7401121` | genau 5 Ziffern |
| `Lage.Ort` (+ `Ortsteil`) | `E7401122` | max. 25, Ortsteil wird angehängt |

### 2.3 Gemarkung und Flurstück

| Portal-Feld | Bundesmodell | BW | BY/HH/NI | HE |
|---|---|---|---|---|
| Container | `Gemarkungen/Einz` (0…9999) | `Gemarkungen/Gemarkung` (0…9999) | `Lage/Einz` (0…1, nur erstes Flurstück) | `Lage/Gemarkungen` (0…1, nur erstes) |
| `Flurstueck.Gemarkung` (bzw. `Gemarkung`) | `E7401141` | `E7401141` | `E7403511` | `E7401133` |
| `Grundbuchblatt` | `E7401142` | `E7401142` | `E7403512` | `E7401134` |
| `Flurstueck.Flur` | `E7401143` | `E7401143` | – (NI: `E7403313`) | `E7401135` |
| `Flurstueck.Zaehler` / `Nenner` | `E7401144` / `E7401145` | `E7401144` / `E7401145` | `E7403514` / `E7403515` (HH ohne Nenner) | `E7401136` / `E7401137` |
| `Flurstueck.Flaeche` | `E7411001` | `E7411001` („Gesamtfläche des Flurstücks") | – (steht in GW2) | – (steht in GW2) |
| `Flurstueck.Anteil` (≠ 1) | `E7410702` / `E7410703` | `E7410702` / `E7410703` | – | – |
| Zuordnung zur Fläche in GW2 | `E7410704` = 1 | `E7410704` = 1 | – | – |
| `Gemarkungsnummer` | **kein Feld** | **kein Feld** | **kein Feld** | **kein Feld** |

`E7401143` (Flur) ist im Schema eine **Ganzzahl** – Freitext wie „7 a" wird auf die Ziffern reduziert.

### 2.4 Eigentumsverhältnisse und Eigentümer

| Portal-Feld | Feldkennung | Werte / Regel |
|---|---|---|
| `Eigentuemer` (Anzahl/Rechtsform) | `E7401340` | 0 Alleineigentum nat. Person, 2 jur. Person (unternehmerisch), 5 Erbengemeinschaft, 7 Grundstücksgemeinschaft nat. Personen, 8 dito juristische, 9 andere |
| laufende Nummer | `Beteiligter` | 1…n in der Reihenfolge der Meldung |
| `Anrede` + `Art` | `E7404510` | 01 ohne Anrede, 02 Herr, 03 Frau, 07 Firma, 08 Erbengemeinschaft, 11 GbR, 15 WEG |
| `Vorname` / `Name` | `E7404513` / `E7404511` | je max. 25 |
| `Geburtsdatum` | `E7404518` | `TT.MM.JJJJ` – **Reihenfolge je Datenart verschieden** (Bundesmodell vor, BY/HH/NI/HE nach dem Namen) |
| Adresse | `E7404524`, `E7404525`, `E7404526`, `E7404540`, `E7404522` | wie Lage |
| `Steuernummer` | `E7404573` | nur 13-stelliges ELSTER-Format (`FFFF0BBBUUUUP`) |
| `IdNummer` | `E7404519` | 11 Ziffern; **Platzhalter „…471" wird nie gesendet** |
| `Person.WirtschaftsIdNr` | `E7404595` | nicht im Meldungs-DTO enthalten |
| `Anteil` (bei mehreren Eigentümern) | `E7404570` / `E7404571` | Zähler/Nenner, ganzzahlig |

Der Eigentümerblock ist der einzige Bereich, in dem die **Elementreihenfolge je Datenart abweicht**.
Deshalb steht sie im Code als Reihenfolgetabelle (`EigentuemerReihenfolge`), nicht implizit im Aufbau.

---

## 3. GW2 – Anlage Grundstück je Datenart

### 3.1 Bundesmodell (`Grundsteuerwert`)

| Sachverhalt | Feldkennung |
|---|---|
| Art des Grundstücks | `E7401322` (1 unbebaut … 9 sonstiges bebautes) |
| Grundstücksfläche / Bodenrichtwert | `E7403010` / `E7403011` (Geldbetrag, **zwei** Nachkommastellen) |
| Baujahr | `E7403114` (vierstellig) |
| Baudenkmal | `E7421365` in `Ang_Verguenstigung/Gesamt` |
| Wohnfläche gesamt | `E7403122` in `Ang_Wohn/Ang_Durchschn/Weitere_Wohn` |
| Nutzfläche | `E7421503` + `E7421504` in `Weitere_Nutzflaechen/Weitere_Nutzfl/Einz`, Summe `E7423162` |
| Wohnungsgrößenklassen | `E7403131/32` (<60 m²), `E7403141/42`, `E7403151/52`, `E7403121` (weitere Wohnräume) |
| Garagenstellplätze | `E7403171` |
| Nichtwohngebäude | `E7403210`, `E7403220`, `E7403230` (Bruttogrundfläche) |

### 3.2 Baden-Württemberg (`GrundsteuerBW`)

`GW2/Ang_Grund` enthält **nur** `E7403010` (Fläche) und `E7403011` (Bodenrichtwert), optional einen
abweichenden Entwicklungszustand `E7403051`. Der Block ist 0…2 wiederholbar – zwei Bodenrichtwerte
werden als zwei `Ang_Grund` erklärt. `E7421322` ist ein Ja/Nein-Feld („bebaut und überwiegend zu
Wohnzwecken genutzt").

### 3.3 Bayern, Hamburg, Niedersachsen (`GrundsteuerBY/HH/NI`)

```
GW2/Ang_Grund/Aufstellung
   Ang_Gemeinde/E7423510                    Gemeindename laut amtlichem Verzeichnis
   Ang_GemarkungFlur/GemarkungFlur
      FlurstueckNr, E7423516 (Fläche m²), E7423511 (Gemarkung),
      E7423514/15 (Zähler/Nenner, HH ohne Nenner), E7423512 (Grundbuchblatt)
   Sum/E7423562                             Summe der Flurstücksflächen
GW2/Ang_Grund/Gesamt_Sum/E7421801
GW2/Ang_Wohn/Ang_WohnEinz                   E7423611 Bezeichnung, E7423615 Wohnfläche, E7423616 Nutzfläche
GW2/Ang_Wohn/Sum/E7423501
```

### 3.4 Grundsteuer A – Betrieb der Land- und Forstwirtschaft (Anlagen GW3 und GW3A)

Grundsteuer A nutzt **dieselbe Datenart** wie das Grundvermögen des Landes, aber andere Vordrucke:
`GW1` mit `E7401310 = 3`, dann `GW3` und `GW3A`. Ein `GW2` gibt es dafür nicht, und im
Hauptvordruck entfallen die Flurstücke (`Gemarkungen` bzw. `Lage/Einz`) – sie stehen vollständig in
GW3. Alle Flächen werden in der Notation **ha/a/m²** geführt: 1 ha 23 a 45 m² = `12345`. Weil m² die
kleinste Einheit ist, entspricht der Wert numerisch den Quadratmetern.

| Portal-Feld | Feldkennung |
|---|---|
| `Lage.Ort` (Gemeinde des Betriebs), `Bundesland` | `E7402118`, `Bundesland_GW3` |
| `Flurstueck.Gemarkung` / `Gemarkungsnummer` | `E7402119` / `E7402111` |
| `Flurstueck.Flur` | `E7402112` (**fehlt in BY und HH**) |
| `Flurstueck.Zaehler` / `Nenner` | `E7402113` / `E7402114` |
| `Flurstueck.Flaeche` (amtliche Fläche) | `E7402115` |
| `Nutzung.Art` (`NutzungsartLuF`, 1–34) | `E7402121` |
| `Nutzung.FlaecheM2` | `E7402122` |
| `Nutzung.Ertragsmesszahl` (nur Landwirtschaft) | `E7402123` |
| `Nutzung.BruttogrundflaecheM2` | `E7402124` |
| `Nutzung.DurchflussmengeLProSekunde` (nur fließendes Gewässer) | `E7402125` |
| `Landwirtschaft.EigentumsflaecheM2` | `E7402211` |
| `Landwirtschaft.VerpachteteFlaecheM2` | `E7402212` |
| `Landwirtschaft.ZugepachteteFlaecheM2` | `E7402213` |
| `SelbstbewirtschaftetM2` (berechnet: Eigentum − Pacht + Zupacht) | `E7450401` |
| `Tierbestand[].Art` + `Anzahl` | `E7402221`–`E7402241` (Bestand), `E7402251`–`E7402277` (Erzeugung), `E7402281`–`E7402285` (Zukauf) |

Die Reihenfolge der Tierarten im Schema ist **nicht numerisch**: `E7402250` (Legehennen aus
zugekauften Junghennen) steht zwischen `E7402224` und `E7402225`. Die Zuordnung steht deshalb als
feste Liste in `ElsterLandwirtschaft.TierartenInSchemafolge`.

### 3.5 Hessen (`GrundsteuerHE`)

```
GW2/Ang_Grund/Gemarkungen (0…99999)
   E7423511 Gemarkung, E7423513 Flur, E7423514/15 Zähler/Nenner,
   E7423516 Gesamtfläche, E7423512 Grundbuchblatt, E7423517/18 Miteigentumsanteil
GW2/Ang_Wohn
   E7403615 Wohnfläche, E7403616 Nutzungsfläche
```

---

## 4. Was das Portal führt, ELSTER aber nicht fragt

Diese Angaben werden im Formular erfasst, haben aber **kein Gegenstück** in den Fachdaten. Der
Builder gibt sie als Hinweis zurück, statt sie stillschweigend zu verwerfen:

| Portal-Feld | Warum kein Feld? |
|---|---|
| `Bodenrichtwert` in **HE, NI, BY, HH** | Nur Bundesmodell und BW fragen ihn ab. In den Flächen-/Faktor-Modellen kommt er aus der Bodenrichtwertdatenbank der Finanzverwaltung. |
| `DurchschnittlicherBodenrichtwert` | Wird nie erklärt – Bezugsgröße des Lagefaktors ist Sache des Finanzamts. |
| `Wohnlage` | Keine Datenart hat ein Feld dafür (auch Hamburg nicht: `E7440401` dort enthält Denkmal- und Wohnraumförderungs-Codes). |
| `Baujahr` in BW, BY, HE, HH, NI | Nur das Bundesmodell bewertet das Gebäudealter. |
| `IstSozialerWohnungsbau` | Nur über länderspezifische Ermäßigungs-Codes (z. B. Hamburg `E7440401`) abbildbar, die das Portal nicht kennt. |
| `BevollmaechtigterName` / `BevollmaechtigterIdNr` | Der Block `Empfangsv` verlangt eine vollständige Anschrift; die Meldung führt nur Name und IdNr. |
| `Gemarkungsnummer` | Kein Feld in GW1/GW2. |
| `IstDenkmalgeschuetzt` in BW, BY, HE, HH, NI | Außer im Bundesmodell (`E7421365`) nur über die Vordrucke GW4 bzw. länderspezifische Ermäßigungen. |

Zusätzlich abgebildet, aber **unvollständig**, weil das Portal die Feinheit nicht kennt:

* **Wohnfläche im Bundesmodell** landet als Gesamtfläche in `E7403122`; das Formular erwartet die
  Aufteilung nach Größenklassen und zusätzlich die Anzahl der Wohnräume (`E7403121`).
* **Flurstücksfläche in HE, BY, HH, NI** muss je Flurstück vorliegen – fehlt sie, bleibt die
  Aufstellung unvollständig (Hinweis im Ergebnis).
* **Grund der Feststellung** wird aus `Erklaerungsart` abgeleitet; Nach-, Art- und Wertfortschreibung
  sind daraus nicht sicher unterscheidbar (`ElsterXmlOptionen.GrundDerFeststellung` überschreibt).

---

## 5. Formatregeln (die häufigsten Absender-Fehler)

| Regel | Beispiel |
|---|---|
| Beträge mit **Dezimalkomma** und genau zwei Nachkommastellen | `230,00` (nicht `230.00`, nicht `230`) |
| Ganzzahlen ohne Tausendertrennzeichen, ohne führende Null | `612` |
| Aufzählungen als **Zifferncode**, Breite laut Schema | Anrede `03`, Grundstücksart `2` |
| Datum `TT.MM.JJJJ` | `17.05.1980` |
| Steuernummer `[0-9]{4}0[0-9]{8}` | 13 Stellen, 5. Stelle immer `0` |
| Aktenzeichen `[0-9]{4}[045][0-9]{8,14}` | 13–19 Stellen, 5. Stelle `0`, `4` oder `5` |
| IdNr `[0-9]{11}` | Prüfziffer nach § 139 AO |
| Leere Felder **weglassen** | ein leeres Element gilt als „befüllt und leer" |
| Reihenfolge = XSD-Sequenz | nicht alphabetisch, je Datenart unterschiedlich |

## 6. Pflege

Ändert die Finanzverwaltung ein Schema (neue ERiC-Version), dann:

1. neue XSD nach `tests/GrundsteuerPortal.Tests/Elster/Schemas/` legen,
2. `dotnet test` laufen lassen – die Schemavalidierung zeigt jede Abweichung,
3. `ELSTER_GOLDEN_NEU=1 dotnet test` erzeugt die Golden Files neu,
4. den Diff der Golden Files fachlich prüfen und mitcommitten.

Ein Schema-Update ist eine fachliche Änderung, kein Formfehler – deshalb steht der Diff im Commit.
