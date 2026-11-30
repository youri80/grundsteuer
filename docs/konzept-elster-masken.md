# Konzept: Eingabemasken und Auswahlwerte nach ELSTER-XSD

Stand: 30.11.2026 · Grundlage: die sechs im Projekt abgelegten Schemata
`GrundsteuerBW-2.xsd`, `GrundsteuerBY-2.xsd`, `GrundsteuerHE-2.xsd`,
`GrundsteuerHH-2.xsd`, `GrundsteuerNI-2.xsd`, `Grundsteuerwert-2.xsd`
(`src/GrundsteuerPortal.Elster.Api/Schemas/`).

Ziel: Der Dialog **„Meldung erfassen"** soll je Datenart nur die Felder und
Auswahlwerte anbieten, die das jeweilige ELSTER-Schema wirklich kennt. Heute zeigt
der Wizard für alle Länder dieselben Auswahlflächen – das führt zu ungültigen Codes
und zu Eingaben, die gar nicht übermittelt werden.

---

## 1. Kurzbefund

| Bereich | ELSTER-XSD | Unser Stand | Bewertung |
|---|---|---|---|
| **Art der Einheit** (E7401310) | BW: nur `1` (Grundvermögen) und `3` (LuF). Alle anderen: `1` unbebaut, `2` bebaut, `3` LuF | `ArtDerEinheitCode` liefert für bebaute Grundstücke immer `2` | **Fehler in BW**: `2` ist dort nicht zugelassen |
| **Feststellungsart** | je Datenart 3–5 Codes (siehe §3) | ein Enum mit 3 Werten (Erstmalig/Änderung/Berichtigung) | **passt zu keiner Datenart**; Codes fehlen |
| **Grundstücksart** (E7401322) | nur Bundesmodell: 9 Werte `1–9`. BW: nur Ja/Nein „bebaut und überwiegend Wohnzwecke" (E7421322). BY/HH/NI: nur bebaut/unbebaut. HE: kein Feld | ein Select mit 10 Werten für alle Länder | **zu fein/überflüssig**; „Land-/Forstwirtschaft" ist kein E7401322-Wert |
| **Eigentümerart** (E7404510) | 14 Codes `01–17` | `Anrede` (5) + `EigentuemerArt` (5) getrennt | **nicht vollständig abbildbar** (Divers, Sozietät, GbR, Partnergesellschaft, Partenreederei) |
| **Gemeinschaft** (E7403301) | 6 Codes `01, 08, 09, 10, 11, 15` | nur Erbengemeinschaft/WEG als Eigentümerart | Lücken bei Arbeits-/Grundstücksgemeinschaft, GbR |
| **Vertreter-Anrede** (E7415101) | 7 Codes `01–07` (u. a. „Herrn und Frau") | fehlt | nur relevant, wenn ein Vertreter erklärt |
| **Wohnlage** | **kein Feld** in der HH-XSD | Pflichtfeld in Hamburg | **widersprüchlich**: wird nicht übermittelt |
| **Nutzung GW3** (E7402121) | 34 Codes | `NutzungsartLuF` mit 34 Werten | **konform** |
| **Befreiungen** (E7401362 / E7441101) | 15 Codes (GW2), 15 + 16–18 (GW4/BW) | nur zwei Ja/Nein-Schalter (Denkmal, Sozialbau) | **fehlt** als Auswahl |
| **Vergünstigungen** (E7422003, BY) | 19 kombinierte Codes | zwei Schalter | für Bayern nicht abbildbar |

Die **Zuordnung Land → Datenart** ist korrekt und deckt sich mit den Schemata:
Baden-Württemberg → `GrundsteuerBW`, Bayern → `GrundsteuerBY`, Hamburg →
`GrundsteuerHH`, Hessen → `GrundsteuerHE`, Niedersachsen → `GrundsteuerNI`, alle
übrigen Länder → `Grundsteuerwert` (Bundesmodell). Die Abweichungen betreffen die
Felder und Codelisten, nicht die Modellwahl.

---

## 2. Art der Einheit und Grundsteuer A/B

Das Feld **E7401310** ist die einzige Stelle, an der ELSTER Grundsteuer A und B
unterscheidet:

| Datenart | Codes |
|---|---|
| GrundsteuerBW | `1` Grundstück (wirtschaftliche Einheit des Grundvermögens), `3` Betrieb der Land- und Forstwirtschaft |
| GrundsteuerBY, -HE, -HH, -NI, Grundsteuerwert | `1` unbebautes Grundstück, `2` bebautes Grundstück, `3` Betrieb der Land- und Forstwirtschaft |

**Konsequenz für die Maske:** Die Auswahl „Art der Einheit" hat in BW **zwei**
Optionen, in allen anderen Datenarten **drei**. Unsere bisherige Ableitung
`Grundstuecksart == LandForstwirtschaft ? 3 : (Unbebaut ? 1 : 2)` erzeugt in BW
für bebaute Grundstücke die ungültige `2`. Richtig wäre dort `1`.

**Ziel:** Ein eigenes Enum `ArtDerEinheit` mit den Werten `Unbebaut`, `Bebaut`,
`LandForstwirtschaft` und einer länderspezifischen Sicht:

```csharp
// Anzeige/Validierung je Datenart
BundeslandInfo.ArtDerEinheitOptionen =>
    Datenart == "GrundsteuerBW"
        ? [Grundvermögen, LandForstwirtschaft]      // 1, 3
        : [Unbebaut, Bebaut, LandForstwirtschaft];  // 1, 2, 3
```

Die Steuerart A/B bleibt berechnet (`3` → A, sonst B), wird aber aus
`ArtDerEinheit` und nicht mehr aus der feinen Grundstücksart abgeleitet.

---

## 3. Feststellungsart

| Datenart | Feld | Codes |
|---|---|---|
| GrundsteuerBW | E7401311 | `1` Hauptfeststellung, `2` Nachfeststellung, `4` Wertfortschreibung |
| GrundsteuerHE | E7401314 | `1` Hauptveranlagung/Hauptfeststellung, `2` Nachveranlagung/Nachfeststellung, `3` Neuveranlagung/Fortschreibungen |
| GrundsteuerBY, -HH, -NI | E7401313 | `1` Hauptfeststellung, `2` Nachfeststellung, `3` Fortschreibungen, `4` Aufhebung |
| Grundsteuerwert (Bundesmodell) | E7401311 | `1` Hauptfeststellung, `2` Nachfeststellung, `3` Artfortschreibung, `4` Wertfortschreibung, `5` Art- und Wertfortschreibung |

Unser bisheriges Enum (`Erstmalig`, `Änderung`, `Berichtigung`) lässt sich nicht
abbilden: „Berichtigung" ist kein Feststellungsart-Code, und die Fortschreibungen
fehlen. **Ziel:** Enum `Feststellungsart` mit den Codes 1–5 und je Datenart
gefilterter Auswahl; die Anzeige erklärt den Unterschied (Nachfeststellung =
neue wirtschaftliche Einheit, Fortschreibung = Änderung der Verhältnisse).

---

## 4. Grundstücksart – nur wo das Schema sie kennt

| Datenart | Was die XSD verlangt | Auswahl in der Maske |
|---|---|---|
| Bundesmodell | E7401322, 9 Werte (`1` unbebaut … `9` sonstiges bebaut) | Select mit **9** Werten; Grundsteuer A wird über E7401310 gewählt, nicht hier |
| Baden-Württemberg | nur E7421322 (Ja/Nein): „bebaut und überwiegend zu Wohnzwecken genutzt" | **Ja/Nein-Schalter**, keine Grundstücksart |
| Bayern, Hamburg, Niedersachsen | Struktur `Bebautes_Grundstueck` / `Unbebautes_Grundstueck` | **bebaut/unbebaut** als Auswahl, keine feine Art |
| Hessen | kein Grundstücksart-Element in der XSD gefunden | **kein Feld**; nur Flächen und Lagefaktor |

Heute zeigt der Wizard in allen Ländern dieselben zehn Werte – in Hessen also ein
Feld, das gar nicht übermittelt wird, und in Bayern eine Unterscheidung, die das
Schema nicht kennt. Die interne `Grundstuecksart` kann als Rechenhilfe bleiben
(z. B. für die 30-%-Wohnnutzung in BW), darf aber nicht als Auswahlfläche erscheinen,
wo die Datenart sie nicht abfragt.

---

## 5. Eigentümer: ELSTER-Code statt zwei Achsen

ELSTER führt **einen** Code (E7404510):

| Code | Bedeutung |
|---|---|
| `01` | ohne Anrede |
| `02` | Herrn |
| `03` | Frau |
| `07` | Firma |
| `08` | Erbengemeinschaft |
| `09` | Arbeitsgemeinschaft |
| `10` | Grundstücksgemeinschaft |
| `11` | Gesellschaft bürgerlichen Rechts |
| `12` | Sozietät |
| `13` | Praxisgemeinschaft |
| `14` | Betriebsgemeinschaft |
| `15` | Wohnungseigentümergemeinschaft |
| `16` | Partnergesellschaft |
| `17` | Partenreederei |

**Ziel:** Die Maske erfasst die **Eigentümerart** als ein Select mit diesen 14
Optionen (gruppiert: natürliche Person · Firma · Gemeinschaft). `Anrede` bleibt nur
für natürliche Personen (`01/02/03`), `Vorname`/`Name` nur dort. Der bisherige
Code `Divers` hat keinen ELSTER-Code und muss entfallen oder auf `01` abgebildet
werden (dann aber mit Hinweis).

Für den **Vertreter** (E7415101) gilt eine eigene Liste mit 7 Codes (`01`–`07`,
inklusive „Herrn und Frau", „Herrn und Herrn", „Frau und Frau").

Die **Gemeinschaft** (E7403301, 6 Codes) ist ein separates Feld und nicht mit der
Eigentümerart zu verwechseln – sie wird nur bei gemeinschaftlichem Eigentum gefüllt.

---

## 6. Wohnlage: kein ELSTER-Feld

In keiner der sechs XSDs findet sich ein Element mit der Bezeichnung „Wohnlage".
Das Hamburger Wohnlagenmodell ermittelt die Lage offenbar aus den Daten der
Verwaltung; der Steuerpflichtige erklärt sie nicht. Unser Pflichtfeld in Hamburg
ist damit zumindest irreführend. **Ziel:** Feld entfernen (oder als reine
Vorschau-Hilfe kennzeichnen, ohne Pflicht und ohne XML-Ausgabe) – vorher beim
Hamburger Schema final gegenprüfen.

---

## 7. Befreiungen und Vergünstigungen

ELSTER kennt eigene Codelisten:

- **GW2 / Bundesmodell:** E7401362 bzw. E7441101 mit 15 Codes (öffentlicher Dienst,
  Religionsgesellschaften, Bestattungsplätze, Verkehrsflächen, Krankenhäuser …).
- **GW4 / Baden-Württemberg (Grundvermögen):** E7401362 mit 15 Codes `1`–`15`.
- **GW3 / Baden-Württemberg (Landwirtschaft):** E7431362 mit den Codes `6`, `16`,
  `17`, `18` (Religionsgesellschaften, Lehr-/Versuchszwecke, Bundeswehr/Streitkräfte,
  § 5 Nr. 1–4 LGrStG).
- **Bayern:** E7422003 mit 19 **kombinierten** Codes (z. B. „Wohnteil LuF und
  Denkmalschutz gleichzeitig").

Unsere zwei Schalter (Denkmal, Sozialbau) decken das nicht ab. **Ziel:** Eine
Mehrfachauswahl „Befreiung/Vergünstigung" je Datenart, die die Codes als
Beschriftung zeigt; die beiden Schalter bleiben als Schnellzugriff für die
häufigen Fälle.

---

## 8. Zielbild des Dialogs „Meldung erfassen"

### Schritt 1 – Allgemeine Angaben (länderspezifisch)

| Feld | Bundesmodell | BW | BY | HE | HH | NI |
|---|---|---|---|---|---|---|
| Bundesland | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Feststellungsart | 1–5 | 1,2,4 | 1–4 | 1–3 | 1–4 | 1–4 |
| Art der Einheit | 1,2,3 | **1,3** | 1,2,3 | 1,2,3 | 1,2,3 | 1,2,3 |
| Grundstücksart | 9 Werte | Wohnnutzung Ja/Nein | bebaut/unbebaut | – | bebaut/unbebaut | bebaut/unbebaut |
| Aktenzeichen / Steuernummer | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Finanzamt | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |

Die Auswahlfelder werden aus dem `BundeslandKatalog` gespeist (neue Properties
`ArtDerEinheitOptionen`, `Feststellungsarten`, `GrundstuecksartModus`), nicht aus
`Enum.GetValues` – damit kann keine Maske Werte anbieten, die das Schema nicht kennt.

### Schritt 2 – Grundstücksdaten

- Flurstücke, Gemarkung, Adresse: alle Datenarten.
- Flächen und Wert: nur Grundsteuer B (bereits umgesetzt).
- Bodenrichtwert: Pflicht in BW und im Bundesmodell; Hessen/Niedersachsen nur
  Vorschau (bereits umgesetzt).
- **Neu:** Befreiungen/Vergünstigungen als Auswahl (nur wo die Datenart sie kennt).
- **Neu:** bei Grundsteuer A die Nutzungen je Flurstück (E7402121, 34 Werte) –
  `NutzungsartLuF` ist bereits konform und kann direkt gebunden werden.

### Schritt 3 – Eigentümer

- Eigentümerart als **ein** Select mit den 14 ELSTER-Codes.
- Anrede nur bei natürlichen Personen (01/02/03).
- Vertreter-Anrede (7 Codes), falls ein Bevollmächtigter erklärt.
- Anteile wie bisher.

### Schritt 4 – Zusammenfassung

- Prüfung gegen die **XSD der Datenart** (nicht nur gegen eigene Regeln), damit
  ungültige Codes (z. B. E7401310 = 2 in BW) vor der Übermittlung auffallen.

---

## 9. Datenmodell: notwendige Änderungen

| Neu/geändert | Zweck |
|---|---|
| `ArtDerEinheit` (Unbebaut, Bebaut, LandForstwirtschaft) | ersetzt die Ableitung aus der feinen Grundstücksart; A/B bleibt berechnet |
| `Feststellungsart` (Codes 1–5) | ersetzt `Erklaerungsart`; je Datenart gefiltert |
| `EigentuemerartElster` (14 Codes) | ein Feld statt `Anrede` + `EigentuemerArt` |
| `VertreterAnrede` (7 Codes) | nur für Bevollmächtigte |
| `Befreiung` (Mehrfachauswahl, Codes je Datenart) | ersetzt die zwei Schalter |
| `GrundstuecksartModus` im Katalog | steuert, ob 9 Werte, Ja/Nein, bebaut/unbebaut oder kein Feld |
| `Wohnlage` entfernen | kein ELSTER-Feld |

`Grundstuecksart` bleibt intern für die Rechenlogik (Wohnnutzung, Messzahlen),
wird aber nicht mehr als universelle Auswahlfläche gerendert.

---

## 10. Umsetzungsplan

1. **Katalog erweitern** – `ArtDerEinheitOptionen`, `Feststellungsarten`,
   `GrundstuecksartModus`, `Befreiungen` je Datenart; Tests für alle 16 Länder.
2. **Enums + Mapping** – neue Enums, `ElsterWerte` um die länderspezifischen
   Codes erweitern; BW-Sonderfall E7401310 = 1.
3. **Schritt 1 umbauen** – Auswahlflächen aus dem Katalog; A/B-Anzeige bleibt.
4. **Schritt 2/3** – Befreiungen, Nutzungen, Eigentümerart, Vertreter.
5. **XSD-Validierung** – die erzeugte XML-Datei gegen das Schema der Datenart
   prüfen (die XSDs liegen bereits im Projekt).
6. **Testdaten** – je Datenart ein vollständiger Datensatz, der die XSD-Validierung
   besteht.

---

## 11. Offene Punkte

- **Berichtigung:** Unser bisheriger Wert „Berichtigung einer Erklärung" hat keinen
  Feststellungsart-Code. Vermutlich ist die Berichtigung ein eigener Vorgang
  außerhalb der Feststellungsart – steuerlich zu klären, bevor das Enum ersetzt wird.
- **Grundsteuer A vollständig:** GW3A (Tierbestand, Nutzungen je Flurstück) ist im
  Modell angelegt, aber die Maske deckt es noch nicht vollständig ab.
- **Befreiungen:** rechtlich umfangreich; die Codes sollten aus der XSD generiert
  werden, nicht abgetippt.
- **Wohnlage Hamburg:** Wenn die Lage doch erklärt werden muss, wäre das ein
  separates Feld außerhalb der XSD – dann mit ausdrücklichem Hinweis.
