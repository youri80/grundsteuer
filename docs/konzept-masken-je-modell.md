# Workflow je Grundsteuermodell

Stand: 30.11.2026 · Grundlage: die sechs ELSTER-Fachschemata in
`src/GrundsteuerPortal.Elster.Api/Schemas/`.

Der Dialog **„Meldung erfassen"** hat vier Schritte. Die Schrittfolge ist für alle Modelle
gleich (Orientierung), aber **Inhalt, Titel und Pflichtfelder richten sich nach dem Modell**.
Damit hat jedes Modell seine eigene Maske, ohne dass sechs getrennte Wizards gepflegt werden
müssen.

| Modell | Datenart | Schritt 2 heißt | Kernfragen |
|---|---|---|---|
| Bundesmodell | Grundsteuerwert | Grundstück und Wert | Flurstücke, Flächen, Bodenrichtwert, Baujahr, Vergünstigungen |
| Modifiziertes Bodenwertmodell | GrundsteuerBW | Grund und Boden | Fläche, Bodenrichtwert, Wohnnutzung Ja/Nein |
| Wertunabhängiges Flächenmodell | GrundsteuerBY | Flächen | Flurstücke, Wohn- und Nutzfläche |
| Flächen-Faktor-Verfahren | GrundsteuerHE | Flurstücke und Flächen | Gemarkung/Flur/Fläche je Flurstück, Wohn-/Nutzfläche |
| Wohnlagenmodell | GrundsteuerHH | Flächen und Wohnlage | Flurstücke, Wohn-/Nutzfläche, Wohnlage |
| Flächen-Lage-Modell | GrundsteuerNI | Flächen und Lage | Flurstücke, Flächen, Bodenrichtwerte (Vorschau) |
| Grundsteuer A | Grundsteuerwert (GW3/GW3A) | Betrieb (GW3/GW3A) | Flurstücke mit Nutzungen, Flächenausstattung |

---

## Gemeinsamer Ablauf

1. **Allgemeine Angaben** – Bundesland, Erklärungsart, GW1 (Art der wirtschaftlichen Einheit),
   GW2 (Grundstücksart, nur wo das Schema sie kennt), Hauptfeststellungszeitpunkt, Finanzamt,
   Aktenzeichen bzw. Steuernummer.
2. **Modellspezifischer Grundstücksschritt** – siehe unten.
3. **Eigentümer** – Rechtsform, Anrede, Name, IdNr, Adresse, Geburtsdatum, Anteil.
4. **Zusammenfassung** – Prüfung, Vorschau des Messbetrags (soweit das Modell rechnet), Übermittlung.

---

## 1. Bundesmodell (Grundsteuerwert)

**Schritt 2:** Gemarkung, Gemarkungsnummer, Flur, Flurstückzähler/-nenner, Grundbuchblatt;
Grundstücksart (9 Werte); Grundstücksfläche, Wohnfläche, Nutzfläche; **Bodenrichtwert (Pflicht)**,
**Baujahr**; Denkmal/Sozialbau; Adresse; weitere Flurstücke mit Fläche und Anteil.

**Besonderheiten:** Der Grundsteuerwert wird vom Finanzamt im Ertrags-/Sachwertverfahren
ermittelt – das Portal zeigt nur den festgestellten Messbetrag, keine eigene Berechnung.

## 2. Baden-Württemberg (modifiziertes Bodenwertmodell)

**Schritt 2:** Grundstücksfläche, **Bodenrichtwert (Pflicht)**, **Wohnnutzung Ja/Nein
(E7421322)**; keine Wohn-/Nutzfläche, kein Baujahr (Bebauung ist bewertungsrechtlich
unerheblich); Adresse; Flurstücke.

**Besonderheiten:** GW1 kennt nur „Grundvermögen" (1) und „Land-/Forstwirtschaft" (3). Bei
bebautem Grundvermögen bleibt E7401310 leer; die Wohnnutzung wird über E7421322 erklärt.
Messbetrag = Fläche × Bodenrichtwert × Messzahl (1,3 ‰, Wohnen 30 % Abschlag).

## 3. Bayern (wertunabhängiges Flächenmodell)

**Schritt 2:** Flurstücke, Grundstücksfläche, **Wohnfläche und Nutzfläche**; kein
Bodenrichtwert, kein Baujahr; Adresse.

**Besonderheiten:** GW1 unterscheidet unbebaut/bebaut/Landwirtschaft; GW2 (E7401322) gibt es
nicht. Messbetrag = Äquivalenzbeträge × Messzahl (Wohnen 0,7).

## 4. Hessen (Flächen-Faktor-Verfahren)

**Schritt 2:** **Flurstücke mit Gemarkung, Flur, Zähler, Nenner, Fläche und Grundbuchblatt**;
Wohn- und Nutzfläche; Bodenrichtwert und Gemeindedurchschnitt nur für die **Vorschau** des
Lagefaktors (nicht Erklärungsinhalt); Adresse.

**Besonderheiten:** Der Lagefaktor wird von der Finanzverwaltung aus eigenen Daten gebildet.
Ohne Bodenrichtwert bleibt nur die Vorschau unbestimmt – kein Fehler.

## 5. Hamburg (Wohnlagenmodell)

**Schritt 2:** Flurstücke, Grundstücksfläche, **Wohn- und Nutzfläche**, Wohnlage
(bewertungsrelevant für die 25-%-Ermäßigung); Adresse.

**Besonderheiten:** In der XSD ist kein eigenes Wohnlage-Feld vorhanden – die Lage wird von der
Verwaltung ermittelt. Das Feld dient der Vorschau und ist als solches gekennzeichnet.

## 6. Niedersachsen (Flächen-Lage-Modell)

**Schritt 2:** Flurstücke, Grundstücksfläche, Wohn- und Nutzfläche; Bodenrichtwert und
Gemeindedurchschnitt für den **Lagefaktor** (Vorschau); Adresse.

**Besonderheiten:** Wie Hessen – der Lagefaktor ist Erklärungsinhalt nur insoweit, wie das
Land ihn aus eigenen Daten bildet; die Eingabe dient der Plausibilität.

---

## Grundsteuer A (GW3/GW3A)

**Kein siebtes Modell, sondern eine Steuerart.** Grundsteuer A ist land- und
forstwirtschaftliches Vermögen und liegt quer zu allen sechs Modellen: Die Anlagen GW3
(Flurstücke und Nutzungen) und GW3A (Flächen, Tierbestand) sind in **jedem** der sechs
Fachschemata enthalten und werden im Schema des jeweils gewählten Bundeslandes erzeugt.

Eigener Zweig, sobald GW1 = „Land- und Forstwirtschaft" ist:

- **Schritt 2** heißt „Betrieb (GW3/GW3A)" und zeigt **keine** Grundvermögens-Felder
  (keine Wohn-/Nutzfläche, keinen Bodenrichtwert, kein Baujahr).
- Erfasst werden Flurstücke mit **Nutzungen** (34 ELSTER-Nutzungsarten, E7402121) und die
  **Flächenausstattung** (Eigentumsfläche, verpachtet, zugepachtet) sowie der Tierbestand.
- Der Messbetrag wird nicht im Portal gerechnet; das Finanzamt bewertet nach dem
  Ertragswertverfahren.

---

## Prüfmatrix (für die Abnahme)

Für jedes Modell muss ein Durchlauf im Dialog möglich sein, der in Schritt 4 **null Fehler**
zeigt und dessen XML die zugehörige XSD erfüllt:

| Modell | Pflicht in Schritt 2 | Pflicht in Schritt 3 |
|---|---|---|
| Bundesmodell | Fläche, BRW, Wohn-/Nutzfläche, Adresse, Flurstück | Eigentümer, IdNr, Anteil 100 % |
| BW | Fläche, BRW, Adresse, Flurstück | Eigentümer, IdNr, Anteil |
| BY | Fläche, Wohn-/Nutzfläche, Adresse, Flurstück | Eigentümer, IdNr, Anteil |
| HE | Fläche, Wohn-/Nutzfläche, Adresse, Flurstück, Grundbuchblatt | Eigentümer, IdNr, Anteil |
| HH | Fläche, Wohn-/Nutzfläche, Adresse, Flurstück, Wohnlage | Eigentümer, IdNr, Anteil |
| NI | Fläche, Wohn-/Nutzfläche, Adresse, Flurstück | Eigentümer, IdNr, Anteil |
| Grundsteuer A | Flurstück mit Nutzung, Flächenausstattung | Eigentümer, Anteil |

## Abnahmeprotokoll (30.11.2026)

Jedes Modell wurde im laufenden Portal (`/grundsteuer/neu`) vollständig durchgespielt –
Schritt 1 bis 4 mit echten Werten aus `docs/testdaten-bundeslaender.md`:

| Modell | Land | Ergebnis Schritt 4 |
|---|---|---|
| Bundesmodell | NRW | 0 Fehler, 0 Hinweise |
| BW | Baden-Württemberg | 0 Fehler, 0 Hinweise |
| BY | Bayern | 0 Fehler, 0 Hinweise |
| HE | Hessen | 0 Fehler, 2 Hinweise (Bodenrichtwert nur Vorschau) |
| HH | Hamburg | 0 Fehler, 0 Hinweise |
| NI | Niedersachsen | 0 Fehler, 2 Hinweise (Bodenrichtwert nur Vorschau) |
| Grundsteuer A (Steuerart, kein eigenes Modell) | Niedersachsen (nur Testland) | 0 Fehler, 0 Hinweise |

Damit sind alle Pflichtangaben über die Masken eingebbar; die Hinweise in Hessen und
Niedersachsen betreffen ausschließlich die Messbetragsvorschau, nicht die Erklärung.

### Grundsteuer A in allen 16 Ländern

Die Steuerart A wurde zusätzlich in jedem Bundesland vollständig durchgespielt (gleiches
Flurstück, eine Nutzung Ackerland, Flächenausstattung). Ergebnis überall **0 Fehler**:

| Bundesland | Ordnungskriterium | Finanzamt | Ergebnis |
|---|---|---|---|
| Baden-Württemberg | Aktenzeichen | 2801 | 0 Fehler |
| Bayern | Aktenzeichen | 9102 | 0 Fehler |
| Berlin | Steuernummer | 1100 | 0 Fehler |
| Brandenburg | Aktenzeichen | 3046 | 0 Fehler |
| Bremen | Steuernummer | 2457 | 0 Fehler |
| Hamburg | Steuernummer | 2216 | 0 Fehler |
| Hessen | Aktenzeichen | 2601 | 0 Fehler |
| Mecklenburg-Vorpommern | Aktenzeichen | 4072 | 0 Fehler |
| Niedersachsen | Aktenzeichen | 2313 | 0 Fehler |
| Nordrhein-Westfalen | Aktenzeichen | 5101 | 0 Fehler |
| Rheinland-Pfalz | Aktenzeichen | 2701 | 0 Fehler |
| Saarland | Aktenzeichen | 1010 | 0 Fehler |
| Sachsen | Aktenzeichen | 3202 | 0 Fehler |
| Sachsen-Anhalt | Aktenzeichen | 3102 | 0 Fehler |
| Schleswig-Holstein | Steuernummer | 2171 | 0 Fehler |
| Thüringen | Aktenzeichen | 4151 | 0 Fehler |

Der Durchlauf deckte einen Fehler auf: In Hamburg verlangte der Validator die Wohnlage
auch bei Grundsteuer A. Die Wohnlage ist eine Angabe des Wohngrundvermögens; die Prüfung
und das Feld gelten jetzt nur noch für Grundsteuer B (`SteuerartTests.GrundsteuerA_VerlangtInHamburgKeineWohnlage`).

Die XSD-Konformität der erzeugten XML wird zusätzlich durch
`ElsterXmlBuilderTests` für alle sechs Datenarten geprüft (`Validiere(...)` gegen die
Fachschemata).
