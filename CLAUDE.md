# coreperfect – Hinweise für Claude Code

Gemeinsame Bausteine und Anforderungen für alle Blazor-Anwendungen von Klaus. Aufbau und Verwendung: `README.md`.

- **Hier stehen die übergeordneten Anforderungen** (`docs/anforderungen/`, `docs/sicherheit-und-betrieb/`, `docs/mehrsprachigkeit/`). Neue Anwendungen
  beginnen mit `docs/anforderungen/neue-anwendung.md`. Nennt Klaus in irgendeinem Projekt eine Regel, die für alle gilt, kommt sie hierher.
- WK-Nummern nie neu vergeben oder umnummerieren. Neue Anforderung = Zeile im Katalog; wichtig für jede Sitzung = auch in `kurzfassung.md`
  (kurz halten, sie wird in jede Sitzung jeder Anwendung geladen).
- Neuer Baustein: im selben Commit Abschnitt im README und Spalte „Baustein“ im Katalog nachziehen.
- Bausteine ohne Tabellen und ohne Fachbegriffe einer Anwendung; Rechte, Daten und Benachrichtigungen bleiben in der Anwendung.
- **Öffentliches Repository:** keine echten Einrichtungen, Personen, Servernamen oder Zugangsdaten. Anforderungen nennen keine einzelnen Anwendungen.
- Oberfläche, Code und Dokumentation deutsch. Warnungen sind Fehler. Neue Pakete nur nach Rückfrage.
- Direkt auf `main`, nur lokal committen; Klaus pusht selbst, coreperfect vor den Anwendungen.
- Oft arbeitet gleichzeitig eine andere Sitzung hier oder in einem Submodul: nur eigene Pfade stagen, nie `git add -A`.

Befehle: `dotnet build`, `dotnet test` im Wurzelordner.
