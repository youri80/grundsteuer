# ELSTER-Fachschemata (Testmittel)

Diese XSD-Dateien sind unveränderte Kopien des ELSTER-Schemadokumentationspakets für die
Erklärung zur Feststellung des Grundsteuerwerts. Sie dienen ausschließlich dazu, das vom
`GrundsteuerXmlBuilder` erzeugte XML im Test gegen das amtliche Schema zu prüfen.

| Datei | Datenart | Schema-Kopf |
|---|---|---|
| `Grundsteuerwert-2.xsd` | Bundesmodell | `Grundsteuerwert - 2 - 56.0`, ElsterRules 55.0.0 |
| `GrundsteuerBW-2.xsd` | Baden-Württemberg | `GrundsteuerBW - 2` |
| `GrundsteuerBY-2.xsd` | Bayern | `GrundsteuerBY - 2` |
| `GrundsteuerHE-2.xsd` | Hessen | `GrundsteuerHE - 2` |
| `GrundsteuerHH-2.xsd` | Hamburg | `GrundsteuerHH - 2` |
| `GrundsteuerNI-2.xsd` | Niedersachsen | `GrundsteuerNI - 2` |

Bezugsquelle: ELSTER-Entwicklerbereich (`www.elster.de`, Download „Schemadokumentationspaket"),
hier entnommen aus dem öffentlichen Spiegel der ELSTER-Entwicklerdokumentation im Repository
`digitalservicebund/d-box-morphological-box-public` unter
`sources/ELSTER/Dev Dokumentation/Datenarten/ElsterErklaerung/Grundsteuer*/Schema/2/`.

**Beim Aktualisieren:** XSD ersetzen, Tests laufen lassen, Golden Files neu erzeugen und den
Unterschied im Commit prüfen – ein Schema-Update ist eine fachliche Änderung, kein Formfehler.
Die Schemata sind nicht Teil des Produktivpfads; das Portal erzeugt XML ohne sie zu laden.
