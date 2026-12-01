# Konzept: Empfangsvollmacht im Wizard

Stand 01.12.2026 · Grundlage: `Empfangsv_2269349_CType` aller sechs Schemata

> **Umgesetzt.** Block in Schritt 1 (`EmpfangsvollmachtBlock.razor`), Datenmodell
> `EmpfangsbevollmaechtigterDto` (JSON-Spalte), Builder mit HE-Sonderfall und den drei
> Telefon-Positionen. Standard-Person über das Kennzeichen an der Maske „Person"; beim Anlegen
> einer Meldung wird sie vorbelegt und ist im Wizard abwählbar oder ersetzbar.

## 1. Zweck

Der Empfangsbevollmächtigte (§ 183a AO) ist die Person, die den Grundsteuerbescheid
entgegennimmt – nicht zwingend der Eigentümer. Im XML ist das der Block `GW1/Empfangsv`.
Ohne Eintrag geht der Bescheid an den Eigentümer; das ist der Normalfall und heute der
einzige Zustand, den das Portal abbildet.

## 2. XSD-Befund

### 2.1 Bundesmodell, BW, BY, HH, NI – Block `Empfangsv`

| Element | Kennung | Typ | Pflicht |
|---|---|---|---|
| Anrede | `E7404610` | Enum (01–17, wie Eigentümer) | nein |
| Titel | `E7404614` | 1–15 Zeichen | nein |
| Vorname/Firma Zeile 1 | `E7404613` | 1–25 | nein |
| Name/Firma Zeile 2 | `E7404611` | 1–25 | nein |
| Straße | `E7404624` | 1–25 | nein |
| Hausnummer | `E7404625` | 1–4, Muster | nein |
| Hausnummerzusatz | `E7404626` | 1–10 | nein |
| Postleitzahl | `E7404640` | 5-stellig, Muster | nein |
| Postfach | `E7404627` | 1–6 | nein |
| Ort | `E7404622` | 1–25 | nein |
| Postleitzahl Ausland | `E7412802` | 1–12 | nein |
| Land | `E7404630` | Enum `StaatId` | nein |
| Telefon | `E7412201` | 1–16 | nein |
| Bruchteilsgemeinschaft | `E7412901` | Ja/Nein | nein |

Alle Elemente sind `minOccurs="0"` – das Schema erzwingt nichts. Fachlich sinnvoll ist der
Block nur vollständig (Name, Straße, PLZ, Ort), sonst kann kein Bescheid zugestellt werden.

### 2.2 Hessen – Block `Empfangsv/Bescheidadresse`

Hessen kapselt die Anschrift in einen eigenen Block `Bescheidadresse_864540994_CType`.
Die Kennungen sind überwiegend identisch, drei weichen ab:

| Element | HE-Kennung | statt |
|---|---|---|
| Postleitzahl Ausland | `E7404620` | `E7412802` |
| PLZ-Zusatz (5-stellig) | `E7404641` | — (nur HE) |
| Bruchteilsgemeinschaft | `E7411601` | `E7412901` |

### 2.3 Position im Dokument

Die Reihenfolge unterscheidet sich je Modell – eine falsche Position ist ein Schemafehler:

| Modell | `Empfangsv` steht … |
|---|---|
| Bundesmodell | nach `Gemarkungen`, **vor** `Erg_Angaben` |
| Baden-Württemberg | nach `Gemarkungen`, **vor** `Mitwirkung`/`Erg_Angaben` |
| Bayern, Hamburg, Niedersachsen | **nach** `Erg_Angaben` (und nach den Eigentümern) |
| Hessen | **nach** `Erg_Angaben`, vor `Unterschrift` |

## 3. Ist-Stand im Portal

- `GrundsteuerMeldungDto` kennt nur `BevollmaechtigterName` und `BevollmaechtigterIdNr`.
- Der Builder schreibt **nichts**; er setzt lediglich einen Hinweis: „ELSTER verlangt im
  Empfangsbevollmächtigten-Block eine vollständige Anschrift; die Meldung führt nur Name und
  IdNr – der Block bleibt deshalb leer."
- Der Wizard fragt die Felder nicht ab; in der Feldquotenmessung fehlen dadurch 7 Kennungen.

Kurz: Die Empfangsvollmacht ist heute **nicht abbildbar**, obwohl das Schema sie vorsieht.

## 4. Zielbild

### 4.1 Datenmodell

Neues Objekt `EmpfangsbevollmaechtigterDto`, eigenständig neben `Lage`:

```csharp
public sealed class EmpfangsbevollmaechtigterDto
{
    public bool Vorhanden { get; set; }                 // Schalter im Wizard
    public EigentuemerArt Art { get; set; }             // natürliche/juristische Person
    public Anrede Anrede { get; set; }
    public string? Titel { get; set; }
    public string? Vorname { get; set; }                // Zeile 1 bei Personen
    public string? Name { get; set; }                   // Firma bzw. Nachname
    public string? Strasse { get; set; }
    public string? Hausnummer { get; set; }
    public string? HausnummerZusatz { get; set; }
    public string? Postleitzahl { get; set; }
    public string? Postfach { get; set; }
    public string? Ort { get; set; }
    public bool ImAusland { get; set; }
    public string? AuslandsPostleitzahl { get; set; }
    public string? Land { get; set; }                   // Schlüssel aus Laender.cs
    public string? Telefon { get; set; }
    public bool IstBruchteilsgemeinschaft { get; set; } // E7412901 / E7411601
}
```

**Persistenz:** eigene JSON-Spalte `EmpfangsbevollmaechtigterJson` in `GrundsteuerMeldungEntity`
(analog `Zusatzangaben`), nicht 16 Einzelspalten. Begründung: Der Block wird nie gefiltert oder
sortiert, hat aber modellabhängige Varianten – das spricht für ein JSON-Objekt. `SchemaNachzug`
legt die Spalte nach.

**Kompatibilität:** `BevollmaechtigterName`/`BevollmaechtigterIdNr` entfallen; bestehende
Meldungen mit diesen Feldern werden beim Laden in `Vorhanden = true` + `Name` überführt.

### 4.2 Wizard-Integration

**Ort:** Schritt 1 „Allgemeine Angaben", direkt **nach** den ergänzenden Angaben und **vor** dem
Weiter-Schritt. Begründung: Der Empfangsbevollmächtigte gehört zum Kopf der Erklärung, nicht zu
Grundstück, Eigentümern oder Berechnung – und er ist unabhängig vom Modell derselbe Block.

**Aufbau:**

```
┌ Empfangsvollmacht ────────────────────────────────────────────┐
│ [ ] Ein anderer Empfangsbevollmächtigter (§ 183a AO)          │
│                                                               │
│  ─ nur wenn aktiv ─                                           │
│  (•) Natürliche Person   ( ) Juristische Person               │
│  Anrede [Herr ▾]  Titel [____]                                │
│  Vorname [__________]  Name [__________]                      │
│  Straße [__________]  Nr. [____]  Zusatz [______]             │
│  PLZ [_____]  Ort [__________]  Postfach [______]             │
│  [ ] Auslandsanschrift → Land [Deutschland ▾]  PLZ [______]   │
│  Telefon [______________]                                     │
│  [ ] Ist einer der Eigentümer (Bruchteilsgemeinschaft)        │
│                                                               │
│  [ Aus Eigentümer 1 übernehmen ]                              │
└───────────────────────────────────────────────────────────────┘
```

**Verhalten:**

1. **Standard aus.** Ohne Häkchen schreibt der Builder keinen `Empfangsv`-Block – der Bescheid
   geht an den Eigentümer. Kein Pflichtfeld, keine Validierung.
2. **Vorbelegung:** „Aus Eigentümer 1 übernehmen" kopiert Anrede, Name, Vorname und Anschrift
   des ersten Eigentümers. Das ist der häufigste Fall (Ehegatte/GbR-Gesellschafter).
3. **Anrede-Feld** folgt demselben Muster wie beim Eigentümer: bei juristischer Person wird
   automatisch `07` (Firma) gesetzt, das Vorname-Feld entfällt, der Name ist die Firma.
4. **Bruchteilsgemeinschaft-Häkchen** (`E7412901`/`E7411601`) erscheint nur, wenn die Meldung
   mehrere Eigentümer hat – sonst ist die Aussage sinnlos.
5. **Kein eigener Wizard-Schritt.** Der Block ist zu klein für einen Schritt und würde die
   lineare Führung (Allgemein → Grundstück → Eigentümer → Berechnung) aufbrechen.

### 4.3 Validierung

| Regel | Schwere |
|---|---|
| `Vorhanden = true`, aber Name fehlt | Fehler |
| `Vorhanden = true`, aber Straße oder Ort fehlt | Fehler |
| `Vorhanden = true`, aber weder PLZ noch Auslands-PLZ | Fehler |
| Ausland gewählt, Land fehlt | Fehler |
| Telefon gesetzt, aber nicht 1–16 Zeichen | Hinweis |
| `IstBruchteilsgemeinschaft`, aber nur ein Eigentümer | Hinweis |

Die Regeln liegen in `MeldungsValidator` bei den allgemeinen Angaben, nicht im Builder.

### 4.4 Builder

Ein Block je Modell, mit den HE-Sonderfällen:

```csharp
var empfang = BaueEmpfangsv(m, fam, fach, hinweise);   // leer, wenn !Vorhanden
if (empfang.HasElements)
{
    // Position je Datenart (siehe 2.3)
}
```

- Bundesmodell/BW: vor `Erg_Angaben`
- BY/HH/NI/HE: nach `Erg_Angaben`
- HE: `Empfangsv/Bescheidadresse` mit `E7404620`, `E7404641`, `E7411601`

Name-Regel wie beim Eigentümer: natürliche Person → `E7404613` Vorname, `E7404611` Name;
juristische Person → Firma in `E7404613`, Zeile 2 leer, Anrede `07`.

### 4.5 Tests

1. Theory über sechs Modelle: vollständiger Bevollmächtigter → Block vorhanden, schema-valide.
2. Bundesmodell ohne Bevollmächtigten → **kein** `Empfangsv`-Element.
3. HE: `Bescheidadresse` mit `E7404620`/`E7404641`/`E7411601`, schema-valide.
4. Juristische Person als Bevollmächtigter → Firma in `E7404613`, keine IdNr.
5. Auslandsanschrift → `E7404630` + Auslands-PLZ, keine Inlands-PLZ.
6. Validator: halb ausgefüllter Block erzeugt Fehler, leerer Block keine.

## 5. Aufwand und Risiken

| Schritt | Aufwand |
|---|---|
| DTO + Entity + `SchemaNachzug` + Mapper | 2 h |
| Builder inkl. HE-Sonderfall und Positionen | 2 h |
| Wizard-Block inkl. „Aus Eigentümer übernehmen" | 3 h |
| Validator-Regeln | 1 h |
| Tests (sechs Modelle + Sonderfälle) | 2 h |

**Risiken**

- **Position:** In vier von sechs Modellen steht der Block hinter `Erg_Angaben` – dieselbe Falle
  wie zuletzt bei den ergänzenden Angaben. Der Test muss alle sechs Modelle prüfen, nicht nur
  Bundesmodell und HE.
- **HE-Kapselung:** `Bescheidadresse` ist kein reiner Alias; drei Kennungen weichen ab. Wer die
  gemeinsame Logik zu stark vereinheitlicht, erzeugt dort Schemafehler.
- **Altbestand:** `BevollmaechtigterName` ist heute ohne Anschrift – eine Migration kann den Block
  nicht vollständig rekonstruieren und muss `Vorhanden = true` mit leerer Anschrift zulassen
  (dann Validator-Fehler, kein stiller Verlust).

## 6. API-Vertrag (JSON)

Der Auftrag `ElsterAuftrag` führt den Block als `Empfangsbevollmaechtigter`
(`BevollmaechtigterAuftrag`), damit die ELSTER-API ihn ohne Zusatzwissen verarbeiten kann:

| Feld | Bedeutung |
|---|---|
| `anrede` | Anredeschlüssel als Name (steuert `E7404610`, „Firma" → `07`) |
| `titel`, `vorname`, `name` | Personen- bzw. Firmenname (Zeile 1/2) |
| `anschrift` | Straße, Hausnummer, Zusatz, PLZ, Ort |
| `postfach` | Postfach |
| `imAusland`, `auslandsPostleitzahl`, `land` | Auslandsanschrift |
| `telefon` | Telefonnummer |
| `istBruchteilsgemeinschaft` | `E7412901` bzw. `E7411601` (HE) |

Der Bildner (`ElsterAuftragBildner`) setzt den Block nur bei `Vorhanden = true`; sonst bleibt er
`null` und wird im JSON weggelassen. Die API mappt ihn in `ElsterAuftragMapper.ZuMeldung` zurück
ins DTO (Art wird aus der Anrede abgeleitet: „Firma" → juristische Person) und erzeugt daraus
`GW1/Empfangsv` an der modellspezifischen Position. Beide Richtungen sind durch
`ElsterAuftrag_EnthaeltEmpfangsvollmachtUndDieApiErzeugtDenBlock` abgedeckt.

## 7. Offene Entscheidungen

1. **Eigener Abschnitt oder Teil von Schritt 1?** Empfehlung: Block in Schritt 1 (siehe 4.2).
2. **Mehrere Bevollmächtigte?** Das Schema erlaubt `maxOccurs="1"` – nur einer. Keine Liste nötig.
3. **Telefon Pflicht?** Schema: nein. Empfehlung: optional, aber im Formular sichtbar, weil die
   Finanzämter Rückfragen sonst nicht stellen können.
4. **Altfeld `BevollmaechtigterIdNr`:** Die IdNr ist für die Zustellung nicht nötig; das Feld
   entfällt mit dem Umbau (juristische Personen ohnehin ohne IdNr).
