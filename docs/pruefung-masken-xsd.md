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
| Gemeinschaften fehlten | Schalter in Schritt 3 mit Name und Anschrift (`E7404591/92`, `E7413501–3703`), Ausgabe in GW1 vor den Eigentümern |
| Wohnungs-/Teileigentum: Neueintragung fehlte | Datumsfeld `E7423601` (Zus_Angaben) |
| Grundsteuer A: Befreiungen fehlten | eigener Katalog (Codes 6/16/17/18) und Select im Landwirtschafts-Editor, Ausgabe `GW3/Ang_Befreiung/Gesamt/E7431362` |
| Wohnraumförderung BY/HH/NI fehlte | Ablaufdaten `E7443501/3601`, Wohnbaugesellschaft `E7443701`; `Zusatz_Angaben` vor `Ang_Grund` |
| Herrichtung und Zivilschutz fehlten | `E7441701/1801` vor `Ang_Grund`, `E7422371` nach `Ang_Wohn` |

Die Gebäudeangaben liegen als zusammenhängendes `Zusatzangaben`-Objekt in einer JSON-Spalte
der Meldung – dreißig Einzelspalten wären für Felder, die nur im Bundesmodell gelten,
unverhältnismäßig.

## Roundtrip Eingabe → JSON → XML (Stand 01.12.2026)

Automatisch geprüft (`JsonUndPersistenzRoundtrip_ErhaltenAlleEingaben`, sechs Modelle):

| Stufe | Ergebnis |
|---|---|
| Wizard-Bindungen → DTO | alle Bindungen lösen sich gegen eine DTO-Eigenschaft auf; keine Bindung ohne Gegenstück (`ArtDerEinheit` ist abgeleitet) |
| DTO → JSON → DTO | byte-identisch; jede Eigenschaft inklusive `Zusatzangaben` überlebt die Serialisierung |
| JSON → XML | identisch zum XML aus dem Original-DTO und schema-valide |
| DTO → Entity → DTO | `Zusatzangaben`, Lage, Flurstücke und Eigentümer vollständig – **außer der IdNr** |
| XML aus gespeicherter Meldung | **unvollständig**: `E7404519` fehlt, weil die IdNr bewusst nur als Hash gespeichert wird |

**Erledigt:** Der Betrieb erklärt ausschließlich für **juristische Personen**. Damit ist die IdNr
kein Thema mehr – sie ist nur bei natürlichen Personen Erklärungsinhalt und wird bei juristischen
Personen weder erfasst (das Feld erscheint im Wizard nicht) noch übermittelt (`E7404519` bleibt
leer, auch wenn ein Altwert gesetzt ist). Die Firma steht dafür in `E7404513` (Zeile 1), die Anrede
ist `07`, der Ausweis erfolgt über `E7404595` (Wirtschafts-IdNr) oder `E7404573` (Steuernummer).
Die Persistenz speichert die IdNr weiterhin nur als Hash – für juristische Personen irrelevant.

Dabei gefunden und behoben: `Erg_Angaben` stand in BY, HH und NI vor den Eigentümern, das Schema
verlangt den Block dort **danach** – jedes XML dieser drei Länder war schema-invalid.

## Offene Lücken (Stand 01.12.2026)

**Empfangsvollmacht (`Empfangsv`): geschlossen.** Der Block ist in Schritt 1 erfassbar
(`E7404610`–`E7412901`), Hessen über `Bescheidadresse` (`E7404620`, `E7404641`, `E7411601`).
Eine Person aus den Stammdaten kann als Standard-Empfangsbevollmächtigter markiert werden und
wird beim Anlegen einer Meldung vorbelegt; im Wizard bleibt sie abwählbar und ersetzbar.
Konzept und Umsetzung: [`konzept-empfangsvollmacht.md`](konzept-empfangsvollmacht.md).

**Alle zuvor hier geführten Maskenlücken sind geschlossen:** gesetzlicher Vertreter
(`E7415201–5603`), mehrere Gemeinden (`E7401190`), Befreiung nicht abgrenzbar
(`E7441101`, `E7440301`), abgrenzbare Befreiungsflächen (BY/HH/NI `E7440801–03`/`E7440404`,
GW4 `E7440202`/`E7403164`/`E7403163`) und die Anlage GW4 in Baden-Württemberg
(`E7401362`, `E7440401`, `E7421365`, `E7440502`, `E7403165`, `E7403166`).

**Ergänzende Angaben zur Feststellungserklärung** (`E7486500`/`E7411707`/`E7413001` +
`E7411702`) fehlten vollständig: Der Block war weder im DTO noch im Builder noch im Wizard
vorhanden – die Felder erschienen nur in der Lückenliste der Quotenmessung, nicht als
Eingabefeld. Ursache war eine Fehleinschätzung als „Verfahrensangabe"; tatsächlich sind es
freiwillige Angaben des Steuerpflichtigen. Seit `3d569df` in Schritt 1 erfassbar: Bundesmodell,
BY und NI mit `E7486500` (Auswahl 1–4), BW und HH mit `E7411707`, HE mit `E7413001` (jeweils
Ja/Nein), dazu der Freitext `E7411702`. Hessen führt den Block **nach** den Eigentümern, alle
anderen Modelle davor – eine falsche Position ist ein Schemafehler.

Offen ist nur noch die **Neuvermessung der Schemafeld-Quote** – jetzt nachgeholt:

| Modell | Schemafelder | vom Builder referenziert | Quote |
|---|---:|---:|---:|
| Bundesmodell | 245 | 209 | 85,3 % |
| Baden-Württemberg | 182 | 152 | 83,5 % |
| Bayern | 206 | 161 | 78,2 % |
| Hessen | 179 | 122 | 68,2 % |
| Hamburg | 202 | 158 | 78,2 % |
| Niedersachsen | 209 | 163 | 78,0 % |
| **Gesamt** | **1223** | **965** | **78,9 %** |

Die Quote zählt Feldkennungen, die der Builder überhaupt schreiben kann – nicht die Felder
eines konkreten Falls. Die 52 offenen Felder des Bundesmodells sind überwiegend
`Unterschrift` (10) und `Empfangsv` (7, Verfahrensfelder ohne Eingabe), Auslands-/Postfach­varianten
und die weitere Nutzflächen-Aufteilung.

## Konsistenzprüfung Dialog ↔ Builder (Stand 01.12.2026)

Alle Eingabefelder des `Zusatzangaben`-Objekts wurden in beide Richtungen geprüft:

- **79 Properties**, keine ohne Referenz in der Maske
- keine Eigenschaft, die im Dialog erfasst, aber vom Builder nicht ausgegeben wird

Damit gibt es weder tote Eingabefelder noch stille Datenverluste in diesem Objekt.

### Historische Liste (erledigt)

**Gesetzlicher Vertreter:** `E7415101–5701` (Anrede, Name, Anschrift) je Eigentümer.

**Mehrere Gemeinden:** `E7401190`, wenn sich der Betrieb über Gemeinden erstreckt.

**Befreiungs-Flächen bei teilweiser Befreiung:** `E7440801–03`, `E7440501–10`.

**Baden-Württemberg GW4:** Denkmal und Vergünstigung werden in BW über den Vordruck GW4
erklärt, den der Export nicht erzeugt. Die Maske blendet den Schalter dort aus und weist
darauf hin.
