# GrundsteuerPortal.Elster.Api

ELSTER-Kanal des Grundsteuerportals. Das Portal schickt einen JSON-Auftrag, diese API prüft ihn,
erzeugt die Fachdaten (GW1/GW2/Vorsatz), validiert sie gegen das amtliche Schema und übermittelt sie
an ELSTER. Konzept und Begründungen: [`docs/konzept-elster-api.md`](../../docs/konzept-elster-api.md).

## Starten

```bash
dotnet run --project src/GrundsteuerPortal.Elster.Api
# Standard: http://localhost:5000 (bzw. ASPNETCORE_URLS)
```

Im Trockenlauf (`Elster:Trockenlauf=true`, Vorgabe) wird geprüft und gebaut, aber **nichts gesendet** –
die Antwort sagt das ausdrücklich. Echtversand braucht die ERiC-Bibliothek und ist noch nicht
implementiert (`Elster:EricAktiv=true` ⇒ `503 ERIC_NICHT_INTEGRIERT`).

## Endpunkte (Vertrag v1)

| Methode | Pfad | Zweck |
|---|---|---|
| `GET` | `/healthz` | Lebt die API, welche Schemata sind geladen? |
| `GET` | `/api/elster/v1/laenderkatalog` | Datenart, Ordnungskriterium, Pflichtangaben je Bundesland |
| `POST` | `/api/elster/v1/validierungen` | Prüfen und XML erzeugen, kein Versand |
| `POST` | `/api/elster/v1/uebermittlungen` | Übermitteln; `Idempotency-Key` ist Pflicht |
| `GET` | `/api/elster/v1/uebermittlungen/{vorgangsId}` | Status, Quittung, Fehler |

## OpenAPI

Die Beschreibung entsteht aus den Endpunkten und den Vertragstypen – sie wird nicht von Hand
gepflegt:

* **zur Laufzeit:** `GET /openapi/v1.json` (OpenAPI 3.1, inklusive Schemas für Auftrag und
  Antwort)
* **im Repository:** `openapi.json` neben diesem Projekt. Die Datei wird bei jedem Build neu
  erzeugt (`OpenApiGenerateDocuments`) und ist eingecheckt, damit Client-Generatoren und Reviews
  sie ohne laufenden Dienst lesen können.
* **Absicherung:** `tests/GrundsteuerPortal.Tests/OpenApiTests.cs` prüft, dass alle fünf Pfade,
  der Pflicht-Header `Idempotency-Key` und die Vertragstypen enthalten sind.

Zum Erzeugen ohne Build-Tool:

```bash
curl -s http://localhost:5000/openapi/v1.json -o src/GrundsteuerPortal.Elster.Api/openapi.json
```

## Beispiel

```bash
curl -sS -X POST http://localhost:5000/api/elster/v1/validierungen \
  -H 'Content-Type: application/json' \
  --data @auftrag.json | jq '{status, datenArt, fehler, hinweise}'
```

Für die Übermittlung zusätzlich `-H 'Idempotency-Key: <clientReferenz>:1'` und im Rumpf
`"zertifikat": { "pfxBase64": "…", "pin": "…" }`. Das Zertifikat bleibt in der Anwendung, wird hier
nur geprüft und nach dem Aufruf verworfen.

## Betriebsmittel

* `Schemas/*.xsd` – die sechs amtlichen Fachschemata; ohne sie lehnt die API jede Übermittlung ab,
  statt ungeprüft zu senden. Herkunft: siehe `Schemas/QUELLE.md`.
* Konfiguration: `Elster:Trockenlauf`, `Elster:EricAktiv`, `Elster:HerstellerId`,
  `Elster:SchemaVerzeichnis`, `Elster:ProduktName`, `Elster:ProduktVersion`,
  `Elster:DatenLieferant`, `Elster:Copyright`.

## Grenzen des aktuellen Stands

* Vorgänge und Idempotenzschlüssel liegen im Arbeitsspeicher – ein Neustart verliert sie.
* Es gibt keine Authentifizierung. Vor dem Produktivbetrieb: mTLS (der Rumpf enthält Zertifikat und
  PIN) und Rollen für den Diagnose-Zugriff auf das erzeugte XML.
* Der Auftragsmapper übersetzt in das Meldungsmodell des `Core`; mit Schritt 1 der Migration
  arbeitet der Builder direkt auf dem Auftrag.
