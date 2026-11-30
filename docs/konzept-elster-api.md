# Konzept: ELSTER-Logik in der API statt in der Anwendung

Stand: 30.11.2026 · Bezug: `GrundsteuerPortal` (Blazor Server, .NET 10, SQLite) · Status: Entwurf

## 1. Ausgangslage

Heute liegt die ELSTER-Logik im Portal: `src/GrundsteuerPortal.Core/Elster/` erzeugt aus einem
`GrundsteuerMeldungDto` das XML, und `IGrundsteuerApiService.SubmitToElsterAsync` schiebt entweder
denselben DTO an eine „ELSTER-WebAPI" (`Api:IstKonfiguriert=true`) oder führt die Aktion lokal aus
(`GrundsteuerService`). Damit existieren **zwei Implementierungen derselben Schnittstelle**, und jede
ELSTER-Regel, die im Portal steht, gilt für die API nicht automatisch.

Drei Probleme daraus:

1. **Doppelte Fachlogik.** Datenart, Feldkennungen, Schemaversion und Formatregeln sind in der
   Anwendung versioniert. Ändert ERiC ein Schema, muss das Portal neu ausgerollt werden – obwohl sich
   an der Oberfläche nichts geändert hat.
2. **Zertifikat und PIN laufen durch die Anwendung.** Das Portal hält den privaten Schlüssel
   (AES-GCM-verschlüsselt) und schickt PFX + PIN bei jeder Übermittlung über HTTP mit. Das bleibt so
   (Entscheidung: das Zertifikat liegt in der App) – damit wird die Übertragungsstrecke zur
   kritischen Stelle und braucht mTLS, Ausschluss von Protokollierung und PIN nur im Speicher.
3. **Kein verbindlicher Vertrag.** Der ausgetauschte Körper ist der komplette `GrundsteuerMeldungDto`
   mit `RowVersion`, `Status`, `Hinweise`, `Berechnung` und internen Verweisen – UI-Modell, kein
   Schnittstellenmodell. Jede Formularänderung ist damit potenziell eine API-Änderung.

## 2. Zielbild

Das Portal wird zum **Formular und Bestand**, die API zum **ELSTER-Kanal**. Der Austausch erfolgt
über einen schmalen, versionierten JSON-Vertrag; das Portal kennt weder Feldkennungen noch Schemata.

```
┌──────────────────────────┐   JSON (v1, HTTPS)   ┌───────────────────────────┐
│ GrundsteuerPortal (Web)  │ ───────────────────► │ ELSTER-API                │
│ • Wizard, Validierung UX │  Auftrag + Zertifikat│ • Datenart/Bundesland-    │
│ • Wirtschaftseinheiten   │  + Idempotenz-Key    │   Katalog (führend)       │
│ • Personen, Entwürfe     │                      │ • JSON → E88/Schema       │
│ • Zertifikat (bleibt im  │                      │ • XSD-Validierung         │
│   Portal, je Aufruf mit) │                      │ • ERiC (nutzt es nur im   │
│ • Vorgangs-ID + Status   │ ◄─────────────────── │   Speicher, legt nichts   │
└──────────────────────────┘  Ergebnis + Hinweise │   ab)                     │
        │ SQLite (Bestand)                        │ • Übermittlung, Quittung  │
        └─────────────────────                    │ • Vorgangsablage (XML)    │
                                                 └───────────────────────────┘
                                                            │ ERiC / HTTPS
                                                            ▼
                                                    ELSTER (Finanzverwaltung)
```

### 2.1 Verantwortlichkeiten

| Aufgabe | Portal | API |
|---|---|---|
| Formular, Wizard, Bedienführung | ✔ | – |
| Bestand (Wirtschaftseinheiten, Personen, Flurstücke) | ✔ | – |
| Vorprüfung auf Bedienfehler (Pflichtfeld, Format, Plausibilität) | ✔ (`ElsterFormate` bleibt) | – |
| Bundesland-Katalog (Datenart, Messzahlen, Ordnungskriterium) | liest (gecacht) | **führt** |
| Abbildung auf Feldkennungen, GW1/GW2-Aufbau | – | ✔ |
| XSD-Validierung | – | ✔ |
| Zertifikat und PIN: **liegt im Portal** (Entscheidung) | ✔ Ablage, Bereitstellung je Aufruf | nutzt es im Speicher, speichert nichts |
| Verschlüsselung und ERiC-Aufruf | – | ✔ |
| Übermittlung, Testmerker, Quittung, Fehlercodes | – | ✔ |
| Vorgangsarchiv (erzeugtes XML, ERiC-Antwort) | nur Referenz + Status | ✔ |

**Nicht** verschoben wird `ElsterFormate` (Prüfziffern von IdNr, Steuernummer, Aktenzeichen): das ist
Bedienlogik, die sofort im Formular antworten muss. Die API prüft dieselben Regeln noch einmal – sie
ist die Instanz, die ablehnt.

## 3. Der Vertrag

### 3.1 Grundsätze

* **Eigenes Modell, nicht der DTO.** Der Auftrag enthält nur, was ELSTER betrifft – kein `Id`,
  `RowVersion`, `Status`, `Berechnung`, keine `WirtschaftseinheitId`.
* **Fachliche Begriffe, keine E-Nummern.** Das Portal sendet „Bodenrichtwert", nicht `E7403011`.
* **Ableitbares wird nicht gesendet.** `DatenArt` und der Fachdaten-Namespace ergeben sich aus dem
  Bundesland; sie mitzuschicken erzeugt nur die Möglichkeit, dass beide Seiten widersprechende
  Angaben haben.
* **Zahlen als JSON-Zahl, nicht als String.** Formatierung (Dezimalkomma, zwei Nachkommastellen) ist
  ELSTER-Sache und gehört in die API.
* **Brüche explizit.** Eigentumsanteile werden als `{ "zaehler": 1, "nenner": 2 }` übertragen – ein
  `decimal` (0,5) ist nicht verlustfrei in einen Bruch zurückzurechnen und war im Altbestand die
  Quelle stiller Verschiebungen.

### 3.2 Auftrag `POST /api/elster/v1/uebermittlungen`

```jsonc
{
  "schemaVersion": "1.0",
  "clientReferenz": "3f1c9d2e-…",          // Id der Meldung im Portal (kein ELSTER-Begriff)
  "testmerker": null,                       // z. B. "700000004" für Testübermittlungen
  "erklaerung": {
    "bundesland": "HE",                     // ISO-Kurzzeichen; API leitet Datenart daraus ab
    "grundDerFeststellung": "1",            // 1 Haupt, 2 Nach, 3 Art-/Wertfortschreibung …
    "zeitraum": 2022,
    "ordnungsbegriff": {
      "art": "A",                           // A = Aktenzeichen, S = Steuernummer
      "wert": "11210815081500000"
    },
    "finanzamt": { "bundesfinanzamtsnummer": "2601", "name": "Finanzamt Musterstadt" }
  },
  "grundstueck": {
    "art": "Einfamilienhaus",               // Enum-Name des Portals, nicht der ELSTER-Code
    "lage": {
      "strasse": "Hauptstraße", "hausnummer": "12", "hausnummerZusatz": "a",
      "postleitzahl": "61209", "ort": "Echzell"
    },
    "gemarkung": "Echzell",
    "flur": "7",
    "grundbuchblatt": "4711",
    "flurstuecke": [
      { "gemarkung": "Echzell", "flur": "7", "zaehler": "142", "nenner": "3", "flaecheM2": 412 },
      { "gemarkung": "Echzell", "flur": "7", "zaehler": "143", "nenner": null, "flaecheM2": 200 }
    ],
    "grundstuecksflaecheM2": 612
  },
  "gebaeude": {
    "wohnflaecheM2": 128,
    "nutzflaecheM2": 24,
    "baujahr": 1978,
    "bodenrichtwert": 230.00,               // nur Bundesmodell und BW
    "durchschnittlicherBodenrichtwert": 210.00,
    "wohnlage": "Normal",
    "istDenkmalgeschuetzt": false,
    "istSozialerWohnungsbau": false
  },
  "eigentuemer": [
    {
      "art": "NatuerlichePerson", "anrede": "Frau",
      "vorname": "Lyra", "name": "Lange", "geburtsdatum": "1980-05-17",
      "idNr": "02476291358", "steuernummer": null, "wirtschaftsIdNr": null,
      "anschrift": { "strasse": "Hauptstraße", "hausnummer": "12", "postleitzahl": "61209", "ort": "Echzell" },
      "anteil": { "zaehler": 1, "nenner": 2 }
    },
    {
      "art": "NatuerlichePerson", "anrede": "Herr",
      "vorname": "Jonas", "name": "Lange", "geburtsdatum": "1979-03-02",
      "idNr": "11234567897",
      "anschrift": { "strasse": "Hauptstraße", "hausnummer": "12", "postleitzahl": "61209", "ort": "Echzell" },
      "anteil": { "zaehler": 1, "nenner": 2 }
    }
  ],
  "empfangsbevollmaechtigter": null,        // erst senden, wenn eine Anschrift vorliegt
  // Nur beim Übermitteln nötig, beim Prüfen optional. Liegt im Portal (siehe 5) und wird
  // je Aufruf mitgeschickt - die API speichert es nicht und protokolliert es nicht.
  "zertifikat": { "pfxBase64": "MIIN…", "pin": "12345678" }
}
```

Regeln, die die API beim Eingang durchsetzt (und deren Verletzung 422 zurückgibt):

| Prüfung | Reaktion |
|---|---|
| `bundesland` unbekannt | 422, `code: BUNDESLAND_UNBEKANNT` |
| `ordnungsbegriff.art` passt nicht zum Bundesland (z. B. `S` in Hessen) | 422, `code: ORDNUNGSBEGRIFF_FALSCH` |
| Summe der Eigentumsanteile ≠ 1 | 422, `code: ANTEILE_UNVOLLSTAENDIG` |
| `flurstuecke` leer | 422, `code: FLURSTUECK_FEHLT` |
| Pflichtfeld je Datenart fehlt (BRW in BW/Modell Bund, Fläche in HE …) | 422 mit Feldbezug |

### 3.3 Antwort

```jsonc
{
  "vorgangsId": "V-2026-000123",           // API-seitige Kennung, im Portal gespeichert
  "clientReferenz": "3f1c9d2e-…",
  "datenArt": "GrundsteuerHE",
  "status": "Uebermittelt",                // siehe 3.4
  "quittung": {
    "referenz": "ELSTER-2026-0815-47110815",
    "uebermitteltAm": "2026-11-30T12:41:07Z"
  },
  "hinweise": [                            // fachlich nicht abbildbar, aber kein Fehler
    { "schwere": "Hinweis", "feld": "bodenrichtwert",
      "meldung": "Hessen erklärt keinen Bodenrichtwert - der Lagefaktor wird von der Finanzverwaltung gebildet." }
  ],
  "fehler": [],
  "xml": null                              // nur bei ?mitXml=true (Diagnose/Support)
}
```

### 3.4 Statusmodell

Die API führt einen eigenen Vorgangsstatus; das Portal bildet ihn auf `MeldungStatus` ab:

| API-Status | Portal `MeldungStatus` | Bedeutung |
|---|---|---|
| `Angenommen` | `Entwurf` → `Übermittelt` (nach Quittung) | Auftrag gespeichert, Übermittlung läuft |
| `Uebermittelt` | `Übermittelt` | Quittung vorhanden |
| `InPruefung` | `InPruefung` | Finanzamt verarbeitet |
| `Festgestellt` | `Festgestellt` | Messbetrag liegt vor (+ `festgestellterMessbetrag`, `messbescheidAm`) |
| `Fehlgeschlagen` | `Fehlgeschlagen` | ERiC-Fehler, `fehler[]` gefüllt |
| `Storniert` | `Storniert` | Storno akzeptiert |

## 4. Endpunkte

| Methode | Pfad | Zweck |
|---|---|---|
| `POST` | `/api/elster/v1/uebermittlungen` | Auftrag prüfen, XML erzeugen, an ELSTER senden. `Idempotency-Key`-Header Pflicht. |
| `POST` | `/api/elster/v1/validierungen` | **Nur prüfen**: XSD + Fachregeln, kein Versand. Liefert `hinweise`/`fehler` und optional `xml`. |
| `GET` | `/api/elster/v1/uebermittlungen/{vorgangsId}` | Status, Quittung, Fehler, Messbetrag |
| `POST` | `/api/elster/v1/uebermittlungen/{vorgangsId}/storno` | Rücknahme |
| `GET` | `/api/elster/v1/laenderkatalog` | Datenart, Messzahlen, Ordnungskriterium, Pflichtfelder je Land (`ETag`, gecacht im Portal) |
| ~~`GET /zertifikate`~~ | entfällt | Das Zertifikat liegt im Portal; die Metadaten kennt es bereits (`ZertifikatInfoDto`). |

**Ablauf einer Übermittlung**

1. Portal: `POST /validierungen` beim Klick auf „Weiter" im letzten Schritt (schnell, kein ERiC).
   Ergebnis: Feldhinweise, die direkt im Wizard landen.
2. Portal: `POST /uebermittlungen` mit `Idempotency-Key: <clientReferenz>:<version>` und dem
   Zertifikat (PFX + PIN) im Rumpf. Die API prüft das PKCS#12 (PIN, privater Schlüssel, Ablaufdatum)
   und verwirft den Schlüssel nach dem ERiC-Aufruf.
   Den Rumpf zeigt die Oberfläche zweimal: im Prüfblatt (Schritt 4) und im Bestätigungsdialog, der
   die frühere Ja/Nein-Rückfrage ersetzt. Das Zertifikat fehlt dort bewusst und wird erst mit dem
   eigentlichen Aufruf ergänzt.
3. API: Schema prüfen → XML bauen → gegen XSD validieren → verschlüsseln → ERiC → Quittung.
4. Antwort `201` mit `vorgangsId` und Status `Uebermittelt` (Normalfall, < 10 s).
   Läuft ERiC länger als `Elster:SynchroneGrenzeSekunden` (Vorgabe 20), antwortet die API mit
   `202 Accepted` und `Location: /uebermittlungen/{id}`; das Portal pollt alle 2 s mit Backoff.
   Im Trockenlauf (`Elster:Trockenlauf=true`, Vorgabe) antwortet sie `202` mit Status `Angenommen`
   und dem ausdrücklichen Hinweis, dass nichts gesendet wurde.
5. Statuswechsel danach: Portal ruft `GET` beim Öffnen der Meldung und über einen Hintergrundjob auf.
   Optional später Webhook `POST <Portal>/api/elster/rueckmeldung` (HMAC-signiert) statt Polling.

## 5. Zertifikat (Entscheidung: bleibt in der Anwendung)

Das Übermittlungszertifikat bleibt im Portal. `ZertifikatService`, `ElsterZertifikatEntity` und
`Datenbank__ZertifikatMasterKey` bleiben unverändert. Die API ist damit **zustandslos**, was
Deployment und Schlüsselverwaltung deutlich vereinfacht – sie braucht kein Secret und kein KMS.

Der Preis: PFX und PIN sind Teil jedes Übermittlungsaufrufs. Daraus folgen harte Regeln:

| Regel | Warum |
|---|---|
| Nur über mTLS (oder gleichwertige gegenseitige Authentifizierung) | Der Aufruf enthält den privaten Schlüssel im Klartext-Base64 |
| Kein Request-/Body-Logging, keine Fehlertexte mit Rumpf | PIN und Schlüssel dürfen nicht in Logfiles landen |
| PIN nur im Speicher, nie in einer Variablen, die serialisiert wird | `ElsterZertifikatDto` hat heute schon keine Persistenz |
| PKCS#12 wird geprüft (PIN, `HasPrivateKey`, Ablaufdatum) und sofort verworfen | Fehler sollen vor dem ELSTER-Kontakt auffallen, nicht danach (`ZERTIFIKAT_UNGUELTIG`) |
| Kein Zwischenspeichern in der API, auch nicht „nur kurz" | Ein Cache wäre ein zweiter Ort für ein Geheimnis |
| Der Vorgang in der API enthält das Zertifikat nicht | Vorgangsablage speichert nur XML, Status und Quittung |

Im Konzept bleibt als Option notiert, das Zertifikat später doch in die API zu verlagern (dann
`GET /zertifikate` mit Metadaten wie in `ZertifikatInfoDto`); das ist aber ein eigener Schritt und
keine Voraussetzung für die Verlagerung der ELSTER-Logik.

## 6. Fehler

Einheitliches Format (RFC 7807 + fachliche Liste), damit das Portal nicht raten muss:

```jsonc
{
  "type": "https://api.grundsteuer.local/fehler/eric",
  "title": "ELSTER hat die Übermittlung abgelehnt",
  "status": 502,
  "code": "ERIC_ABGELEHNT",
  "detail": "Der Vorgang wurde von ELSTER zurückgewiesen.",
  "felder": [
    { "feld": "grundstueck.flurstuecke[0].flaecheM2", "eCode": "E7411001",
      "meldung": "Die Fläche muss größer als 0 sein.", "schwere": "Fehler" }
  ],
  "eric": { "rc": 610001002, "text": "…", "ticket": "…" }
}
```

Abbildung auf das Portal: `felder[]` → `ValidierungsHinweisDto` (Feld, Meldung, Schwere),
`code` → `ApiResponse.FehlerCode` – die vorhandenen Oberflächenelemente bleiben verwendbar.

Wichtig: **ERiC-Rückgabecodes mitsenden.** Ohne `rc` ist ein Supportfall nicht nachvollziehbar, und
die Finanzverwaltung fragt zuerst danach.

## 7. Sicherheit und Datenschutz

* Transport: HTTPS **mit Client-Zertifikat (mTLS)** oder OAuth2 Client Credentials; das Portal ist
  ein Server, kein Browser-Client. Da PFX und PIN je Aufruf mitgehen (Abschnitt 5), ist mTLS hier
  nicht optional, sondern Voraussetzung.
* Die IdNr ist personenbezogenes Datum und muss übertragen werden – deshalb: keine Protokollierung
  des Auftragskörpers, nur `clientReferenz`, `vorgangsId` und Status. Fehlertexte der API dürfen
  keine IdNr enthalten.
* Vorgangsarchiv in der API: XML enthält die IdNr im Klartext. Aufbewahrung begrenzen (z. B. 12
  Monate, konfigurierbar), Zugriff nur über `vorgangsId`, Löschjob.
* Das erzeugte XML verlässt die API nur auf ausdrückliche Anforderung (`?mitXml=true`, Berechtigung
  `elster.diagnose`), weil es den kompletten Steuerfall enthält.
* Auftragsverarbeitung: läuft die API bei einem Dritten, ist ein AV-Vertrag nötig; bei eigener
  Betriebsumgebung genügt die bestehende Regelung.

## 8. Versionierung

* Pfadversion `/v1` **und** `schemaVersion` im Körper. Beide sind nötig: die Pfadversion bricht bei
  strukturellen Änderungen, `schemaVersion` erlaubt additive Änderungen ohne neuen Pfad.
* Nur additive Änderungen innerhalb von `1.x` (neue optionale Felder). Entfernen oder Umbenennen
  ⇒ `/v2` mit Übergangszeit, in der beide Pfade bedient werden.
* Der Landes-/Datenarten-Katalog ist **Daten**, nicht Code: `GET /laenderkatalog` liefert ihn mit
  `ETag`; das Portal cacht ihn bis zur nächsten Änderung.
* Schemaversion von ERiC wird in der Antwort mitgeliefert (`"ericVersion": "56.0"`), damit ein
  Supportfall zuordenbar ist, ohne Logs zu durchsuchen.

## 9. Abbildung auf das Grundsteuerportal

### 9.1 Projekte

Entschieden: die API wird **ein neues Projekt in dieser Solution**, kein eigenes Repository.

```
src/
  GrundsteuerPortal.Elster.Api/         ANGELEGT  Minimal API, Vertrag, XSD-Prüfung, Vorgangsablage
        Contracts/                      ElsterAuftrag, ElsterAntwort, ElsterFeldHinweis
        Mapping/ElsterAuftragMapper.cs  Auftrag → Meldungsmodell (Übergang, wandert später mit)
        Services/                       ElsterAuftragsDienst, ElsterSchemaPruefer, VorgangsAblage
        Schemas/                        die sechs amtlichen XSD + QUELLE.md
  GrundsteuerPortal.Contracts/          SCHRITT 1  JSON-Vertrag als eigenes Paket, von Portal und API genutzt
  GrundsteuerPortal.Elster/             SCHRITT 1  XmlBuilder, ElsterFeld, ElsterWerte
                                            (verschoben aus Core/Elster, unverändert in der Logik)
  GrundsteuerPortal.Core/               bleibt: Domain, ElsterFormate (Vorprüfung), Api-DTOs
  GrundsteuerPortal.Web/                bleibt: Wizard, Bestand; ruft nur noch die API
```

Solange `GrundsteuerPortal.Elster` noch nicht existiert, verweist die API auf `Core` und übersetzt
den Auftrag über `ElsterAuftragMapper` in das Meldungsmodell. Das ist bewusst als Übergang
gekennzeichnet: der Mapper ist die einzige Stelle dieser Kopplung und entfällt in Schritt 1.
Danach arbeitet der Builder direkt auf `ElsterAuftrag` und `GrundsteuerPortal.Elster` verweist
**nicht** auf `Core` – sonst wandert die UI-Abhängigkeit mit.

### 9.2 Konkrete Änderungen im Portal

| Datei | Änderung |
|---|---|
| `Core/Elster/*` (5 Dateien) | **entfällt** – umziehen nach `GrundsteuerPortal.Elster`; das Projekt `GrundsteuerPortal.Elster.Api` ist angelegt |
| `Core/Api/IGrundsteuerApiService.cs` | `SubmitToElsterAsync(Guid id, ElsterZertifikatDto?)` → `UebermittleAsync(ElsterAuftrag auftrag, string idempotenzSchluessel, CancellationToken)`; Rückgabe `UebermittlungsErgebnisDto` statt `ApiResponse` |
| `Web/Services/GrundsteuerApiService.cs` | neuer Aufruf `POST api/elster/v1/uebermittlungen`, Übersetzung Antwort → `UebermittlungsErgebnisDto`; Fehlerbehandlung wie heute (keine Exception in die UI) |
| `Core/ElsterApi/ElsterAuftragBildner.cs` | **umgesetzt** – baut den Auftrag aus der Meldung (Portalseite des Vertrags) |
| `Web/Components/Shared/ElsterAuftragVorschau.razor` | **umgesetzt** – zeigt das JSON im letzten Wizard-Schritt (standardmäßig aufgeklappt) |
| `Web/Components/Shared/ElsterUebermittlungDialog.razor` | **umgesetzt** – ersetzt die Ja/Nein-Rückfrage beim Absenden: Warntext plus der Auftrag, der gleich rausgeht |
| `Web/Services/GrundsteuerService.cs` | lokaler Pfad: darf bauen, aber nur für die Vorschau – oder ersatzlos auf den Mock umstellen |
| `Web/Services/MockGrundsteuerApiService.cs` | erzeugt ein **festes** Beispiel-XML (Kopie eines Golden Files aus dem ELSTER-Testprojekt), damit die Oberfläche ohne API vollständig bedienbar bleibt |
| `MeldungMapper` / Entities | neue Felder `ElsterVorgangsId`, `ElsterQuittung`, `ElsterFehlerCode` (Schema über `SchemaNachzug.cs`, kein Migrationsordner) |
| `Program.cs` | zweiter Typed HttpClient `elsterApi`; Registrierung wie `Api:IstKonfiguriert` |
| `appsettings.json` | `ElsterApi: { BasisAdresse, IstKonfiguriert, TimeoutSekunden }` |
| `Web/Services/ZertifikatService.cs` | **unverändert** – das Zertifikat bleibt in der App (Entscheidung) |
| `deploy/helm`, `deploy/openshift`, `docker-compose.yml` | neuer Dienst `elster-api`; **kein** Secret für die API, weil sie nichts speichert |

### 9.3 Was im Portal bleibt und bleiben muss

* `ElsterFormate` (Prüfziffern, Feldformate): sofortige Rückmeldung im Formular.
* `BundeslandKatalog`: nur noch als **Cache** des Katalogs aus der API. Bis der Endpunkt existiert,
  bleibt die Tabelle im Portal – die API ist dann führend und die Abweichung wird im Test erkannt
  (siehe 10.3).
* `MeldungStatus`, `ValidierungsHinweisDto`, `ApiResponse`: unverändert, damit die Oberfläche nicht
  umgebaut werden muss.

## 10. Tests

1. **Fachlogik in der API** – die vorhandenen 100 Tests wandern mit `Core/Elster` und bleiben
   unverändert gültig: XSD-Validierung aller sechs Datenarten, Golden Files, Formatregeln. Sie sind
   der Grund, warum die Verlagerung risikoarm ist: die Logik ist bereits gegen das amtliche Schema
   abgesichert, nicht gegen Vermutungen.
2. **Vertragstests** – aus `docs/elster-fachdaten-mapping.md` wird je Bundesland ein
   Golden-JSON erzeugt; beide Seiten prüfen es (Portal: „kann ich den Auftrag erzeugen?", API:
   „erzeugt dieser Auftrag genau dieses XML?").
3. **Katalog-Abgleich** – Test, der `BundeslandKatalog` im Portal gegen `GET /laenderkatalog`
   vergleicht. Solange beide existieren, ist das die Bremse gegen Auseinanderlaufen.
4. **Portal ohne API** – `MockGrundsteuerApiService` liefert deterministische Antworten aus den
   Golden Files; die UI-Tests laufen ohne Netz.
5. **Lasttest** – ERiC ist zustandsbehaftet und nicht parallelisierbar pro Zertifikat; die API
   serialisiert Aufrufe je Zertifikat (Semaphore), das gehört in den Test.

## 11. Migration in vier Schritten

| Schritt | Inhalt | Abschlusskriterium |
|---|---|---|
| 1 | `Contracts` + `Elster` als eigene Projekte, Builder auf `ElsterAuftrag` umgestellt, Tests grün | Build grün, 100 Tests grün, Portal unverändert |
| 2 | `Elster.Api` mit `validierungen` und `mitXml=true`, noch **ohne** ERiC/Versand | Portal-Vorschau zeigt XML aus der API; Abweichung zu lokalem Builder = 0 |
| 3 | Versand über ERiC (liberic einbinden), Zertifikat kommt je Aufruf aus dem Portal, `Elster:EricAktiv=true` | Testübermittlung mit Testmerker `700000004` liefert eine Quittung; Echtfall in der Testregion |
| 4 | `Core/Elster` entfernen, Portal schaltet `ElsterApi:IstKonfiguriert=true` | Portal enthält keine ELSTER-Regeln mehr; `ElsterFormate` und `ZertifikatService` unverändert |

Rückfallweg: bis Schritt 4 bleibt der lokale Pfad per Konfiguration wählbar. Das ist die
Versicherung – und die einzige Stelle, an der doppelte Logik kurzzeitig toleriert wird.

## 12. Risiken und offene Fragen

| Risiko | Wirkung | Gegenmaßnahme |
|---|---|---|
| ERiC braucht eine native Bibliothek (liberic) – im Container nur mit passender glibc/Architektur | API startet nicht | API-Image auf Debian-basiertem Runtime, Start-Selbsttest (`/healthz` prüft `liberic.so`) |
| Zertifikat ist Teil jedes Aufrufs (Abschnitt 5) | Schlüssel und PIN auf der Leitung | mTLS verpflichtend, kein Body-Logging, PIN nur im Speicher |
| Vorgangsablage liegt vorerst im Arbeitsspeicher | Neustart verliert Vorgänge, mehrere Instanzen teilen nichts | Tabelle bzw. verteilter Cache, bevor mehr als eine Instanz läuft |
| Umstellung während offener Vorgänge | Meldungen ohne Quittung | Portal erst umschalten, wenn alle offenen Vorgänge quittiert sind |
| ERiC ist nicht threadsicher und nicht beliebig parallelisierbar | Wartezeit bei vielen Meldungen | Aufrufe in der API serialisieren + `202`-Modus; Batch-Übermittlung als Ausbaustufe |
| Zwei Kataloge (Portal-Cache, API) laufen auseinander | falsche Pflichtfelder in der UI | Katalog-Abgleich als Test (10.3) |
| IdNr im Vorgangsarchiv | Datenschutz | Aufbewahrungsfrist + Löschjob, Zugriff nur über Berechtigung |

**Entschieden:**

1. Die API ist ein **neues Projekt in dieser Solution** (`src/GrundsteuerPortal.Elster.Api`), kein
   eigenes Repository.
2. Das **Zertifikat bleibt in der Anwendung** und wird je Aufruf mitgeschickt; die API ist
   zustandslos.

**Noch offen:**

3. Bleibt der Bestand (Meldungen, Wirtschaftseinheiten) im Portal, oder wandert er mit in die API?
   Die Empfehlung oben lässt ihn im Portal – sonst wird die API zur vollständigen Backend-Anwendung
   und der Schnitt ist nicht mehr klein.
4. ERiC-Aufrufe serialisieren: global (einfach, aber ein Engpass) oder je Zertifikats-Fingerabdruck
   (mehr Durchsatz, mehr Zustand)? Ohne ERiC-Anbindung nicht zu beantworten.

---

## 13. Stand der Umsetzung

| Baustein | Stand |
|---|---|
| Projekt `GrundsteuerPortal.Elster.Api` (Minimal API) | **angelegt und lauffähig** |
| JSON-Vertrag v1 (`Contracts/ElsterAuftrag.cs`, `ElsterAntwort.cs`) | **umgesetzt** |
| Fachliche Prüfungen (Bundesland, Ordnungskriterium, Anteile, Pflichtfelder je Modell) | **umgesetzt**, exakte Bruchprüfung ohne Rundung |
| XML-Erzeugung über den vorhandenen Builder | **umgesetzt** |
| XSD-Validierung im Betrieb (`ElsterSchemaPruefer`) | **umgesetzt**; die Schemata liegen jetzt in `src/GrundsteuerPortal.Elster.Api/Schemas/` und werden vom Test mitgenutzt (eine Quelle, kein Auseinanderlaufen) |
| Idempotenz (`Idempotency-Key`) und Vorgangsabfrage | **umgesetzt** (Ablage im Arbeitsspeicher) |
| JSON-Vorschau im Portal (Schritt 4 und im Bestätigungsdialog, mit Kopierfunktion) | **umgesetzt** – Auftrag entsteht aus `ElsterAuftragBildner`, serialisiert mit denselben Optionen, die die API liest |
| Grundsteuer A (GW3/GW3A): Nutzungen je Flurstück, Flächenausstattung, Tierbestand | **umgesetzt** – im Portal als eigener Abschnitt in Schritt 2, im Vertrag als `landwirtschaft` und `flurstuecke[].nutzungen` |
| Zertifikatsprüfung (PKCS#12, PIN, privater Schlüssel, Ablauf) | **umgesetzt**, ohne Speicherung |
| Trockenlauf (`Elster:Trockenlauf=true`) | **umgesetzt**: prüft und baut, sendet nichts, sagt das auch |
| ERiC-Anbindung (`liberic`) und echte Quittung | **offen** – `Elster:EricAktiv=true` antwortet bewusst mit `503 ERIC_NICHT_INTEGRIERT`, statt Erfolg zu behaupten |
| Portal auf die API umstellen | **offen** (Schritt 4), `Core/Elster` liegt noch im Portal |

Nachgewiesen mit laufender API und HTTP-Aufrufen: `GET /healthz` meldet alle sechs Schemata,
`POST /validierungen` liefert für Hessen schema-valides XML (0 Fehler), `POST /uebermittlungen`
liefert ohne Key `400` und mit Key `202` plus Vorgang, der zweite Aufruf mit demselben Key ist
idempotent (`200`). Abgelehnt werden: falsches Ordnungskriterium (`422`), fehlender Bodenrichtwert
in BW (`422`), Anteile 1/3 + 1/3 (`422`), unbekanntes Bundesland (`422`) – und drei Eigentümer zu je
1/3 gehen als **exakt 1/3** ins XML, nicht als 3333/10000.
