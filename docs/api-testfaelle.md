# API-Testfälle (ELSTER-API)

Stand 01.12.2026 · `tests/GrundsteuerPortal.Tests/ElsterApiTests.cs`

## Aufbau

Die Tests laufen gegen die **echte API** über `WebApplicationFactory<Program>`: HTTP-Pipeline,
JSON-Vertrag, `ElsterAuftragMapper`, `GrundsteuerXmlBuilder` und die XSD-Prüfung der API werden
durchlaufen. Geprüft wird je Fall:

1. HTTP 200 (sonst wird die Antwort im Fehlertext ausgegeben).
2. `status = "Geprueft"` und `fehler` leer.
3. `xml` ist vorhanden.
4. Das zurückgegebene XML wird **zusätzlich** unabhängig über `ElsterSchemaPruefer` gegen das
   amtliche Schema geprüft.

## Datensätze (18)

Je Modell drei Fälle – Standard, mehrere Eigentümer mit Empfangsvollmacht, Auslandsanschrift
mit Postfach und Testmerker:

| Fall | Inhalt |
|---|---|
| `Standard` | Ein Eigentümer (juristische Person, Wirtschafts-IdNr), ein Flurstück, Wohn-/Nutzfläche, Baujahr, Bodenrichtwert |
| `MehrereEigentuemer` | Zwei Eigentümer mit Anteilen 1/2 + 1/2, Empfangsbevollmächtigter (Firma) als Bruchteilsgemeinschaft, Hausnummer mit Zusatz |
| `AuslandPostfachTestmerker` | Testmerker `700000004`, Empfangsbevollmächtigter im Ausland (PLZ `1010`, Land `038` = Österreich), Postfach, Telefon |

Modelle: Nordrhein-Westfalen (Bundesmodell), Baden-Württemberg, Bayern, Hessen, Hamburg,
Niedersachsen. Das Ordnungskriterium wird je Land automatisch als Aktenzeichen oder Steuernummer
gesetzt.

## Ablehnungsfälle (2)

| Fall | Erwartung |
|---|---|
| Falsches Ordnungskriterium (Hamburg mit `A` statt `S`) | 422, `code = AUFTRAG_UNGUELTIG`, Meldung nennt das Ordnungskriterium |
| Eigentumsanteile ergeben nicht 1 | 422, Meldung nennt die Eigentumsanteile |

## Befund aus dem ersten Lauf

Der Fall `MehrereEigentuemer` war zunächst rot: `E7404525` (Hausnummer) akzeptiert **keine
Buchstaben**. `7a` ist schema-invalid; korrekt ist Hausnummer `7` und Zusatz `a` in `E7404526`.
Die Testdaten sind entsprechend getrennt.

Nebenbefund (behoben): `EigentuemerDto` hatte kein Feld für den Hausnummerzusatz – der Auftrag
konnte ihn übergeben, er erreichte das XML beim Eigentümer aber nicht. Jetzt gibt es
`HausnummerZusatz` in DTO, Entity (`SchemaNachzug`), Mapper, Auftrag und Maske; der Builder
schreibt `E7404526`. Test: `EigentuemerHausnummerZusatz_WirdUebermittelt`.
