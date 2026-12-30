# coreperfect: Regeln für jede Anwendung (Kurzfassung)

Verbindlich für jede Anwendung auf Basis von coreperfect, von der ersten Tabelle und Seite an. Einzelheiten und Nummern: `anwendungen.md` im selben
Ordner (WK-8nn bis WK-16nn), dazu `../sicherheit-und-betrieb/anforderungen.md` (WK-1nn bis WK-6nn) und `../mehrsprachigkeit/konzept.md` (WK-7nn).
**Vor einer neuen Tabelle, Seite, Automatik oder Schnittstelle den passenden Abschnitt lesen;** danach den Ist-Stand der Anwendung nachziehen.
**Passt eine Regel hier nicht: nachfragen,** nicht selbst weglassen und nicht erzwingen.

**Daten**
- Bitemporal ist, wessen früherer Stand später zählt (Stammdaten, Rollen, Regeln), nicht jede Tabelle: nie überschreiben, „Änderung ab Datum“ und „Korrektur“ trennen, Stichtag überall (WK-801 bis WK-804).
- Jede Tabelle hat genau eine Zeitlichkeit; Zeitpunkt, handelnde Person und Grund stehen nur im Vorgang (WK-805, WK-806).
- Dritte Normalform, keine Kopien, keine JSON-Spalten für Listen, Abgeleitetes zur Laufzeit; Modell nach jedem Schritt prüfen (WK-807, WK-808).
- Eine Person gibt es einmal, Rollen und Beziehungen hängen daran; Dubletten nur von Hand zusammenführen, zurücknehmbar (WK-817).
- „Löschen“ heißt beenden; endgültig nur über Löschfristen (WK-810). Ids UUIDv7, Tage `date`, Zeitpunkte UTC (WK-809).
- Mandanten: eine Software, je Mandant eigene Datenbank, Konfiguration und Schlüssel; kein veränderlicher `static`-Zustand (WK-816, WK-818).

**Oberfläche**
- Verwaltungsseiten sind Tabelle, Baumtabelle, Panels, Kalender oder Formular; andere Formen erst nach Rückfrage (WK-901).
- Verwaltung sieht in allen Anwendungen gleich aus; bewährte Bedienmuster der anderen übernehmen statt neu erfinden (WK-918, WK-919).
- Anlegen und Ändern im selben Dialog, nie in ausklappbaren Formularen; Ansehen auf eigener Seite (WK-902, WK-903).
- Gesperrtes nennt den Grund, nach jeder Aktion kommen Folgeschritte, Folgenreiches fragt vorher nach (WK-904 bis WK-906).
- Listen immer als `Datentabelle`: Mehrfachfilter mit Badges, Sortieren, Nachladen, alle Treffer anhaken, Sammelaktionen, Export (WK-1001 bis WK-1005).
- Eine Zeile der Baumtabelle hat höchstens zwei Textzeilen; mehrere Angaben je Zelle als `Kurzliste` (WK-1012).
- Alles-Suche im Kopf jeder Seite, fehlertolerant, streng nach Leserecht; jede Suche mit `CorePerfect.Suche` (WK-1006 bis WK-1008).
- Zurück zur Liste an dieselbe Stelle; Namen und Suchtexte nie in der Adresse (WK-908, WK-909).
- WCAG 2.2 AA, 360 px, Tastatur, `<kbd>`; Texte über `Texte` übersetzbar (WK-1401 bis WK-1405, WK-701).

**Abläufe**
- Jede Automatik schreibt ein Protokoll, Kritisches ist erst ein Vorschlag; Massenvorgänge und Importe mit Vorschau (WK-1101 bis WK-1103).
- Alles, was das System verlässt, geht über den Postausgang; Demo und Test senden nichts an Dritte (WK-1104, WK-1105).
- Beobachtung vor Ort geht vor Datenstand; Widersprüche zeigen, nie still auflösen (WK-1109).
- Geheim heißt technisch getrennt: verdeckte Unterschrift, Stimme ohne Anmeldung, keine verräterischen Spuren in Datenbank und Log (WK-1121).
- Einladungen beantwortet ein Klick ohne Anmeldung; der Abruf eines Links ändert nie etwas, und aus der Mail zählt nur die erste Antwort (WK-1122). Den Weg (Mitteilung, Mail, beides) wählt jede Person (WK-1123).

**Datenschutz, Recht, KI**
- Jede Spalte mit Personenbezug ist mit Schutzstufe, Auskunft und Löschregel verzeichnet, sonst schlägt ein Test fehl (WK-1201).
- Rechte im Dienst prüfen (WK-313). Jede Ausgabe von Personendaten steht im Protokoll (WK-1204). Logs nur mit Pseudonymen (WK-1205).
- Rechtliches ist einstellbare Regel mit Gültigkeit; Ungeprüftes trägt „⚑ prüfen“ (WK-1501). KI schlägt nur vor (WK-1504).

**Arbeitsweise**
- Fachcode, Oberfläche und Dokumentation deutsch; Spezifikation im selben Commit nachziehen (WK-1601, WK-1602).
- Öffentliche Repositories: keine echten Personen, Einrichtungen, Server oder Geheimnisse; Demodaten erfunden (WK-1603).
- Neues entsteht zuerst in coreperfect, auch für nur eine Anwendung; in der Anwendung bleibt nur das fachlich Eigene. Vorher nach Vorhandenem suchen (WK-1604).
