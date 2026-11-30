# Abdeckung der ELSTER-Grundsteuermodelle

Stand: 30.11.2026 · Grundlage: die sechs Fachschemata in `src/GrundsteuerPortal.Elster.Api/Schemas/`
(ElsterRules 55.0.0) und die zugehörigen Applikationsbedingungen von ERiC · geprüft gegen
`GrundsteuerXmlBuilder`, `ElsterAuftragBildner` und den Prüfungen der API.

## 1. Ergebnis in drei Sätzen

**Alle Modelle und die beiden großen Vermögensarten sind vorhanden – Sonderfälle nicht.**
Die sechs Datenarten sind vollständig umgesetzt, den 16 Ländern korrekt zugeordnet und jede erzeugte
Erklärung ist gegen das amtliche Schema validiert. **Grundsteuer A (Land- und Forstwirtschaft) ist
seit dem 30.11.2026 enthalten**: Anlage GW3 (Flurstücke und Nutzungen) und GW3A (Flächenausstattung,
Tierbestand) werden erzeugt, die API prüft sie fachlich. In der fachlichen Tiefe deckt die Anwendung
56 % der Schemafelder ab; nicht abgedeckt sind weiterhin Erbbaurecht, Befreiungen/Ermäßigungen,
Nichtwohngebäude, Gemeinschaften, Auslandsanschriften und die Änderungsanzeige.

## 2. Modelle und Länder

| Datenart | Modell | Länder |
|---|---|---|
| `Grundsteuerwert` | Bundesmodell | BE, BB, HB, MV, NW, RP, SL, SN, ST, SH, TH (11) |
| `GrundsteuerBW` | Modifiziertes Bodenwertmodell | BW (1) |
| `GrundsteuerBY` | Wertunabhängiges Flächenmodell | BY (1) |
| `GrundsteuerHE` | Flächen-Faktor-Verfahren | HE (1) |
| `GrundsteuerHH` | Flächen-/Wohnlagenmodell | HH (1) |
| `GrundsteuerNI` | Flächen-Lage-Modell | NI (1) |

16 von 16 Ländern zugeordnet, 6 von 6 Datenarten implementiert (Nachweis: `GET /api/elster/v1/laenderkatalog`
und `GET /healthz` der API listen genau diese sechs Schemata).

## 3. Feldabdeckung je Datenart

Gezählt sind die Feldkennungen im Schema gegen die Feldkennungen, die der Builder tatsächlich
erzeugen kann - einschließlich GW3/GW3A (Land- und Forstwirtschaft) seit der Erweiterung.

| Datenart | Felder im Schema | erzeugt | Abdeckung |
|---|---:|---:|---:|
| Grundsteuerwert | 245 | 127 | 52 % |
| GrundsteuerBW | 182 | 110 | 60 % |
| GrundsteuerBY | 206 | 113 | 55 % |
| GrundsteuerHE | 179 | 111 | 62 % |
| GrundsteuerHH | 202 | 111 | 55 % |
| GrundsteuerNI | 209 | 116 | 56 % |
| **gesamt** | **1223** | **688** | **56 %** |

**Diese Zahl ist kein Qualitätsmaß.** Ein großer Teil der nicht erzeugten Felder sind Varianten
desselben Sachverhalts (Postfach, Auslandsanschrift, Titel, Telefon, Steuerberater-Mitwirkung) oder
Befreiungs-Flächen, die nur im jeweiligen Sonderfall überhaupt befüllt werden dürfen. Entscheidend
ist die Einordnung in 4.

## 4. Die Lücken, nach Wirkung sortiert

### 4.1 Außerhalb des Umfangs (bewusst)

| Lücke | Umfang | Verhalten |
|---|---|---|
| **Änderungsanzeige** (`GrundsteuerAendAZ`, `…AendAZBW/BY/HE/HH/NI`) | eigene Datenarten | nicht implementiert; „Erklärung zur Änderung" läuft derzeit über die Feststellungserklärung mit `Grund der Feststellung` |
| **Messbescheid-Daten der Gemeinden** (GMBX) | eigener Datenverbund | nicht Teil der Abgabe |

### 4.2 Blockierend für bestimmte Objektarten (echte Lücken)

| Thema | Feldkennungen | Wirkung |
|---|---|---|
| **Wohnflächen-Größenklassen** (Bundesmodell) | `E7403131/32`, `E7403141/42`, `E7403151/52`, `E7403121` | Die Wohnfläche wird als Gesamtfläche in `E7403122` erklärt. Das Formular erwartet sie nach Klassen **und** die Anzahl der Wohnungen/Räume – bei Mietwohngrundstücken ist die Erklärung damit unvollständig |
| **Nichtwohngebäude** (Bundesmodell) | `E7403210`, `E7403212`, `E7403220/21/22`, `E7403230`, `E7403241` | Geschäfts-/Mischgrundstücke: Bruttogrundfläche und Gebäudeart fehlen vollständig |
| **Steuerbefreiungen und Ermäßigungen** | `E7401362`, `E7441101`, `E7441201`, `E7403012–3014`, `E74210xx–E74214xx`, `E74222xx` (Bund); `E7403163–66`, `E7440202/0301/0401/0502`, `E7411801` (BW, GW4); `E7440401`, `E7440801–03` (HH/NI/BY); `E7422331–33`, `E7423622–24`, `E7423692–94` (HE) | Wer befreite Flächen (öffentlich, gemeinnützig, Denkmal, Wohnraumförderung) hat, kann sie nicht erklären – die Erklärung wird dann zu hoch bewertet |
| **Baudenkmal in BW/HH** | `E7421365` in GW4 bzw. Ermäßigung `E7440401` Code 01 | nur im Bundesmodell abgebildet |

### 4.3 Sonderfälle (selten, aber vorhanden)

| Thema | Feldkennungen | Anmerkung |
|---|---|---|
| Erbbaurecht | `E7401323/24/25`, `E742xx01–xx03`, `E7434401/02` | kommt bei Erbpachtgrundstücken regelmäßig vor; komplett nicht abgebildet |
| Grundstücksgemeinschaften (WEG, Bruchteil) | `E7403301`, `E7404591/92`, `E7413501–E7413801`, `E7404850–61` | die Gemeinschaft als solche wird nicht erklärt, nur ihre Mitglieder |
| Gesetzlicher Vertreter je Eigentümer | `E7415101–E7415702`, `E7404810–4830` | fehlt |
| Empfangsbevollmächtigter | `Empfangsv` komplett (`E7404611–E7412901`) | fehlt; bei Bruchteilsgemeinschaften faktisch erforderlich. Die Meldung führt nur Name und IdNr, keine Anschrift |
| Mitwirkung Steuerberater / Unterschrift | `E7415801–E7416701` | fehlt |
| Postfach und Auslandsanschrift | `E7404520/27/30/41`, `E7404620/27/30`, `E7412802` | DTO kennt nur Straße/PLZ/Ort |
| Zivilschutz | `E7422371`, `E7403241` | fehlt |
| Wohnraumförderungs-Fristen, Wohnbaugesellschaft | `E7443501/3601/3701` | fehlt |
| Garagen-/Tiefgaragenstellplätze | `E7403171` (+Befreiungen `E7421001–06`) | fehlt |
| Mehrere hebeberechtigte Gemeinden | `E7401190` | nur LuF-relevant |
| Ergänzende Angaben, EOP | `E7411702/1707`, `E7413001`, `E7486500`, `E7410001` | fehlt (Freitextfelder) |
| Miteigentumsanteil laut Grundbuch (HE) | `E7423517/18` | fehlt; bei Wohnungseigentum relevant |

## 5. Was das XSD nicht zeigt: Applikationsbedingungen von ERiC

Im Schema sind **fast alle** Felder optional (`minOccurs="0"`). Ob eine Erklärung vollständig ist,
entscheidet ERiC über Applikationsbedingungen – geprüft wurden die mitgelieferten Dokumente:

| Regel | Inhalt | Stand in der Anwendung |
|---|---|---|
| `Summe_AnteiligeFlaechenGrundvermoegen_Unstimmig_BUND` / `…_BW` | Summe(GW1-Fläche × Anteil) muss die Fläche in GW2 treffen, Toleranz 1 m², kaufmännisch abgerundet | **umgesetzt**: `ElsterAuftragPruefer.VergleicheBodenflaechen`, von der API als `BODENFLAECHEN_UNSTIMMIG` abgelehnt |
| `Summe_Flurstuecksflaechen_wE_kleiner_gleich_10000` / `…_groesser_10000` (HH, NI) | Fallunterscheidung, welche Felder Pflicht sind | nicht ausgewertet; wirkt sich derzeit nicht aus, weil die betroffenen Felder (bebaut/befestigt) nicht erklärt werden |
| `Bebaut_Befestigt_groesser_Summe_Flurstuecksflaechen_wE` (HH, NI) | bebaute Fläche (`E7422350`) darf die Flurstückssumme nicht übersteigen | nicht auswertbar, weil `E7422350` nicht erzeugt wird |

**Wichtig für die Einordnung:** Bestanden die XSD-Validierung ist ein notwendiges, aber kein
hinreichendes Kriterium. ERiC prüft zusätzlich Tabellen (Gemarkungen, Gemeinden: „Der Gemeindename
ist nicht bekannt"), Plausibilitäten und die Applikationsbedingungen oben.

## 6. In diesem Durchgang behoben

Beim Abgleich aufgefallen und korrigiert:

1. **Flurstücksanteil fehlte im Vertrag.** `FlurstueckAuftrag` hatte kein `anteil`; über die API
   ging jedes Flurstück als „ganz" raus, obwohl das Portal Teilanteile kennt (`FlurstueckDto.Anteil`).
   Jetzt als Bruch im Vertrag, im Mapper und im Builder (`E7410702/03`), inklusive Test.
2. **Rückfallfläche ohne Gewichtung.** Fehlte die Grundstücksfläche, summierte der Builder die
   Flurstücksflächen **ohne** Anteil – genau die Abweichung, die die Applikationsbedingung bestraft.
   Jetzt gewichtet.
3. **Flächenregel wird geprüft.** `ElsterAuftragPruefer` + Prüfung in der API: Abweichung über 1 m²
   wird mit den konkreten Zahlen abgelehnt, statt erst bei der Finanzverwaltung aufzufallen.
4. **Grundsteuer A ist umgesetzt.** Anlage GW3 (Flurstücke mit Nutzungsarten 1–34, Flächen in
   ha/a/m², Ertragsmesszahl, Bruttogrundfläche, Durchflussmenge) und GW3A (Eigentums-/Pachtflächen,
   selbstbewirtschaftete Fläche, Tierbestand über alle drei Blöcke mit 46 Tierarten in
   Schemafolge). Im Hauptvordruck entfallen dafür die Flurstücke und das GW2; `E7401310` steht auf 3.
   Die API lehnt unvollständige Betriebe ab (`NUTZUNG_FEHLT`, `LANDWIRTSCHAFT_FEHLT`,
   `BETRIEB_OHNE_ANGABEN`).

## 7. Empfohlene Reihenfolge für die restlichen Lücken

1. **Bundesmodell: Wohnflächen-Größenklassen + Garagenstellplätze.** Betrifft 11 Länder und den
   häufigsten Objekttyp (Mietwohngrundstück). Ohne die Klassen ist jede Mietwohnung im
   Bundesmodell unvollständig erklärt.
2. **Befreiungen/Ermäßigungen je Datenart** – zuerst die Sammelfelder (`E7401362`, `E7441101`,
   `E7441201`), dann die Flächenanteile.
3. **Nichtwohngebäude im Bundesmodell** (Bruttogrundfläche, Gebäudeart).
4. **Erbbaurecht** in allen sechs Datenarten.
5. **Empfangsbevollmächtigter und Gemeinschaften** – verlangt ein Feld in der Meldung
   (`BevollmaechtigterAnschrift`), das es heute nicht gibt.
6. **Änderungsanzeigen** als eigene Datenarten (`GrundsteuerAendAZ*`).

## 8. Grenzen dieser Prüfung

* Es wurde **nicht** gegen ein laufendes ERiC geprüft – die ERiC-Bibliothek ist nicht eingebunden
  (`Elster:EricAktiv=false`). Alle Aussagen beruhen auf Schemata, Jahresdokumentation und
  Applikationsbedingungen.
* Tabellenwerte (Gemarkungen, Gemeinden, Finanzämter) werden nicht gegen die ELSTER-Tabellen
  validiert; das kann nur ERiC.
* Die Prozentzahlen in 3. sind Feldzählungen, keine fachliche Vollständigkeitsaussage. Maßgeblich
  ist Abschnitt 4: für einen Einfamilienhaus-Fall ohne Befreiungen, ohne Erbbaurecht, ohne
  Nichtwohnanteil ist die Erklärung vollständig; für alles andere nicht.
