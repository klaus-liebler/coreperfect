# Anforderungen an Fachanwendungen

Prüfbare Regeln für jede Anwendung auf Basis von coreperfect. Überblick und Umgang mit den Nummern: [README](README.md).

**Ab** sagt, wann die Anforderung erfüllt sein muss:

- **A**: von Anfang an, vor der ersten Tabelle bzw. Seite. Nachrüsten hieße umbauen.
- **F**: sobald es die Funktion gibt, um die es geht.
- **E**: vor dem ersten echten Einsatz.

*(abgeleitet)* heißt: für eine einzelne Anwendung entschieden, die Übertragung auf alle ist ein Vorschlag und noch nicht bestätigt. Ohne Vermerk gilt
die Regel für alle. Passt sie in einer Anwendung nicht, wird nachgefragt ([Regeln](README.md#regeln)).

**Baustein** nennt, was coreperfect dafür liefert. „–“ heißt: noch kein Baustein, er entsteht in coreperfect, sobald die erste
Anwendung ihn braucht (WK-1604).

## 8. Daten und Zeitlichkeit

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-801 | A | **Bitemporal** ist, wessen früherer Stand später zählt: Personendaten und andere Stammdaten, Rollen, Mitgliedschaften, Sätze, einstellbare Regeln. Sie tragen Gültigkeit (von/bis, halboffen) und Wissenszeit (erfasst/ersetzt durch). Versionen werden nie geändert oder überschrieben. Für reine Arbeitsdaten genügt der Vorgang (WK-805); die Anwendung legt das je Tabelle fest. | – |
| WK-802 | A | „Änderung ab Datum“ (Umzug) und „Korrektur“ (Tippfehler, galt schon immer so) sind in der Oberfläche getrennt wählbar. Korrektur und Rückdatierung verlangen einen Grund. | – |
| WK-803 | A | Abfragen und Dokumente kennen einen Stichtag; alte Vorgänge zeigen Namen und Angaben zum damaligen Stand. | – |
| WK-804 | F | Eine Datenhistorie auf eigener Unterseite, nicht im Vordergrund, zeigt je Datensatz alle Fassungen mit Stichtag und Wissensstand („Was war am … bekannt?“). | – |
| WK-805 | A | Jede Tabelle hat genau eine Zeitlichkeit: bitemporal, Stammsatz (nur Identität), Ereignis (unveränderlich) oder Arbeitsdaten (änderbar, nur mit Vorgang). Speichern gegen die Zeitlichkeit scheitert, ein Architekturtest prüft die Zuordnung. | – |
| WK-806 | A | Jede schreibende Aktion erzeugt genau einen **Vorgang** mit Art, Zeitpunkt, handelnder Person oder Automatik, Kanal und Grund. Diese Angaben stehen nur dort, andere Tabellen verweisen darauf. | – |
| WK-807 | A | Dritte Normalform: keine kopierten Werte, keine JSON-Spalten für Listen, keine kommagetrennten Texte. Abgeleitetes (Alter, Stand, Summe) wird zur Laufzeit berechnet. Ausnahmen (Belege, Anonymisierungsreste) sind dokumentiert, ein Architekturtest verhindert neue. | – |
| WK-808 | A | Nach jedem Schritt des Fahrplans wird das Modell auf Normalformen, Redundanz, doppelte Konzepte und sinnvolle Zusammenfassung geprüft; Befunde werden vorgelegt. Altlasten (alte Spalten, Doppelstrukturen) werden entfernt, nicht mitgeschleppt. | – |
| WK-809 | A | Speicherformate: Ids `uuid` als UUIDv7, Kalendertage `date`, Zeitpunkte `timestamptz` in UTC mit Anzeige in der Zeitzone der Instanz; wiederkehrende Termine behalten über die Zeitumstellung ihre Ortszeit. Namen sortieren nach DIN 5007-2 über eine Sortierregel der Datenbank, nach dem eigentlichen Nachnamen; Titel und Namensvorsatz sind eigene Felder. | `Ortszeit` |
| WK-810 | A | „Löschen“ in der Oberfläche heißt beenden, austreten oder zurücknehmen; Verweise bleiben gültig. Endgültig entfernt wird nur nach Löschregel (WK-409, WK-1203). | – |
| WK-811 | F | Ausgestellte Dokumente (Bescheid, Rechnung, Bescheinigung) werden als PDF mit Prüfsumme eingefroren. Ein Nachdruck nutzt das Archiv, eine Neuausstellung braucht eine Begründung. | – |
| WK-812 | F | Finanzdaten nach GoBD: festgeschriebene Belege ändern nur Storno und Neubeleg, Belegnummern sind lückenlos, Protokolle verkettet. Eine nur lesende Prüferrolle kann Belege und Buchungen eines Zeitraums ausgeben. | – |
| WK-813 | A | Alles, was endet (Link, Gerät, Angebot, Einwilligung), folgt einem gemeinsamen Muster: beendet durch einen Vorgang, nie ein eigenes Statusfeld je Tabelle. Festgehalten ist damit, wer es wann und warum beendet hat. | – |
| WK-814 | F | Personen haben beliebig viele Anschriften, Rufnummern und Mailadressen mit Kennzeichen für die übliche Korrespondenz. Eigene Merkmale haben einen festen Typ, Qualifikationen Nachweis und Gültigkeit. | – |
| WK-815 | A | Statt vorsorglich zwischenzuspeichern, werden Laufzeiten gemessen. Tabellen und Spalten sind dokumentiert. | – |
| WK-816 | F | Wird Mandantenfähigkeit nötig, bekommt jeder Mandant eine eigene Datenbank (engt WK-402 ein), eine eigene Konfiguration, eigene Schlüssel, eigene Datenordner und eine eigene Zeitzone. Die Software ist für alle dieselbe. Der Mandant wird nicht je Anfrage aufgelöst, sondern hat einen eigenen Dienstcontainer; so gilt die Trennung auch für Hintergrunddienste, Blazor-Verbindungen und Singletons. | `CorePerfect.Mandanten` |
| WK-817 | F | Eine Person gibt es genau einmal; beliebig viele Rollen und Beziehungen zu anderen hängen parallel an ihr, jede mit eigenem Zeitraum. Mögliche Dubletten werden gefunden und mit Grund gezeigt, zusammengeführt wird nur von Hand: mit Vergleich, Vorschau und Rücknahme. „Verschiedene Personen“ wird festgehalten. | `CorePerfect.Personen`, `Personenpaar`, `Rollentabelle`, `Beziehungstabelle` |
| WK-818 | F | Mit mehreren Mandanten in einem Prozess gibt es keinen veränderlichen `static`-Zustand, ein Architekturtest prüft das; Ausnahme ist nur, was für alle gleich ist (Übersetzungen: `Texte.Aktuell`). Gemeinsame Einstellungen gelten nur, wenn sie auf einer Positivliste stehen; Geheimnisse eines Mandanten werden nie vererbt. Teilen sich zwei Mandanten Datenbank, Datenordner oder Adresse, startet keiner von beiden. Der Ausfall eines Mandanten berührt die anderen nicht. | `CorePerfect.Mandanten`, `Mandantenvorgaben` |

## 9. Bedienung

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-901 | A | Verwaltungsseiten haben eine von fünf Formen: **Tabelle**, **Baumtabelle** (Über- und Unterordnung), **Panels** (wenige Einträge mit viel Inhalt zum Entscheiden), **Kalender** (Beginn und Ende) oder **Formular** (Einstellungen, Abläufe in Schritten). Die Anwendung führt die Zuordnung aller Seiten; andere Formen (Leitstand, Kasse, Monitor) sind begründete, vorab bestätigte Ausnahmen. | `Datentabelle`, `Kalender`, `Seitenkopf`, `Abschnitt` |
| WK-902 | A | Hinzufügen („+ …“ oben rechts), Ändern (Zeilenmenü oder Detailseite) und Ansehen (Klick auf den Namen) sehen überall gleich aus. Ändern öffnet denselben Dialog wie Hinzufügen, ausgefüllt. | `Dialogfenster`, `Aktionsmenue` |
| WK-903 | A | Eingaben stehen im Dialog oder auf einer Formularseite, nie in ausklappbaren Bereichen; aufklappen darf nur Lesbares. Bei Fehlern bleibt der Dialog mit allen Eingaben offen und nennt, was fehlt. <kbd>Esc</kbd> bricht ab. | `Dialogfenster` |
| WK-904 | A | Gesperrte Aktionen erklären sich: Grund, was zuerst zu tun ist und wer es darf. Der Grund kommt aus der Prüfung im Dienst. | `Freigabe`, `BegruendeterButton`, `GesperrteZiele` |
| WK-905 | A | Nach jeder abgeschlossenen Aktion bietet das System passende Folgeschritte an, einer davon hervorgehoben. Es sind feste Regeln, keine KI. | `NaechsteSchritte` |
| WK-906 | A | Was sich nicht mit einem Klick zurücknehmen lässt oder viele benachrichtigt, fragt vorher nach. Der Dialog nennt Gegenstand und Folge, die Schaltfläche heißt wie die Aktion („Absagen“, nicht „OK“). Alltägliches fragt nicht nach. | `data-coreperfect-rueckfrage` |
| WK-907 | F | Eigene Einträge lassen sich kurze Zeit (Vorgabe 30 Minuten) ohne Begründung berichtigen oder zurückziehen, danach und bei fremden Einträgen nur mit Begründung. Der ursprüngliche Eintrag bleibt nachvollziehbar. Gilt nicht für Buchungen (WK-812) und bitemporale Stammdaten (WK-802). | `Korrekturfrist` |
| WK-908 | A | Von der Detailseite zurück steht die Liste wie zuvor: Filter, Suchtext, Bildlauf, zuletzt geöffnete Zeile hervorgehoben. | `Rueckweg` |
| WK-909 | A | Filter stehen in der Adresse, Personennamen und Suchtexte nie; Gemerktes wird bei der Anmeldung gelöscht. | `Listenadresse`, `Listenfilter` |
| WK-910 | A | Personen und andere große Mengen wählt man durch Tippen, tolerant gegenüber Tippfehlern und nur im passenden Kreis. Bei mehreren gleichen Namen wird nie geraten; ein Zusatz wie der Jahrgang unterscheidet sie, in der Liste und nach der Wahl im Feld. | `Auswahlfeld` |
| WK-911 | A | Startseite „Heute“: nur, was jetzt zu tun ist, mit direkter Antwort oder Sprung zur passenden Stelle; dazu „Heute automatisch erledigt“. | `AutomatischErledigt` |
| WK-912 | A | Gruppiertes Seitenmenü mit nur den Punkten der eigenen Rollen, Suche im Kopf, Aktionen neben der Überschrift. Verwaltung ist für große Bildschirme gestaltet, Seiten für Mitglieder, Kundschaft und Gäste zuerst fürs Handy. | `Seitenkopf` |
| WK-913 | A | Jede Ansicht ist ein Befehl mit fester Nummer (<kbd>Alt</kbd>+Nummer) oder ausdrücklich ausgenommen; ein Test prüft das. Nummern ändern sich nie. | Befehlsregister, `Routenabdeckung` |
| WK-914 | F | Was es fachlich nur einmal gibt, steht an einer Stelle: keine zwei Menüpunkte für denselben Gegenstand, kein Menüpunkt ohne eigenen Inhalt. | – |
| WK-915 | F | Häufig Wiederkehrendes entsteht aus Vorlagen, durch Duplizieren (ohne die alten Vorgangsdaten) oder mit einem Assistenten, der aus bekannten Regeln Vorschläge macht. | – |
| WK-916 | F | Leere Listen erklären, wofür sie da sind, und bieten den ersten Schritt an. Erfolgsmeldungen erscheinen dort, wo man gerade arbeitet. | – |
| WK-917 | F | Verschieben mit der Maus zeigt sofort, wohin etwas rutscht, und hat immer einen Weg über Tastatur oder Dialog. | – |
| WK-918 | A | Verwaltungsoberflächen sehen in allen Anwendungen gleich aus: Seitenrahmen, Menü, Tabellen, Dialoge und Kennzahlen, Übersichten in der üblichen Breite; eigen sind nur Farben und Zeichen. Bereiche für Mitglieder, Eltern, Kundschaft und Gäste dürfen davon abweichen (WK-912). | `Seitenkopf`, `Datentabelle`, `Dialogfenster` |
| WK-919 | A | Bewährte Bedienmuster der anderen Anwendungen werden übernommen, statt eigene Varianten zu erfinden. Wer abweichen will, begründet es vorher. | – |
| WK-920 | F | Dringendes ist mit einer Taste und einer nummerierten Schnellauswahl erreichbar. Vor Notfällen mit automatischen Folgen steht eine bildschirmfüllende Sicherheitsfrage mit Ort und Folgen. | – |
| WK-921 | F | Die Ansprache ist je Person wählbar (Du oder Sie, förmlich, freundlich oder neutral) und gilt in Oberfläche und Nachrichten (WK-706). | `Texte.Ansprache` |
| WK-922 | F | Für alle längeren Texte gibt es einen einzigen Editor: gestaltet wird sichtbar, Markdown nur über einen Knopf, Bilder kommen aus der Zwischenablage. | `Texteditor`, `Gestaltungstext` |

## 10. Listen, Suche, Filter, Export und Import

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-1001 | A | Jede Verwaltungsliste ist eine Datentabelle, auch mit Ebenen (Baumtabelle). Die Trefferzahl steht immer dabei. | `Datentabelle` |
| WK-1002 | A | Filtern mit Mehrfachauswahl und einzeln entfernbaren Badges, möglichst mit Trefferzahl je Wert; Sortieren nach jeder Spalte, weitere Stufen mit <kbd>Umschalt</kbd>. | `Datentabelle` |
| WK-1003 | A | Lange Listen laden beim Scrollen nach, ohne harte Obergrenze; bei großen Mengen filtert, sortiert und schneidet die Datenbank. | `Datentabelle` (`Laden`) |
| WK-1004 | A | Alle gefilterten Treffer lassen sich anhaken, einzelne dazunehmen oder weglassen; Häkchen überdauern einen Filterwechsel. Sammelaktionen gelten für alle Angehakten, nicht nur für die sichtbaren. | `Datentabelle` (`Aktionen`) |
| WK-1005 | A | Sammelaktionen prüfen Rechte und Regeln je Zeile im Dienst, nennen vorher Anzahl und Folgen und danach je Ausnahme den Grund. Was nicht ging, bleibt angehakt. | `Datentabelle` (`Behalten`) |
| WK-1006 | A | **Alles-Suche** im Kopf jeder Seite (<kbd>Strg</kbd>+<kbd>K</kbd>, <kbd>/</kbd>): Befehle und Daten in einem Feld, nach Art gruppiert, mit „alle Treffer anzeigen“. Neue Datenarten kommen mit ihrer Funktion dazu. | Befehlssuche |
| WK-1007 | A | Die Suche zeigt nur, was die Person auch öffnen darf; sonst gibt es weder Treffer noch Anzahl. Besonders geschützte Angaben werden gar nicht durchsucht. | – |
| WK-1008 | A | Jede Suche und jeder Listenfilter ist fehlertolerant: Tippfehler (einer, ab acht Buchstaben zwei), Umlaute, ß/ss, Akzente, Wortanfänge, gleich klingende und frühere Namen; beste Treffer zuerst. | `CorePerfect.Suche`, `Listenfilter` |
| WK-1009 | A | Export als CSV und Excel über genau die gefilterten oder angehakten Zeilen; jede Ausgabe mit Personendaten steht im Protokoll (WK-1204). | `Datentabelle`, `IAusgabeprotokoll`, `CorePerfect.Tabellen` |
| WK-1010 | F | Import aus CSV und Excel mit Vorschau: Spaltenzuordnung mit Vorschlag, Fehler und Warnungen je Zeile, Dublettenprüfung. Er wirkt als ein Vorgang und lässt sich zurücknehmen, solange nichts daran hängt. | `CorePerfect.Tabellen` |
| WK-1011 | F | Einträge mit Beginn und Ende bieten Kalender und Tabelle mit denselben Filtern; Kalender lassen sich abonnieren, der Link ist widerrufbar. | `Kalenderansicht` |
| WK-1012 | A | Eine Zeile der Baumtabelle hat höchstens zwei Textzeilen (Klaus, 23.12.2026). Mehrere Angaben in einer Zelle zeigen die erste, die übrigen stehen hinter „+3“. Senkrechte und waagerechte Linien verbinden jede Zeile mit ihrer Oberebene. | `Datentabelle`, `Kurzliste` |

## 11. Abläufe, Automatik und Nachrichten

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-1101 | F | Routinen laufen automatisch und immer mit Protokoll: was, wann, für wen, mit welchem Ergebnis; sichtbar auch am betroffenen Gegenstand. | `Automatikuebersicht`, `AutomatischErledigt` |
| WK-1102 | F | Folgenreiche Automatik (Absage, Mahnung, Einzug) erscheint zuerst als Vorschlag, den ein Mensch freigibt; je Automatik einstellbar. | – |
| WK-1103 | F | Jeder Massenvorgang zeigt vorher, was sich ändern und was versendet würde. Riskante lassen sich als Trockenlauf ohne Wirkung nach außen ausführen. | – |
| WK-1104 | A | Alles, was das System verlässt (Mail, Push, Brief, Schnittstelle), geht über den **Postausgang**: gespeichert mit der fachlichen Änderung, im Hintergrund zugestellt, protokolliert. Ein Architekturtest verhindert Umwege. | `CorePerfect.Post`, `Postausgangstabelle` |
| WK-1105 | A | Mit Demodaten verlässt nichts das System. Im Testmodus gehen alle Mails an eine eingestellte Adresse. | `ScheinbareZustellung`, `MailZustellung` |
| WK-1106 | F | Aufgaben entstehen aus Regeln, landen im Korb der zuständigen Rolle, haben eine Frist, lassen sich übernehmen und zuweisen, führen mit einem Klick zur passenden Maske, eskalieren bei Verzug und gehen an die Vertretung. Entfällt der Anlass, schließt das System sie. Es gibt nur einen Aufgabenbegriff. | `Verzugsregel`, `Abwesenheitsregeln` |
| WK-1107 | F | Vorlagen für Mails und Briefe sind zentral pflegbar, mit Platzhaltern und Vorschau. Mitteilungen auf dem Sperrbildschirm enthalten nichts Vertrauliches. | – |
| WK-1108 | F | Obergrenzen beim Versand sagen, was nicht hinausging, und holen es nach oder melden es. Nichts fällt still weg. | – |
| WK-1109 | A | Daten sind nie ganz aktuell: Was vor Ort beobachtet wird, geht vor dem Datenstand. Widersprüche werden gezeigt und gemeldet, nie still aufgelöst. Automatik aus Plänen schlägt vor, Zuständige dürfen abweichen. Ein Plan ist ein Plan; tatsächliche Zeiten werden eigens erfasst. | – |
| WK-1110 | F | Zuständigkeiten haben einen Rückfall, sodass keine Meldung liegen bleibt. | `Zustaendigkeit` |
| WK-1111 | F | Räume und Gegenstände: Belegungsplan, Reservierung, Prüffristen und QR-Etikett; Mängel lassen sich ohne Anmeldung mit Foto melden. | `CorePerfect.Ressourcen`, `Wochenplan`, `Mangelmeldung` |
| WK-1112 | F | Ämter und Rollen sind direkt zuweisbar. Eine Wahl im System ist nie Voraussetzung; ihr Ergebnis lässt sich mit einem Klick übernehmen. | – |
| WK-1113 | F | Wo abgestimmt wird, gibt es auch die geheime Abstimmung aller Stimmberechtigten: Gespeichert wird, wer abgestimmt hat, und davon getrennt die Stimme, ohne Verbindung zwischen beidem. | `CorePerfect.Abstimmungen` (Auszählen) |
| WK-1114 | F | Mails an Außenstehende enthalten einen Link zur Übersetzung, Briefe einen QR-Code dafür; die Seite dahinter ist nicht erratbar und läuft ab. | – |
| WK-1115 | F | Rundschreiben: frei zusammenstellbare Empfängergruppen, Editor, Platzhalter und Anrede (WK-921), Archiv, aus dem sich Gesendetes als Vorlage nehmen lässt. | `Rundschreibenformular`, `Rundschreibentext`, `Anreden` |
| WK-1116 | F | Auslagen erstatten: jede berechtigte Person reicht am Handy mit Belegfoto ein, eine zweite gibt frei oder mit Grund zurück, der Stand bleibt bis zur Erstattung sichtbar, der Beleg hängt danach an der Buchung. Wer darf, kann stattdessen auf die Erstattung verzichten und den Betrag spenden, wenn die Anwendung die rechtlichen Voraussetzungen prüft (⚑ prüfen). | `CorePerfect.Auslagen`, `EigeneAuslagen`, `Auslagenpruefung`, `Belegwahl` |
| WK-1117 | F | Wo ein Haushalt geplant wird: Der Jahresplan hat Fassungen, eine beschlossene bleibt unverändert, ein Nachtrag ist eine neue Fassung. Plan, Ist, Vorgemerktes und Rest stehen nebeneinander, filterbar, mit Sprung zu den Beträgen dahinter. Das Überschreiten warnt und sperrt nicht; wer nur einen Teil verantwortet, sieht nur diesen. Andere Teile der Anwendung melden zugesagtes Geld als Vormerkung. | `CorePerfect.Planung`, `Plantafel` |
| WK-1118 | F | Abwesenheit wird einmal gemeldet, ohne Grund: Das System zeigt vorher alle betroffenen Termine, sagt sie ab, fragt Vertretungen nacheinander und zeigt offene Aufgaben so lange auch der Vertretung. Findet sich niemand, erfährt es rechtzeitig ein Mensch. „Doch da“ nimmt alles zurück. | `EigeneAbwesenheiten`, `Abwesenheitsregeln`, `Anfragekette` |
| WK-1119 | F | Gemeinsame Dateien liegen in Ordnern je Gruppe oder Gremium; Rechte folgen aus Zugehörigkeit und Amt, nicht aus einzelnen Freigaben. Neue Fassungen ersetzen nichts, Gelöschtes lässt sich eine Zeit lang zurückholen, nur geprüfte Dateiarten werden angenommen. Die Suche findet auch Inhalte, aber nur in Lesbarem. Nach außen geht eine Datei nur über einen befristeten, widerrufbaren Link, nie aus vertraulichen Ordnern. Der belegte Platz ist sichtbar und begrenzt. | `CorePerfect.Ablage`, `Dateiablage` |
| WK-1120 | F | Meinungsbild und Terminfindung gehen ohne fremde Dienste: Gruppe fragen, am Handy antworten, auch für ein Kind, Stand sehen, Termin festlegen, alle erfahren ihn. Anonyme Umfragen zeigen erst nach dem Ende und erst ab fünf Antworten ein Ergebnis. Verbindliche Abstimmungen bleiben davon getrennt. Für Gefragte ohne Zugang trägt die Leitung die Antwort ein, bei anonymen Umfragen nicht. | `Umfrageliste`, `Umfrageblatt`, `Umfrageregeln` |
| WK-1121 | A | Geheime Abstimmungen und anonyme Umfragen trennen Person und Stimme technisch, nicht nur durch getrennte Tabellen: Der Server unterschreibt eine verdeckte Nummer (RFC 9474), die Stimme kommt ohne Anmeldung zurück. Auch Transaktionsnummern, Zeitpunkte, Reihenfolge und Protokolle dürfen nichts verbinden. Kein Ergebnis unter 5 Stimmen. Der geheime Schlüssel ist verschlüsselt und wird mit dem Ende gelöscht. Verbindliche Abstimmungen haben Prüfcodes ohne die Stimme und lassen sich eine einstellbare Zeit nachzählen. Die Oberfläche nennt, was sich nicht ausschließen lässt. Wo das Gesetz Papier verlangt, geht nur Papier. | `CorePerfect.Stimmgeheimnis`, `Geheimzettel`, `Pruefcodeliste` |
| WK-1122 | F | Einladungen zu Terminen beantwortet ein einziger Klick aus der Mail oder ein Tipp in der Mitteilung, ohne Anmeldung, auch mit Kalenderdatei; derselbe Link ändert die Antwort später. Er gilt nur für eine Person und die Termine dieser Einladung (WK-1507) und zeigt keine anderen Menschen. Der Abruf allein ändert nie etwas. Gegen Prüfprogramme der Mailanbieter gilt: Aus der Mail zählt nur die erste Antwort, zwei gegensätzliche kurz nacheinander heben sich auf, alles Weitere geht über die Seite. | `Sofortantwort`, `sofortantwort.js`, `Pushaktion`, `Kalenderausgabe` |
| WK-1123 | F | Wo es Mitteilungen aufs Handy gibt, wählt jede Person selbst: Mitteilung, Mail oder beides. Erreicht eine Mitteilung kein Gerät oder bleibt die Antwort aus, folgt eine Mail. Ausfall und Verlegung gehen immer auf beiden Wegen hinaus. | `Zustellwahl`, `Zustellwahlregel` |
| WK-1124 | F | Wo Rollen, Stimmen oder Aufgaben besetzt sein müssen, zeigt das System je Posten „gut besetzt“, „knapp“ oder „fehlt“ und schlägt vor, wer einspringen kann. Es bewertet Posten, nie Menschen, und entscheidet nichts selbst. | `Bedarfsregeln` |
| WK-1125 | F | Steht ein Termin noch nicht fest, weil jemand anderes darüber entscheidet, sagt das System es überall in Worten: in der Nachricht, in der Terminliste, beim Antworten und im Kalender. Es fragt dann nur, wer könnte, und liefert keine Kalenderdatei. Wird der Termin fest, gelten die Antworten weiter und alle Betroffenen erfahren es; ändern sich dabei Tag oder Uhrzeit, wird neu gefragt. | `Kalendertermin.Fest` |
| WK-1126 | F | Was unterschrieben werden muss, lässt sich auf dem Bildschirm unterschreiben, mit Finger, Stift oder Maus, und ohne Zeichnen mit dem eingesetzten Namen. Die Unterschrift gehört zu genau einer Fassung und steht mit Name und Zeit in der Datei; eine Änderung braucht neue. Wo Papier nötig ist, bleibt der Ausdruck (⚑ prüfen). | `Unterschriftfeld` |

## 12. Datenschutz in der Fachanwendung

Ergänzt Abschnitt 4 von [Sicherheit, Datenschutz und Betrieb](../sicherheit-und-betrieb/anforderungen.md).

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-1201 | A | Ein Verzeichnis im Code nennt jede Spalte mit Personenbezug mit Schutzstufe, Auskunft und Löschregel. Ein Architekturtest meldet neue Spalten ohne Eintrag. | – |
| WK-1202 | E | Datenauskunft nach Art. 15 DSGVO wird aus diesem Verzeichnis erzeugt, mit Historie, Empfängern und Fristen; Schlüssel und Prüfwerte stehen nie darin. | – |
| WK-1203 | E | Nach Fristende wird automatisch anonymisiert, mit Ankündigung 30 Tage vorher und Zurückstellen mit Grund. Eine zweite Freigabe braucht dieser Lauf nicht (WK-409). Solange eine Aufbewahrungspflicht läuft, wird eingeschränkt (Art. 18 DSGVO) statt gelöscht. Statistik bleibt danach richtig. | – |
| WK-1204 | A | Jede Ausgabe von Personendaten (Export, Datei, Liste, Kopieren) wird festgehalten: wer, wann, was, Zeilen, Spalten, Filter; nicht der Inhalt. Ein Test meldet neue Ausgaben ohne Entscheidung. | `IAusgabeprotokoll` |
| WK-1205 | A | Pseudonyme in Protokoll und Log entstehen aus einem Hash der ganzen Id (SHA-256, 10 Hex-Zeichen), nie aus dem Anfang einer UUIDv7. | `Pseudonym` |
| WK-1206 | A | Zugriff nur, soweit die Aufgabe es verlangt; wer vorübergehend zuständig ist, sieht besonders Geschütztes nur mit Freigabe und nur für diese Zeit. Lesezugriffe darauf werden protokolliert. | – |
| WK-1207 | F | Aufbewahrungsfristen je Datenart sind mit begründeter Vorgabe einstellbar (WK-409). | – |
| WK-1208 | F | Einwilligungen werden je Zweck mit Nachweis gespeichert und sind widerrufbar. Bei Minderjährigen handeln Sorgeberechtigte nach ihren Befugnissen; Auskunfts- und Kontaktsperren wirken überall. | – |
| WK-1209 | F | Öffentliche Formulare schützen sich ohne Drittanbieter (Rechenaufgabe, Honigtopf, Ratenbegrenzung). Öffentliche Seiten zeigen Ranglisten und Leistungsdaten nur mit Einwilligung. | `AddBotschutz`, `Rechenaufgaben` |
| WK-1210 | F | Aus hochgeladenen Fotos werden Aufnahmeort, Gerät und übrige Metadaten vor dem Speichern entfernt. | `Fotos` |
| WK-1211 | A | Keine biometrischen Daten und keine Ausweiskopien; festgehalten wird höchstens, dass ein Ausweis geprüft wurde. | – |
| WK-1212 | F | Auswertungen über Personen zeigen Gruppen erst ab 5 Personen, bei Gesundheits- und Förderdaten ab 10; anonyme Umfragen erst ab 5 Antworten. Ausnahme: Bestandsmeldungen an den Verband enthalten genaue Zahlen; die Anzeige von Auswertungen verdeckt weiterhin. | `CorePerfect.Auswertung` |

## 13. Hilfe, Touren und Schulung

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-1301 | E | Geführte **Touren** zeigen an der echten Oberfläche, was zu tun ist, und gehen weiter, sobald es getan ist; für die wichtigsten Abläufe jeder Rolle, mit Zurück, Überspringen und Beenden, auch per Tastatur und auf dem Handy. | – |
| WK-1302 | A | Damit Touren später ohne Umbau möglich sind, haben Schaltflächen und Felder eindeutige sichtbare Beschriftungen; Touren finden ihr Ziel darüber und nicht über technische Selektoren. | – |
| WK-1303 | E | Touren sind Daten, keine Programme, und werden in den Tests automatisch durchgespielt, damit keine veraltet. | – |
| WK-1304 | E | Hilfe in der Anwendung je Rolle mit den häufigsten Abläufen und allen Tastenkürzeln. | `KuerzelUebersicht` |
| WK-1305 | E | „Ich komme nicht weiter“ auf jeder Seite meldet die Stelle ohne Personendaten. | – |
| WK-1306 | F | Eine Lerninstanz mit eigener Datenbank, erfundenen Daten und sichtbarem Band erlaubt gefahrloses Üben: Anmeldung per Klick je Rolle (nur, wenn ausdrücklich als Lerninstanz eingestellt), keine Wirkung nach außen, zurücksetzbar. Aus dem Internet ist sie nur mit zusätzlichem Passwort am Webserver erreichbar. | – |
| WK-1307 | F | Für Vorführungen ist die Uhr stellbar. Ein Drehbuch erzeugt die Ereignisse von außen über dieselben Eingänge wie im Betrieb. | – |
| WK-1308 | F | „Was als Nächstes?“ zeigt jeder Person jederzeit ihre anstehenden Schritte in sinnvoller Reihenfolge, mit Grund und direktem Sprung. | – |

## 14. Barrierefreiheit, Handy und Gestaltung

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-1401 | A | WCAG 2.2 AA bzw. BITV 2.0 auf allen Seiten, auch Monitoren und öffentlichen Seiten; Prüfung mit Tastatur und Vorleseprogramm gehört zur Browserprüfung. | alle Bausteine |
| WK-1402 | A | Nutzbar ab 360 px Breite, Ziele mindestens 44 px auf dem Handy, Symbole immer mit Text, keine Dialoge unter Zeitdruck. | alle Bausteine |
| WK-1403 | F | Installierbar als App (PWA) mit Mitteilungen aufs Handy. Was vor Ort gebraucht wird, funktioniert bei schlechtem Netz und sendet nach. | – |
| WK-1404 | A | Tastenkürzel stehen überall als `<kbd>`; Dialoge und Vorschlagslisten nennen ihre Tasten. | `KuerzelUebersicht` |
| WK-1405 | A | Oberflächentexte laufen von der ersten Seite an über `Texte` (WK-701 ff.). | `CorePerfect.Sprache` |
| WK-1406 | A | Farben nur über Variablen, keine Inline-Stile und kein Inline-Skript (WK-202). | `coreperfect.css` |
| WK-1407 | F | Unterstützungsbedarf und Ermäßigungen werden diskret behandelt: Nur Zuständige sehen Angabe und Grund. | – |
| WK-1408 | F | Live-Seiten für viele Zuschauende sind schlank, aktualisieren sich selbst und laden nur, was angezeigt wird. | – |
| WK-1409 | F | Farben und Gestaltung sind in Anwendung und Dokumentation dieselben; jedes Modul hat einen festen Namen und ein Symbol. | – |

## 15. Recht, Anbindungen und KI

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-1501 | A | Rechtliches, Landesrecht und Satzungen sind einstellbare Regeln mit Gültigkeit, nicht fest im Code. Ungeprüftes trägt „⚑ prüfen“; eine Entscheidung nennt die Regel, auf der sie beruht. | – |
| WK-1502 | F | Fremdsysteme stehen hinter einer eigenen schmalen Schnittstelle mit austauschbaren Adaptern. Alle nötigen Schnittstellen sind von Anfang an benannt und zuerst als Mock da. Der Name eines Anbieters kommt im Fachcode nicht vor. | – |
| WK-1503 | F | Offene Standards und amtliche Dateien (iCalendar, SEPA, camt) gehen vor fremden Diensten zur Laufzeit; Schulferien, Feiertage und Fristen in Arbeitstagen kommen überall aus demselben Baustein, Titeldaten von Noten und Büchern aus dem offenen Bibliothekskatalog. | `CorePerfect.Kalender`, `CorePerfect.Kataloge`, `CorePerfect.Zahlungen` |
| WK-1504 | A | KI schlägt nur vor. Zulässigkeit, Beträge, Ranglisten, Losentscheide und Prüfregeln rechnet nachvollziehbarer Code. Cloud-KI erhält nur pseudonymisierte Daten ohne sensible Angaben. | – |
| WK-1505 | F | Öffentliche Teile (Antrag, Anmeldung, Shop) lassen sich in fremde Websites einbetten. | – |
| WK-1506 | E | Impressum und Datenschutzhinweis sind ohne Anmeldung auf jeder Seite erreichbar und in der Anwendung pflegbar. | – |
| WK-1507 | F | Links und QR-Codes ohne Konto sind zufällig, befristet, widerrufbar und nur als Hash gespeichert (WK-317). Adressen, die nur öffentlich Lesbares zeigen, dürfen kurz und merkbar sein. | – |
| WK-1508 | F | KI darf Abfragen und Auswertungen entwerfen, die eigentlichen Daten gehen dabei nie durch ein Modell: Gerechnet wird im System. Zugriff durch KI-Agenten, falls er kommt, reicht nie weiter als die Rechte der Person, für die sie handeln. | `KiEntwurf` in `CorePerfect.Auswertung` |
| WK-1509 | F | Dokumente, die das System verlassen, sind kryptografisch signiert; private Schlüssel von Personen bleiben auf deren Gerät. Innerhalb des Systems wird nicht signiert. | – |
| WK-1510 | F | Austauschdateien werden in den Tests gegen die offiziellen Schemata geprüft. | – |
| WK-1511 | F | Berechnungsmodelle, die je Einrichtung verschieden sind, sind einstellbare Erweiterungen und erhalten nur anonyme Daten. | – |

## 16. Entwicklung

| Nr. | Ab | Anforderung | Baustein |
|---|---|---|---|
| WK-1601 | A | Oberfläche, Fachcode und Dokumentation sind deutsch. | – |
| WK-1602 | A | Die Spezifikation im Repository führt: Anwendungsfälle, Anforderungen mit festen Nummern, Entscheidungen mit Datum, Fahrplan. Fachliche Änderungen stehen im selben Commit darin. Große Anforderungsdateien werden je Modul aufgeteilt. | – |
| WK-1603 | A | In öffentlichen Repositories stehen keine echten Personen, Einrichtungen, Kunden, Servernamen, Adressen oder Geheimnisse. Demodaten und Bilder zeigen Erfundenes. | – |
| WK-1604 | A | **Neues entsteht zuerst in coreperfect**, auch wenn es vorerst nur eine Anwendung braucht; in der Anwendung bleibt nur, was wirklich fachlich eigen ist. Vor dem Bauen wird in coreperfect und den anderen Anwendungen nach Vorhandenem gesucht. Bausteine haben keine Tabellen; die Tabellen bleiben in der Anwendung. Bestehende Seiten werden nur vereinheitlicht, wenn der Nutzen die Arbeit übersteigt. | – |
| WK-1605 | A | Grundaufbau: aktuelles .NET, Blazor, EF Core, PostgreSQL (dessen Möglichkeiten werden genutzt, nicht umgangen); Schichten Domain, Application, Infrastructure, Web; coreperfect als Submodul unter `extern/coreperfect`. Neue Pakete nur nach Rückfrage. | `CorePerfect.Basis.props` |
| WK-1606 | A | Warnungen sind Fehler. Dienste, Datenmodell, Rechte, Postausgang und Prüfregeln haben Tests gegen PostgreSQL; Datenregeln sichern Architekturtests. Sind Docker oder Datenbank nicht erreichbar, sagt das eine klare Meldung vor den Tests. | – |
| WK-1607 | A | Der Prüfaufwand richtet sich nach der Verflechtung: In der heißen Entwicklungsphase genügt für einfache Oberfläche ein kurzer Blick. Ausgelassenes steht in einer Liste und wird vor dem ersten Release nachgeholt. | – |
| WK-1608 | E | Vor dem ersten echten Einsatz: Datenbankmigrationen (WK-502), nachgeholte Tests, geprüfte „⚑“-Stellen. | – |
| WK-1609 | A | Zu jedem Gegenstand gibt es Anlegen, Ändern, Ansehen und Beenden in der Oberfläche; fehlt etwas davon, steht es im Fahrplan. | – |
| WK-1610 | F | Verweise und Umleitungen funktionieren unter einem Pfad (Path-Base): nie mit `/` beginnen, Umleitungen mit `~/`. | – |
| WK-1611 | F | Fremde Medien (Musik, Bilder) liegen nicht im Repository, sondern in einer Liste mit Adresse, Lizenz und Prüfsumme; das Ausrollen lädt sie nach. | – |
| WK-1612 | A | Vor dem ersten Ausrollen genügt das Neuanlegen der Datenbank ohne Migrationen. Danach gibt es nur zusätzliche Migrationen; eine Datenbank auf dem Server wird nur auf ausdrücklichen Wunsch neu angelegt. Bei jeder Schemaänderung wird gefragt, ob Migrationscode gewünscht ist. | – |
| WK-1613 | A | Demo- und Testdaten hängen am aktuellen Datum, nicht an festen Tagen. | – |
| WK-1614 | F | Das README richtet sich an Interessierte: Bildschirmfotos, Funktionen, Links, Präsentationen weit oben; keine Serverbezüge, keine Aufgabenlisten. | – |
| WK-1615 | F | Präsentationen zeigen den Endausbau mit echten Bildschirmfotos als zusammenhängende Geschichte und werden bei neuer Oberfläche nachgezogen. Mitbewerber werden nicht als Ideengeber genannt. | – |
| WK-1616 | A | Keine Bibliotheken, deren Lizenz öffentliche Stellen ausschließt oder einen Schlüssel verlangt. | – |
