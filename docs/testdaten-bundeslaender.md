# Testdaten: Ordnungskriterium je Bundesland

Für jedes Bundesland ein **fiktiver, aber formal gültiger** Wert für das Ordnungskriterium der
Grundsteuererklärung – also entweder ein Aktenzeichen oder eine Steuernummer, je nachdem, was das
Land in ELSTER erwartet.

> **Nur zum Testen.** Die Werte sind rechnerisch gültig (Länge, Aufbau, Prüfziffer, zugelassene
> Bundesfinanzamtsnummer), gehören aber zu keinem realen Grundstück. Nicht an ein echtes Finanzamt
> übermitteln.

Die Tabelle ist gleichzeitig die Datenquelle für den Test
`Testdaten_AlleBundeslaender_HabenGueltigesOrdnungskriterium`: Er liest diese Datei und prüft jeden
Wert gegen `ElsterFormate`. Wird ein Wert geändert, muss er die Prüfung bestehen.

| Bundesland | Ordnungskriterium | Wert (Ziffern) | Anzeige (Bescheid) |
|---|---|---|---|
| Baden-Württemberg | Aktenzeichen | 2800100010010052 | 28/001/0001/001/005/2 |
| Bayern | Aktenzeichen | 10200010000010013 | 102/000/1000/001/001/3 |
| Berlin | Steuernummer | 1100000100014 | 1100 001 00014 |
| Brandenburg | Aktenzeichen | 04600020000010011 | 046/000/2000/001/001/1 |
| Bremen | Steuernummer | 2457000100018 | 2457 001 00018 |
| Hamburg | Steuernummer | 2216000100014 | 2216 001 00014 |
| Hessen | Aktenzeichen | 2600100010010054 | 26 001 0001 001 005 4 |
| Mecklenburg-Vorpommern | Aktenzeichen | 07200050000010016 | 072/000/5000/001/001/6 |
| Niedersachsen | Aktenzeichen | 2331300010010006 | 23/313/0001/001/000/6 |
| Nordrhein-Westfalen | Aktenzeichen | 1013542211060 | 101/354-2-21106.0 |
| Rheinland-Pfalz | Aktenzeichen | 70100010000010010 | 701/000/1000/001/001/0 |
| Saarland | Aktenzeichen | 01000010000010016 | 010/000/1000/001/001/6 |
| Sachsen | Aktenzeichen | 20200010000010018 | 202/000/1000/001/001/8 |
| Sachsen-Anhalt | Aktenzeichen | 10200030000010013 | 102/000/3000/001/001/3 |
| Schleswig-Holstein | Steuernummer | 2171000100015 | 2171 001 00015 |
| Thüringen | Aktenzeichen | 15100040000010015 | 151/000/4000/001/001/5 |

## Wie die Werte aufgebaut sind

**Aktenzeichen, 17 Stellen** – Bayern, Brandenburg, Mecklenburg-Vorpommern, Rheinland-Pfalz,
Saarland, Sachsen, Sachsen-Anhalt, Thüringen:
`xxx/xxx/xxxx/xxx/xxx/p`. Prüfziffer = Einerstelle der gewichteten Summe (Gewichte 5,4,3,2,7,6,5,4,
3,2,7,6,5,4,3,2).

**Aktenzeichen, 16 Stellen** – Hessen und Baden-Württemberg:
`xx/xxx/xxxx/xxx/xxx/p`. Verdopplungsverfahren: ungerade Stellen verdoppeln, Quersummen addieren,
Prüfziffer = Aufrunden auf die nächste Zehnerzahl.

**Aktenzeichen, 16 Stellen** – Niedersachsen:
`xx/xxx/xxxx/xxx/xxx/p`. Gewichte 1,3,7 im Wechsel, Prüfziffer = Einerstelle der Summe.

**Aktenzeichen, 13 Stellen** – Nordrhein-Westfalen:
`xxx/xxx-G-xxxxx.p`. Gewichte 1,2,3,4,7,8,9,2,3,4,7,8, Prüfziffer = Einerstelle der Summe.

**Steuernummer, 13 Stellen** – Berlin, Bremen, Hamburg, Schleswig-Holstein:
`FFFF0BBBUUUUP` (4 Stellen Bundesfinanzamtsnummer, eine 0, 3 Stellen Bezirk, 4 Stellen
Unterscheidungsnummer, Prüfziffer). Die 5. Stelle ist immer 0, der Bezirk nie 000/998/999, die
Bundesfinanzamtsnummer liegt im zugelassenen Nummernkreis des Landes. Prüfziffer nach dem
11er-Verfahren (Berlin mit den Varianten A/B, Rheinland-Pfalz mit dem modifizierten Verfahren).

## Verwendung

In der Meldungsmaske (Schritt „Allgemeine Angaben") das passende Bundesland wählen und den Wert aus
der Spalte **Wert (Ziffern)** eintragen. Trennzeichen sind nicht nötig – das Portal normalisiert die
Eingabe und zeigt die Bescheid-Schreibweise daneben an. Bei den vier Steuernummer-Ländern steht das
Feld „Steuernummer", in allen anderen „Aktenzeichen".
