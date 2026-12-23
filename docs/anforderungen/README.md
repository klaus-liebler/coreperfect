# Anforderungen an jede Anwendung

Was für alle Anwendungen auf Basis von coreperfect gilt, steht hier und nur hier. Eine neue Anwendung beginnt mit diesen Regeln, statt sie
später nachzurüsten; die Spezifikation der Anwendung enthält nur ihr Fachliches und verweist auf die WK-Nummern.

| Dokument | Inhalt |
|---|---|
| [Kurzfassung](kurzfassung.md) | das Wichtigste auf einer Seite; jede Anwendung bindet sie in ihre `CLAUDE.md` ein |
| [Neue Anwendung](neue-anwendung.md) | Schritte vom leeren Repository bis zur ersten Iteration, Vorlagen für `CLAUDE.md` und Ist-Stand |
| [Anwendungen](anwendungen.md) | WK-801 bis WK-1616: Daten, Bedienung, Suche, Abläufe, Datenschutz, Hilfe, Barrierefreiheit, Anbindungen, Entwicklung |
| [Sicherheit, Datenschutz und Betrieb](../sicherheit-und-betrieb/anforderungen.md) | WK-101 bis WK-608 |
| [Mehrsprachigkeit](../mehrsprachigkeit/konzept.md) | WK-701 bis WK-709 |

## Regeln

- **Nummern** sind `WK-` mit Gruppe und zwei Stellen: 8 = Daten, 10 = Listen und Suche (WK-1003). Sie werden nie neu vergeben; Entfallenes
  bleibt mit dem Vermerk „entfallen“ stehen.
- **Neue Regel für alle:** Gilt eine Vorgabe über eine Anwendung hinaus, kommt sie zuerst hierher, dann in die Anwendung. Ist sie wichtig für
  jede Sitzung, auch in die Kurzfassung.
- **Ist-Stand:** Jede Anwendung führt zu jeder Nummer ihren Stand (✅ ⚠️ ❌ oder „entfällt“ mit Grund). Der Test mit `Anforderungsabdeckung`
  schlägt fehl, sobald coreperfect eine Nummer ergänzt, zu der die Anwendung noch nichts sagt.
- **Passt eine Regel nicht,** muss sie in dieser Anwendung nicht gelten. Das entscheidet aber der Auftraggeber: nachfragen, mit Nummer, Grund und
  Vorschlag, gern mehrere gesammelt. Erst nach der Antwort steht „entfällt“ oder die Abweichung mit Grund im Ist-Stand; bis dahin gilt die Regel.
- **Baustein vor Eigenbau:** Nennt der Katalog einen Baustein, wird er benutzt. Fehlt etwas daran, wird er in coreperfect erweitert.
