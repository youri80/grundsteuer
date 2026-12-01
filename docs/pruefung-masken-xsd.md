# Abgleich Meldungsmaske ↔ ELSTER-XSD

Stand: 01.12.2026 · Grundlage: die sechs Fachschemata in
`src/GrundsteuerPortal.Elster.Api/Schemas/`, ausgewertet mit einem Parser über alle
`GW1`/`GW2`/`GW3`/`GW3A`-Blöcke (Feldkennung, Pfad, deutsche Bezeichnung aus der
XSD-Dokumentation). Gegenprobe ist das tatsächlich erzeugte XML der Golden-Dateien.

## Methodik und Grenze

Die Schemata lassen fast alles auf `minOccurs="0"` – die Pflichtprüfung macht ELSTER
fachlich, nicht das Schema. Ein Abgleich „Pflichtfeld im XSD" ergibt deshalb nichts.
Verglichen wurde stattdessen die **Feldmenge**: Welche Felder kennt das Schema des Modells,
und welche davon erzeugt das Portal?

Nicht jede Schemafeld-Lücke ist ein Fehler: Empfangsvollmacht, Mitwirkung des
Steuerberaters, Unterschrift, EOP und Vorsatz gehören nicht in eine Erklärung, die das
Portal im eigenen Namen abgibt. Diese Felder sind in den Zahlen unten bereits
herausgerechnet.

## Ergebnis je Modell

| Modell | Felder im Schema | im erzeugten XML | fachlich nicht erzeugt |
|---|---|---|---|
| Bundesmodell | 245 | 34 | 84 |
| Baden-Württemberg | 182 | 28 | 46 |
| Bayern | 206 | 35 | 61 |
| Hessen | 179 | 32 | 37 |
| Hamburg | 202 | 33 | 60 |
| Niedersachsen | 209 | 36 | 62 |

Die Zahlen sind kein Qualitätsmaß: Ein großer Teil der Differenz sind Sonderfälle
(Erbbaurecht, Befreiungen, Gemeinschaften, Zusatzangaben bei Wohnungseigentum). Die
folgende Liste trennt Standardfall von Sonderfall.

## Behoben in diesem Durchgang

| Befund | Wirkung | Fix |
|---|---|---|
| „Geförderter Wohnungsbau" wurde erfasst, aber **nicht ins XML geschrieben** (`IstSozialerWohnungsbau` kam im Builder nicht vor) | Angabe ging bei der Übermittlung verloren | `Ang_Verguenstigung/Gesamt/E7441201 = 1` im Bundesmodell, Test `SozialerWohnungsbau_WirdAlsVerguenstigungUebermittelt` |
| Wirtschafts-IdNr des Eigentümers fehlte im Meldungs-DTO und im XML | Bei juristischen Personen ging E7404595 verloren; die Person hatte das Feld, die Meldung nicht | Feld in DTO/Entity/DB/Mapper/Maske/Builder; 11-stelliges Format `DE` + 9 Ziffern, Test `JuristischePerson_UebernimmtWirtschaftsIdNr` |
| Eigentümer-Maske hatte ein Sammelfeld „Steuernummer / Wirtschafts-IdNr." | Nicht trennscharf, W-IdNr nicht separat prüfbar | Zwei Felder wie in der Person-Maske |

## Offene Lücken – Standardfall

Diese Felder gehören zum normalen Vordruck und fehlen in der Maske:

**Bundesmodell (Grundstück und Wert)**
- **Nichtwohngebäude fehlen vollständig:** Gebäudeart (E7403212), Lageplan-Nummer
  (E7403210), Baujahr (E7403220), Bruttogrundfläche (E7403230), Kernsanierung
  (E7403221), Abbruchverpflichtung (E7403222), Zivilschutzfläche (E7403241). Für
  Geschäftsgrundstücke ist das der Kern des Vordrucks; die Maske fragt nur Baujahr und
  Nutzfläche ab.
- **Wohnflächen nur als Summe:** Der Builder schreibt die Gesamtfläche nach E7403122 und
  weist selbst darauf hin, dass das Formular sie nach Größenklassen (< 60, 60–100,
  ≥ 100 m²) und Anzahl der Wohnungen erwartet (E7403121/31/32, E7403141 ff.).
- **Vor 1949 bezugsfertig** (E7403113), **Kernsanierung** (E7403115),
  **Abbruchverpflichtung** (E7403116) – alle drei beeinflussen den Messbetrag.
- **Garagen-/Tiefgaragenstellplätze** (E7403171).
- **Entwicklungszustand** bei unbebauten Grundstücken (E7403051).
- **Steuerfreie Flächen** (E7403012–14) und die zugehörigen Nutzungsarten.

**Landesmodelle**
- **Eigene Flurstücksaufstellung** (HE `Lage/Gemarkungen` E7401133–37 und
  `Ang_Grund/Gemarkungen` E7423511–18; BY/HH/NI `Ang_Grund/Aufstellung` E7423510–18):
  Die Maske erfasst die Flurstücke über die gemeinsamen Felder, die Landesmodelle führen
  dafür eigene Kennungen. In Hessen und Niedersachsen ist zusätzlich die
  Miteigentumsanteil-Angabe (Zähler/Nenner) vorgesehen.
- **Befreiungen und Ermäßigungen** (E7401362, E7431362, E7441101/1201, E7440401,
  E7441701/1801): Die Maske kennt nur Denkmal und Sozialbau im Bundesmodell.
- **Steuerbefreite Wohn-/Nutzflächen** (E7440801–03, E7440404/0405) und
  **Verwendungsweise des Grund und Bodens** (E7440501–10).
- **Wohnraumförderung**: Ablaufdaten der Förderzeiträume (E7443501/3601).
- Bayern: Fläche des wirtschaftlichen Anteils (E7422350), Wohnbaugesellschaft
  (E7443701); Niedersachsen: eigenes Flurfeld (E7403313).

## Offene Lücken – Sonderfälle

- **Erbbaurecht** (E7401323/1324, E7421325 plus Anschrift des Erbbauverpflichteten):
  vollständig nicht abgefragt.
- **Gemeinschaften** (Erbengemeinschaft/Bruchteilsgemeinschaft): Die Maske erfasst
  mehrere Eigentümer mit Anteilen, aber keine Gemeinschaftsangaben (Name, Anschrift).
- **Wohnungs-/Teileigentum**: Antrag auf Neueintragung (E7421701/1725/3601).
- **Zivilschutzflächen** (E7422371).
- **Mehrere Gemeinden** (E7401190).
- **Gesetzlicher Vertreter** (E7415101 ff., in Hessen E7404810 ff.): Die Maske hat
  „bevollmächtigt", aber keine Vertreteranschrift.

## Korrekt und bewusst nicht übermittelt

- **Wohnlage (Hamburg)** und **durchschnittlicher Bodenrichtwert (HE/NI)**: dienen nur der
  Vorschau; die XSD hat dafür kein Feld. Der Builder gibt einen entsprechenden Hinweis aus.
- **Empfangsvollmacht, Mitwirkung, Unterschrift, EOP, Vorsatz**: nicht Erklärungsinhalt
  dieser API.
- **Telefon, Postfach, Auslandsanschrift, Titel**: vorhanden, aber für die Erklärung
  entbehrlich; die Maske erfasst sie nicht.

## Empfehlung

1. **Nichtwohngebäude** als nächster Schritt – ohne diese Felder ist ein
   Geschäftsgrundstück im Bundesmodell nicht erklärbar.
2. **Wohnflächen nach Größenklassen** statt einer Summe.
3. Danach die Landes-Aufstellungen (E74235xx) und Befreiungen.
4. Erbbaurecht und Gemeinschaften zuletzt – seltene Konstellationen, aber vollständig
   fehlend.

Die Punkte 1–2 ändern den Messbetrag und sollten vor einem Produktivbetrieb stehen.
