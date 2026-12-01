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

## Behoben (Stand 01.12.2026)

| Befund | Fix |
|---|---|
| „Geförderter Wohnungsbau" wurde erfasst, aber nicht übermittelt | `E7441201` im Bundesmodell; jetzt als Vergünstigungs-Select mit allen fünf Codes |
| Wirtschafts-IdNr des Eigentümers fehlte in DTO/DB/XML | durchgängig ergänzt (`E7404595`, 11-stellig `DE`+9 Ziffern) |
| Eigentümer-Maske hatte ein Sammelfeld | Steuernummer und Wirtschafts-IdNr getrennt |
| **Nichtwohngebäude fehlten vollständig** | eigener Block: Gebäudeart (`E7403212`, Katalog mit 25 Arten), Lageplan-Nr. (`E7403210`), Baujahr (`E7403220`), Kernsanierung (`E7403221`), Abbruch (`E7403222`), Bruttogrundfläche (`E7403230`), Zivilschutz (`E7403241`) |
| **Wohnfläche nur als Summe** | Größenklassen < 60 / 60–100 / ≥ 100 m² mit Anzahl und Fläche (`E7403131/32`, `3141/42`, `3151/52`) plus weitere Wohnräume (`E7403121/22`) |
| vor 1949, Kernsanierung, Abbruch, Garagen fehlten | `E7403113`, `E7403115`, `E7403116`, `E7403171` in der Maske und im XML |
| Entwicklungszustand unbebauter Grundstücke fehlte | `E7403051` (Bauerwartungsland/Rohbauland) |
| Steuerbefreiungen fehlten | Select mit den 15 Codes aus `E7401362` |
| Erbbaurecht fehlte | Schalter `E7401323`/`E7401324` plus Anschrift des Erbbauverpflichteten |
| Miteigentumsanteil am Flurstück fehlte in den Landesaufstellungen | `E7423517/18` in Hessen und der Aufstellung (BY/HH/NI); im Bundesmodell `E7410702/03` in GW1 |

Die Gebäudeangaben liegen als zusammenhängendes `Zusatzangaben`-Objekt in einer JSON-Spalte
der Meldung – dreißig Einzelspalten wären für Felder, die nur im Bundesmodell gelten,
unverhältnismäßig.

## Offene Lücken (Stand 01.12.2026)

**Gemeinschaften:** Erbengemeinschaft und Bruchteilsgemeinschaft haben eigene Angaben
(`E7403301`, `E7404591/92`, `E7413501–3703`). Die Maske erfasst mehrere Eigentümer mit
Anteilen, aber keine Gemeinschaftsanschrift.

**Wohnungs-/Teileigentum:** Antrag auf Neueintragung (`E7421701`, `E7421725`, `E7423601`).

**Befreiungen im Detail:** Die Maske erfasst die Befreiungsnummer, aber nicht die
abgrenzbaren Flächen (`E7403163/64`, `E7440202`, `E7440801–03`). Für die Erklärung reicht
die Nummer; die Flächenaufteilung ist nur bei teilweiser Befreiung nötig.

**Wohnraumförderung:** Ablaufdaten der Förderzeiträume (`E7443501/3601`) und
Wohnbaugesellschaft (`E7443701`) in BY/HH/NI.

**Herrichtung begünstigter Zwecke:** `E7441701/1801`.

**Zivilschutzflächen in HE/HH/NI:** `E7422371` (im Bundesmodell über `E7403241` abgedeckt).

**Grundsteuer A:** Befreiungen der Anlage GW3 (`E7431362/1364`) fehlen; die Nutzungen und
der Tierbestand sind vollständig.

**Baden-Württemberg GW4:** Denkmal und Vergünstigung werden in BW über den Vordruck GW4
erklärt, den der Export nicht erzeugt. Die Maske blendet den Schalter dort aus und weist
darauf hin.

**Gesetzlicher Vertreter und mehrere Gemeinden:** `E7415101 ff.` bzw. `E7401190`.

## Empfehlung

Die verbleibenden Punkte sind Sonderfälle mit Ausnahme der Gemeinschaften (Erbengemeinschaft
ist praktisch häufig). Reihenfolge: Gemeinschaften, Wohnungseigentum-Zusatz, GW3-Befreiungen,
danach die Flächenaufteilungen bei teilweiser Befreiung.
