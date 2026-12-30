# coreperfect

Gemeinsame Bausteine für die Blazor-Systeme von Klaus Liebler (ProfOMat, FraktionPerfekt, SchulPerfekt). .NET 11, Blazor Server,
ohne eigene NuGet-Pakete: Jedes System bindet coreperfect als **Git-Submodul unter `extern/coreperfect`** ein und nutzt die Projekte per
`ProjectReference`. Lizenz: MIT (siehe `LICENSE`).

Erster Baustein: **Befehlssuche mit Tastaturbefehlen** (`src/CorePerfect.Oberflaeche`, Razor Class Library).

**[Anforderungen an jede Anwendung](docs/anforderungen/README.md):** Daten (bitemporal), Bedienung, Suche, Export, Datenschutz, Touren, Entwicklung.
Eine neue Anwendung beginnt mit [diesen Schritten](docs/anforderungen/neue-anwendung.md); die [Kurzfassung](docs/anforderungen/kurzfassung.md) bindet jede in ihre
`CLAUDE.md` ein.

**Sicherheit, Datenschutz und Betrieb** sind für alle Systeme hier gebündelt:
[Präsentation (PDF)](docs/praesentation/sicherheit-datenschutz-betrieb/sicherheit-datenschutz-betrieb.pdf) ·
[Zielbild](docs/sicherheit-und-betrieb/zielbild.md) · [Anforderungen](docs/sicherheit-und-betrieb/anforderungen.md) ·
[Vorlage für die Systeme](docs/sicherheit-und-betrieb/systemprofil-vorlage.md). Erscheinungsbild: [docs/design.md](docs/design.md).
Dazu gehören der Code dafür – **Anmeldung und Webschutz** (`src/CorePerfect.Sicherheit`) – und das **Deploy-Kit**
([`deploy/server/README.md`](deploy/server/README.md)), das alle Systeme aus diesem Submodul aufrufen.

**Mehrsprachige Oberfläche** (Deutsch, Englisch, Spanisch, Arabisch, Ukrainisch; Entwurf): [Konzept](docs/mehrsprachigkeit/konzept.md).

## Aufbau

```
build/CorePerfect.Basis.props        gemeinsame MSBuild-Basis (net11.0, Nullable, Warnungen als Fehler …)
Directory.Build.props            bindet build/CorePerfect.Basis.props ein (gilt auch im Submodul, nicht die des Systems)
Directory.Packages.props         Paketversionen (Anmeldung: Identity, Sustainsys.Saml2, OIDC, QRCoder; Tests: xunit.v3, Shouldly)
src/CorePerfect.Oberflaeche          Befehlsregister, Befehlssuche, Sprachwahl, Komponenten, wwwroot/coreperfect.js und coreperfect.css
src/CorePerfect.Sicherheit           Baustein „Anmeldung“ (Identity, SAML, OIDC, TOTP, Passkeys, Seiten) und Webschutz (CSP, Rate-Limits)
src/CorePerfect.Sicherheit.Daten     Anmeldekonto und Tabellen der Anmeldung (für die Datenbankschicht der Systeme)
src/CorePerfect.Sprache              Mehrsprachigkeit ohne ASP.NET: Texte, PO-Dateien, Pluralregeln, Kultur, Prüfwerkzeug
src/CorePerfect.Stimmgeheimnis       Geheime Abstimmung: verdeckte Unterschrift nach RFC 9474, Prüfcode (BouncyCastle.Cryptography)
src/CorePerfect.Suche                fehlertolerante Suche in Listen, Datentreffern und Befehlen (ohne Abhängigkeiten)
src/CorePerfect.Tabellen             CSV und Excel lesen, Spalten zuordnen, für Importe mit Vorschau; fremde Excel-Vorlagen füllen (Paket ClosedXML)
src/CorePerfect.Kalender             Schulferien aus Kalenderdateien, gesetzliche Feiertage je Bundesland, Ortszeit, Kalenderdateien schreiben (ohne Abhängigkeiten)
src/CorePerfect.Kataloge             Titeldaten gedruckter Noten und Texte aus dem Katalog der DNB, MARC 21 über SRU (nur CorePerfect.Suche)
src/CorePerfect.Mandanten            mehrere Mandanten in einem Prozess: je Mandant eigene Datenbank, Konfiguration und Schlüssel (nur ASP.NET Core)
src/CorePerfect.Ressourcen           Regeln für Räume und Gegenstände: Belegung, Prüffristen, Mängelablauf, Merkmale (ohne Abhängigkeiten)
src/CorePerfect.Personen             doppelte Personen finden und zusammenführen, Rollen, Familie und Befugnisse, Pseudonyme (nur CorePerfect.Suche)
src/CorePerfect.Ablauf               Freigabe mit Grund, nächste Schritte, Korrekturfrist (ohne Abhängigkeiten)
src/CorePerfect.Abstimmungen         Mehrheiten und Wahlen auszählen (ohne Abhängigkeiten)
src/CorePerfect.Zahlungen            IBAN, Bankarbeitstage, SEPA-Dateien, Kontoauszüge camt.053 (nur CorePerfect.Kalender)
src/CorePerfect.Ablage               Dateiablage: Ordner, Versionen, Papierkorb, geprüfte Dateiarten
src/CorePerfect.Auslagen             Auslagen erstatten: Prüfregeln, vier Augen, Belegprüfung
src/CorePerfect.Planung              Jahresplan und Budgets: Plan, Ist, Vorgemerktes, Rest, Voraussicht, Vergleich zweier Fassungen (ohne Abhängigkeiten)
src/CorePerfect.Gestaltung           gestaltete Texte: Markdown aus dem Texteditor als sicheres HTML und Klartext (ohne Abhängigkeiten)
src/CorePerfect.Post                 Postausgang: Versand, Wiederholung, Testmodus, Web Push; Rundschreiben mit Anrede (nur CorePerfect.Ablauf, CorePerfect.Gestaltung)
src/CorePerfect.Auswertung           Auswertungen zusammenstellen und rechnen: Katalog, Mindestgruppen, KI-Entwurf (ohne Abhängigkeiten)
tests/CorePerfect.Oberflaeche.Tests  xUnit v3 + Shouldly
tests/CorePerfect.Sicherheit.Tests   Regeln der Anmeldung, CSP
deploy/server, deploy/test       Deploy-Kit (Ausrollen auf Linux mit Prüfung, Sicherung, Rückweg) und seine Simulation
docs/anforderungen               Anforderungen WK-8nn bis WK-16nn, Kurzfassung für CLAUDE.md, neue Anwendung beginnen
docs/sicherheit-und-betrieb      Zielbild, Anforderungen WK-snn, Vorlage für die Systeme
docs/praesentation               Präsentationen (inhalt.json → .pptx/.pdf)
werkzeuge/CorePerfect.Texte          Übersetzungen pflegen: extrahieren, pruefen, stand, offen, einspielen, literale
werkzeuge                        logo.py, praesentation.py, pdf.ps1 (Python: python-pptx, Pillow, lxml, resvg-py)
```

Befehle: `dotnet build` und `dotnet test` im Wurzelordner.

## Befehlssuche

Ein **Befehl** hat Titel, Ziel-URL (Ansicht, Formular) oder Aktion im Browser, Stichwörter/Synonyme, Bereich, benötigtes Recht und
eine feste Nummer für Alt+Nummer (oder ein weiteres Tastenkürzel). Jedes System registriert seine Ansichten beim Start:

```csharp
builder.Services.AddBefehle(b => b
    .Suchfeld("#alles-suche", "Strg+K", "/")                // Alles-Suche des Systems und ihre Kürzel
    .Hinweis("F8", "Schnellauswahl am Tresen")               // weiteres Kürzel, nur für die Übersicht
    .Bereich("Übersicht", g => g
        .Ansicht("Kalender", "kalender", "termine termin", nummer: 2)
        .Formular("Termin anlegen", "kalender?neu=1", "neu eintragen", pruefung: k => DarfTermineAnlegen(k)))
    .Ansicht("Konten", "konten", rolle: "Verwaltung", nummer: 91)
    .Ansicht("Kasse", "finanzen", richtlinie: "Kasse", nummer: 61)
    .Aktion("Tastenkürzel anzeigen", "coreperfect:kuerzel", "hilfe tastatur")
    .Ausnehmen("/anmelden", "Anmeldung ist kein Befehl"));
```

- **Rechte:** Ein Befehl erscheint nur, wenn alle angegebenen Rechte erfüllt sind: `rolle` (`IsInRole`), `richtlinie`
  (`IAuthorizationService`) und `pruefung` (eigene Regel des Systems, z. B. aktive Rolle oder Rechteprüfer). Ohne Angabe genügt die
  Anmeldung; `oeffentlich: true` zeigt einen Befehl auch ohne Anmeldung. Teure Werte holt `BefehlsKontext.EinmalAsync` nur einmal je Filterlauf.
- **Suche** (`BefehlsSuche.SuchenAsync`): unscharf, ohne Rücksicht auf Groß-/Kleinschreibung, Umlaute (ä = ae = a), ß/ss, Akzente,
  mit Präfixen und kleinen Tippfehlern. Jedes getippte Wort muss passen; Treffer im Titel zählen voll, in Stichwörtern 0,7, im Bereich 0,5.
- **Nummern** sind fest im Register vergeben (nicht aus der Menüreihenfolge errechnet), damit sie stabil bleiben, wenn sich das Menü
  ändert. Empfehlung: 1–10 für die häufigsten Ansichten, die übrigen in Blöcken je Menügruppe (z. B. 20er, 30er …).
- **Registerprüfung beim Start:** doppelte Nummern oder Kürzel, Alt+Ziffer als Kürzel (den Nummern vorbehalten), Befehle ohne Ziel
  bzw. Aktion und öffentliche Befehle mit Recht sind ein Fehler.
- **Routentest:** `Routenabdeckung.Fehlende(register, typeof(App).Assembly)` liefert jede `@page`-Route ohne Befehl und ohne
  `Ausnehmen(...)`. Routen mit Pflichtparametern (`personen/{id}`) sind Detailansichten und zählen nicht. `VerwaisteAusnahmen` findet
  Ausnahmen für Routen, die es nicht mehr gibt; `OhneNummer` jede Route ohne Befehl mit Nummer.

### In die Oberfläche einbinden

`App.razor` (kein Inline-Script, die Systeme haben eine strikte CSP):

```razor
<link rel="stylesheet" href="@Assets["_content/CorePerfect.Oberflaeche/coreperfect.css"]" />
...
<script src="@Assets["_content/CorePerfect.Oberflaeche/coreperfect.js"]"></script>
```

Layout: `<CorePerfectKuerzel />` einmal einsetzen (liefert die erlaubten Kürzel als JSON-Attribut an `coreperfect.js`). Im Menü
`title="@Befehle.Tooltip(ziel)"` und `aria-keyshortcuts="@Befehle.Aria(ziel)"` mit dem injizierten `Befehlsregister`.
Hilfe-Seite: `<KuerzelUebersicht />`. Systeme ohne eigene Alles-Suche können `<BefehlsSuchfeld />` nutzen (interaktiv).

Oberflächen ohne Blazor (z. B. eine Single-Page-App mit Hash-Routen wie `#/music`): `app.MapCorePerfectKuerzel("/api/coreperfect")` liefert
dieselben Daten als JSON für den angemeldeten Benutzer; die Oberfläche legt sie in `data-coreperfect` eines Elements mit der Id
`coreperfect-daten` und bindet `coreperfect.js` ein. Ziele dürfen Hash-Adressen sein, dann wechselt nur der Anker.

Die Alles-Suchen der Systeme blenden die Treffer von `BefehlsSuche.SuchenAsync` als eigene Gruppe **„Befehle“** vor den Datentreffern ein.

## Tabellen einlesen

`CorePerfect.Tabellen` liest CSV und Excel (.xlsx) für Importe mit Vorschau. Zeichensatz, Trennzeichen und Kopfzeile werden erkannt, Fehler kommen als
`Tabellenfehler` mit einem Text für die Anwendenden. Was die Spalten bedeuten, entscheidet das System.

```csharp
var tabelle = Tabellenleser.Lesen(datei.Name, bytes);
var felder = Zuordnung.Vorschlagen(tabelle.Spalten, bezeichnungen, Feld.Abteilung);   // letztes Argument: darf mehrfach vorkommen
var geboren = Zuordnung.Datum(tabelle.Zeilen[0].Werte[3], heute);
```

`Excelvorlage` füllt ein Blatt einer fremden Vorlage und ändert sonst nichts daran: Blattschutz, Auswahllisten und Formate bleiben. Makros, überlange Dateien und
unpassende Blätter werden abgelehnt, gesperrte oder verborgene Zellen nicht beschrieben. Amtliche Vorlagen lädt die Einrichtung hoch, sie gehören nicht ins Repository.

```csharp
var vorlage = Excelvorlage.Oeffnen(bytes, "Tabelle1");
if (vorlage.Text("B", 19) == "Titel" && vorlage.Ausfuellbar("B", 21)) { datei = vorlage.Fuellen([new("B", 21, "=immer Text"), new("D", 21, null, 24)]); }
```

## Fehlertolerante Suche und Listenfilter

`CorePerfect.Suche` hat keine Abhängigkeiten und passt in die Dienste. Verziehen werden Umlaute, Akzente, Tippfehler und gleich klingende Namen
(„Muller“, „Hofman“, „Meyer“); im Zusatz gelten strengere Regeln als im Titel.

```csharp
var s = new Suchanfrage(eingabe);
var treffer = zeilen.Select(z => (z, Punkte: s.Bewerten(z.Name, z.Ort))).Where(x => x.Punkte > 0).OrderByDescending(x => x.Punkte);
var liste = zeilen.Where(z => s.Passt(z.Name, z.Ort));   // Listenfilter: leere Eingabe zeigt alles
```

`<Listenfilter>` ist das Suchfeld über einer Liste, darin `<Filtergruppe>` (Knöpfe mit Zahl der Einträge) oder eigene Felder; auf dem Handy
sind die Filter eingeklappt. `Listenadresse.Bilden`/`Setzen` halten den Zustand in der Adresse. Farben: `--coreperfect-gewaehlt`, `--coreperfect-gewaehlt-text`.

## Tabellen und Baumtabellen

`<Datentabelle>` ist die eine Tabelle für alle Verwaltungsseiten: Suche, Filter mit Mehrfachauswahl und entfernbaren Badges, mehrstufige Sortierung (Umschalttaste),
Nachladen beim Scrollen, Häkchen über alle Treffer, die einen Filterwechsel überdauern, Aktionen für Angehakte und Ausgabe als CSV oder Excel.

```razor
<Datentabelle Bezeichnung="Mitglieder" Zeilen="zeilen" Schluessel="z => z.Id" Kennung="t" Ausgabename="Mitglieder">
    <Spalten>
        <Spalte Titel="Name" Wert="z => z.Name" Haupt Vertraulich><a href="personen/@context.Id">@context.Name</a></Spalte>
        <Spalte Titel="Alter" Wert="z => z.Alter" Filterwert="z => Altersgruppe(z)" Zahl />
        <Spalte Titel="Gruppen" Wert="z => z.Gruppen" />
    </Spalten>
    <Aktionen Context="auswahl">
        <Dialogfenster Knopf="Austritt">… Rückfrage mit @auswahl.Anzahl …</Dialogfenster>
    </Aktionen>
</Datentabelle>
```

- **Baumtabelle:** `Ueber="z => z.UebergeordneteId"` genügt. Treffer stehen unter ihren ausgegrauten Vorfahren, sortiert wird je Ebene, Unterebenen lassen sich mit anhaken.
  Große Bäume laden mit `UnterebenenLaden`/`HatUnterebenen` erst beim Aufklappen.
- **Lange Tabellen:** `Laden` statt `Zeilen` bekommt eine `Tabellenabfrage` und beantwortet Filter, Sortierung und Ausschnitt in der Datenbank; `Auffrischung` löst neu aus.
  Spalten, nach denen die Datenbank nicht ordnen kann, bekommen `Sortierbar="false"`.
- Suche und Filter erscheinen ab acht Zeilen (nie mit `Suchbar="false"`, für Auswertungen) oder mit `<Filterzusatz>` (eigene Felder, z. B. ein Stichtag). Filter und Sortierung stehen mit dem Vorsatz `Kennung` in der
  Adresse; Spalten mit `Vertraulich` und der Suchtext nie.
- **Panels:** `Panel="…"` zeigt statt der Zeilen je Eintrag eine Fläche mit freiem Inhalt, für wenige Einträge, über die man einzeln entscheidet; Suche, Filter, Häkchen bleiben.
- **Kalender:** `<Kalenderansicht Context="treffer"><Kalender …/></Kalenderansicht>` ergänzt den Umschalter Kalender/Tabelle; beide zeigen dieselben gefilterten Zeilen.
  `<Kalender>` kennt Tag, Woche, Monat und mit `<Plan>` einen eigenen Plan (z. B. `Wochenplan` mit Räumen als Zeilen). `Gewaehlt` meldet Blättern und Ansicht, die Seite
  lädt dann den Zeitraum aus `Kalendersicht.Zeitraum`. `Hintergrund` färbt Feiertage und Schließtage, `Anlegen` macht freie Zeiten anklickbar.
- **Vorschau mit Häkchen:** `Vorauswahl="z => z.Neu"` hakt passende Zeilen an, sobald neue `Zeilen` kommen, z. B. vor einem Import.
- `auswahl.Schluessel` nennt die Angehakten, `auswahl.Behalten(…)` lässt nach einem Teilerfolg nur die übrigen stehen. **Rechte und Regeln prüft der Dienst je Zeile.**
- Excel braucht `AddSingleton<Excelausgabe>(Tabellenschreiber.Excel)` aus `CorePerfect.Tabellen`, sonst gibt es nur CSV. Jede Ausgabe meldet die Tabelle an einen eingetragenen `IAusgabeprotokoll` (Liste, Zeilen, Spalten, Format, Suche und Filter), damit keine Seite das Protokoll vergisst; `BeimAusgeben` bleibt für seitenbezogene Folgen.

## Aufbau einer Verwaltungsseite

`<Seitenkopf Titel="…" Zurueck="…">` mit den Aktionen als Inhalt, darunter `Datentabelle` oder `<Abschnitt Titel="…">` mit `<Aktionen>` für „+ …“. Hinzufügen und Ändern
öffnen denselben Dialog, der Name in der Tabelle führt auf die Detailseite.

## Bedienung: Dialogfenster, Auswahlfeld, Rückfrage, Rückweg

- `<Dialogfenster Knopf="Schicht hinzufügen" Neu><form …></form></Dialogfenster>`: Anlegen und Bearbeiten im Dialog, nie in ausklappbaren Formularen. Der Inhalt ist ein
  gewöhnliches Formular; die Seite meldet Fehler mit `role="alert"` (erscheint im Dialog, der offen bleibt) und Erfolg mit `data-coreperfect-erfolg="…"` (schließt ihn; der Wert
  muss sich je Erfolg ändern). `Offen` öffnet gleich, `Kennung="neu"` über `#neu`. `Geschlossen` meldet das Schließen; so reicht ein Dialog für alle
  Zeilen einer Tabelle (`@if (dialog is { } d) { <Dialogfenster @key="d" Offen Geschlossen="() => dialog = null">…`). `<Kopf>` macht eine ganze Listenzeile zur Schaltfläche.
- `<Aktionsmenue Beschriftung="Aktionen für Fußball">` mit gewöhnlichen Schaltflächen darin: selten Gebrauchtes je Tabellenzeile; schließt sich nach der Wahl.
- `<Kurzliste Eintraege="z.Leitungen" Beschriftung="Leitungen von Fußball" Context="l">`: mehrere Angaben in einer Tabellenzelle, die erste sichtbar, die übrigen hinter „+3“.
- `<Auswahlfeld Bezeichnung="Mitglied" Eintraege="…" @bind-Wert="person" Pflicht />`: eine Person aus vielen durch Tippen wählen, verzeiht Tippfehler, mit Tastatur und
  Vorleseprogramm bedienbar. Beim Verlassen gilt nur ein eindeutiger Name, geraten wird nicht. Für kurze Listen weiter `<select>`.
- `<button data-coreperfect-rueckfrage="Alle Eingeladenen bekommen eine Mail.">Absagen</button>`: fragt vorher nach, auch in Formularen und auf statischen Seiten. Die
  bestätigende Schaltfläche nennt die Folge (`data-coreperfect-ja`, sonst der Text des Knopfs). Nur für Schritte verwenden, die sich nicht mit einem Klick zurücknehmen lassen.
  Es ist eine Bedienhilfe, kein Schutz: Rechte und Zustände prüft der Dienst.
- `<a href="mitglieder" @attributes="Rueckweg.Attribute">‹ Mitglieder</a>`: führt auf die Liste, wie sie zuletzt aussah, und hebt die geöffnete Zeile hervor. Der Suchtext steht
  nur im Browserfenster, nicht in der Adresse; eigene Suchfelder bekommen `data-coreperfect-merken="bereit"`, sobald die Seite interaktiv ist und ihre Daten
  geladen hat, sonst laufen zwei Abfragen zugleich (`<Listenfilter>` macht das selbst, mit `Bereit`).
  Bei der Anmeldung wird alles Gemerkte gelöscht. Farbe der Rückfrage: `--coreperfect-gefahr`.

## Mehrsprachigkeit

Konzept und Anforderungen WK-701 bis WK-709: [docs/mehrsprachigkeit/konzept.md](docs/mehrsprachigkeit/konzept.md). Der deutsche Text
im Code ist der Schlüssel; Übersetzungen liegen je Projekt in `Sprachen/xx.po` (eingebettet).

```csharp
builder.Services.AddCorePerfectSprachen(builder.Configuration, typeof(App).Assembly);   // Abschnitt "Sprachen" der Konfiguration
builder.Services.AddScoped<ISprachwahl, KontoSprachwahl>();                         // optional: Wahl am Konto speichern
...
app.UseAuthentication();
app.UseCorePerfectSprachen();            // an Stelle von UseRequestLocalization("de-DE") und der festen Kultur beim Start
app.MapCorePerfectSprachen();            // POST /coreperfect/sprache, GET /coreperfect/sprache/texte
```

```xml
<EmbeddedResource Include="Sprachen\*.po" LogicalName="Sprachen.%(Filename).po" />
```

- `App.razor`: `<html lang="@Texte.Sprache.Kuerzel" dir="@Texte.Sprache.Richtung">`; Kopfzeile und Anmeldeseite: `<Sprachwahl />`.
- Razor: `@inject Texte T` in `_Imports.razor`, dann `@T["Kurs anlegen"]`, `@T["{0} Plätze frei", n]`, `@T.Plural(n, "ein Kurs", "{0} Kurse")`,
  `@T.Kontext("Frist", "Termin")`, `@T.Ansprache(du, "Sie-Fassung", "Du-Fassung")`. Werte, die immer von links nach rechts laufen
  (IBAN, Rufnummer, Code), in `<Isoliert>`.
- Befehlsregister: Titel, Bereiche und Stichwörter werden automatisch übersetzt; die Suche findet auch die deutschen Begriffe.
- Pflege: `dotnet run --project extern/coreperfect/werkzeuge/CorePerfect.Texte -- extrahieren src/System.Web` (danach `pruefen`, `stand`,
  `offen`/`einspielen` für Tabellen). Abdeckungstest im System: `Pruefung.Projekt(ordner, ["en", "es", "ar", "uk"])` ohne Fehler.
- Pseudosprachen `qps` und `qps-rtl` in `Sprachen:Angeboten` (nur Entwicklung) zeigen unübersetzte Stellen und die Spiegelung.

## Kataloge: Noten und Texte der Nationalbibliothek

```csharp
var katalog = new DnbKatalog(httpClient);   // Frist, Höchstgröße und einen allgemeinen Programmnamen stellt das System ein
var treffer = await katalog.SuchenAsync(Katalogbestand.Noten, "Böhmischer Traum", urheber: null);
```

- Offene SRU-Schnittstelle der [DNB](https://www.dnb.de/EN/sru), ohne Anmeldung, höchstens 100 Datensätze je Abfrage, Titeldaten unter CC0. Übertragen werden nur die Suchwörter. **Nur mit ausdrücklicher Einstellung des
  Systems** einschalten (WK-107), sonst einen Mock anbieten.
- Drei Versuche, bis etwas passt: Wortanfänge, gekürzte Wörter („Bergsteigermarsch“ findet „Bergsteiger-Marsch“), ein Tippfehler in einem der Wörter. Geordnet wird mit `CorePerfect.Suche`.
- `Marcleser` liest nur Gedrucktes; Tonaufnahmen und Dateien fallen weg. Personen fehlen oft, dann steht die wörtliche Angabe in `Verantwortlich`. Eine ISMN steht fast nie dabei.
- Störungen kommen als `KatalogException`. Der Katalog ist eine Eingabehilfe: Die Eingabe von Hand muss immer gehen.

## Kalender: Schulferien und Feiertage

`CorePerfect.Kalender` ruft nichts aus dem Internet ab und speichert nichts; Vorschau, Abgleich und Tabellen gehören ins System.

```csharp
var inhalt = Ferienkalender.Lesen(dateiBytes);          // Zeiten (Name, Von, Bis einschließlich, Kennung) und Uebersprungen mit Grund
var tag = Feiertage.Am(new(2027, 5, 27), Bundesland.NordrheinWestfalen);   // Fronleichnam; null = kein Feiertag
```

- **Ferien:** iCalendar (RFC 5545), z. B. die Dateien der [KMK je Bundesland](https://www.kmk.org/service/ferienregelung/ferienkalender.html).
  `DTEND` zählt nicht mit, `Bis` ist der letzte Ferientag. `Kennung` (UID) dient dem Wiederholungsimport ohne Dubletten und ist leer, wenn
  die Datei sie mehrfach vergibt; dann nach Name und Zeitraum abgleichen. Wiederholte Termine (RRULE) werden genannt, nicht gelesen. Eine
  unlesbare Datei ergibt eine `KalenderdateiException` mit einer Meldung für Menschen.
- **Bewegliche Ferientage** legt jede Schule selbst fest; die KMK nennt nur ihre Zahl. Systeme bieten dafür eine Eingabe von Hand an.
- **Feiertage** werden ab 2018 für alle 16 Länder berechnet. `NurIn` nennt Feiertage, die nur in einem Teil des Landes gelten.
  ⚑ prüfen, jeweils gegen das Feiertagsgesetz: Frauentag (Berlin ab 2019, Mecklenburg-Vorpommern ab 2023), einmalige Feiertage in Berlin
  (8. Mai 2020 und 2025, 17. Juni 2028), Ostersonntag und Pfingstsonntag (nur Brandenburg), Fronleichnam in Teilen von Sachsen und
  Thüringen, Mariä Himmelfahrt (Saarland, Teile Bayerns), Augsburger Friedensfest, Weltkindertag (Thüringen ab 2019), Reformationstag
  (Norden ab 2018), Buß- und Bettag (Sachsen).
- Geprüft am 20.12.2026 mit der KMK-Datei für Nordrhein-Westfalen 2026/2027 (UTF-8, Zeilenende LF, lange Zeilen ungefaltet, UID eindeutig).
  Sie liegt nicht im Repository, weil die KMK keine Nutzungsbedingungen nennt; die Testdatei ist selbst geschrieben. Die anderen 15 Länder
  sind ungeprüft. Lange KMK-Titel werden gekürzt: „Ferien Herbst (Nordrhein-Westfalen)“.

### Ortszeit und Kalenderdateien schreiben

```csharp
var zone = Ortszeit.Finden("Europe/Berlin");                                  // leer = Zeitzone des Servers, Unbekanntes ist ein Fehler
var beginn = zone.Zeitpunkt(new(2026, 6, 6), new(18, 0));                       // bleibt über die Zeitumstellung 18:00 Ortszeit
var datei = Kalenderausgabe.Erzeugen(new("-//Anwendung//Kalender//DE", "Mein Kalender", "Europe/Berlin", TimeSpan.FromHours(1)),
    [Kalendertermin.Um($"{id:N}@anwendung", "Sitzung", beginn, beginn.AddHours(2)) with { Ort = "Rathaus" }], jetzt);
```

- **`Ortszeit`** (WK-809): Was es bei der Umstellung im März nicht gibt (02:30), rückt eine Stunde vor; was es im Oktober zweimal gibt, meint die Normalzeit.
- **`Arbeitstage`** (WK-1503): Fristen in Arbeitstagen, Montag bis Freitag ohne landesweite Feiertage; der Ausgangstag zählt nicht mit.
- **`Kalenderausgabe`** (WK-1503): Download und Abo nach RFC 5545, maskiert und nach 75 Oktetten gefaltet. Die Kennung eines Termins darf sich nie ändern,
  sonst steht er in abonnierten Kalendern doppelt. Abgesagtes mit `Abgesagt = true` stehen lassen statt weglassen. Formatierte Texte vorher in reinen Text wandeln.

## Räume und Gegenstände (`CorePerfect.Ressourcen`)

Regeln ohne Datenbank; Tabellen, Rechte und Benachrichtigungen gehören ins System. Eine gemeinsame Tabelle „Ressource“ gibt es bewusst nicht.

- **`Raumbaum`, `Belegungsregeln`:** Halle und Hallendrittel belegen sich gegenseitig, zwei Drittel nicht. Zeiträume sind halboffen und dürfen
  über Mitternacht gehen. `Konflikte` findet Doppelbelegungen, `ImWeg` nennt, was einer neuen Belegung entgegensteht; Ausfälle belegen nichts.
- **`Pruefintervall`:** Abstand ab der letzten bestandenen Prüfung oder fester Stichtag („jedes Jahr am 1. März“). Bei festen Stichtagen zählt eine
  Prüfung bis 30 Tage vorher schon für den nächsten. Nach einer nicht bestandenen Prüfung gibt nur eine bestandene Nachprüfung wieder frei.
- **`Mangelablauf`:** gemeldet, in Arbeit, weitergegeben, behoben, abgelehnt; „weitergegeben“ und „abgelehnt“ verlangen eine Bemerkung.
- **`Merkmalsregel`:** Ja/Nein, Auswahl, Zahl mit Einheit, Text. Ein Wert ist typisiert, nie kommagetrennter Text; unbekannt ist keine Absage.

- **`Zustaendigkeit.Erste`:** erste besetzte Stufe vom Genauen zum Allgemeinen (Objekt, das Ganze, Bereich, Rolle); so bleibt keine Meldung liegen.
- **`Bedarfsregeln.Pruefen`:** Sind alle Posten (Rollen, Stimmen, Aufgaben) mit denen besetzt, die zugesagt haben, und wer kann einspringen (WK-1124)? Mindest- und Wunschzahl je Posten,
  Ersatzpersonen, Doppelrollen. Vorschläge verplanen niemanden doppelt und reißen am eigenen Posten keine Lücke.
- **`Objektcode`, `Fotos`:** zufälliger Code fürs Etikett (`/o/{code}`); hochgeladene Fotos prüfen und Standort, Gerät und Anhängsel entfernen.
  `Fotos.Bereinigen` nimmt JPEG und PNG an, `Fotos.BildBereinigen` auch GIF und WebP; `null` heißt ablehnen, nie ungeprüft speichern. `Fotos.Erkennen` nennt
  Format und Maße nach dem Inhalt. Immer im Dienst aufrufen, nicht nur auf der Seite (WK-1210).

**Mangel melden ohne Anmeldung:** `AddBotschutz()`, `<Mangelmeldung Adresse="o/CODE/mangel" />` auf der öffentlichen Seite des Objekts und
`MapMangelmeldung("/o/{code}/mangel", …)` mit einem Rückruf, der speichert und benachrichtigt. Dabei sind: Foto direkt aus der Kamera (bis 3, im Browser
verkleinert), Honigtopf und Rechenaufgabe statt Captcha (kein Drittanbieter, geht auch ohne HTTPS), Obergrenze je Adresse und Stunde, nur vom eigenen
Ursprung. Das System trägt den Pfad zusätzlich ein in `WebschutzOptionen.OeffentlichePfade` (Rate-Limit). `Objektetiketten` druckt die QR-Codes,
24 je A4-Bogen; die Bilder liefert `QrCode.SvgDatenUri` aus `CorePerfect.Sicherheit`. `Rechenaufgaben` schützt auch andere öffentliche Formulare;
im Browser rechnet `window.coreperfect.loesen(aufgabe, nullbits)`. Ein eigenes Formular mit `data-coreperfect-meldung` und den `data-`Angaben aus
`Mangelmeldung.razor` wird genauso abgesendet; Fotos sind freiwillig, die Antwort ist `{ ok, text, aufgabe }`.

Oberfläche dazu in `CorePerfect.Oberflaeche`: `Wochenplan` (Raum × Tag, auch statisch gerendert, auf dem Handy als Liste, druckbar), `Mangelmeldung`,
`Mangelliste` und `Pruefliste`. Sie nehmen fertige Daten und Rückrufe entgegen; Farben über `--coreperfect-termin`, `--coreperfect-reserviert`,
`--coreperfect-gesperrt`, `--coreperfect-warnung`, `--coreperfect-warnung-hell`. Erster Nutzer: VereinPerfekt.

## Auswertungen (`CorePerfect.Auswertung`)

Kennzahl, Zeitraum, Aufteilung, Filter und Darstellung (Tabelle, Balken, Linie) frei kombinieren, speichern, teilen und als Kachel zeigen. Es gibt keine
freien Abfragen: Zulässig ist nur, was im Katalog der Anwendung steht. Der Baustein rechnet und prüft, Daten, Tabellen und Rechte gehören ins System.

- **`IAuswertungsquelle`** (System): `KatalogAsync` nennt `Kennzahl` und `Dimension`, nur soweit die Person sie sehen darf; `FaktenAsync` liefert `Fakt`en
  (Person, Tag, Merkmale, Wert). Jahr, Monat und Wochentag kommen automatisch dazu. `Stichtag` = Bestand an einem Tag statt Summe über einen Zeitraum;
  `Nachkommastellen` = feste Zahl davon, bei Geld 2.
- **`IAuswertungsspeicher`** (System): gespeicherte Auswertungen und Läufe je Person. Festgehalten wird nur die Beschreibung, nie Ergebnis oder Gezählte.
- **`Auswertungsdienst`** prüft bei jedem Lauf neu, auch bei gespeicherten Auswertungen.
- **Mindestgruppen (WK-1212):** unter 5 Personen, bei `Besonders` unter 10, steht „<5“. Dazu verdeckt der Rechner so viel, dass sich über Zeilen-, Spalten-
  und Gesamtsummen nichts zurückrechnen lässt. Die Werte lassen sich verschärfen, nicht lockern. Unterscheidet sich eine Auswertung von einer der letzten
  90 Tage nur um wenige Personen, wird sie abgelehnt; dafür werden die früheren mit den heutigen Daten nachgerechnet. Verglichen wird die gezählte
  Gesamtheit, nicht jede einzelne Zelle. `EinzelnSichtbar` lässt nur diesen Vergleich weg: für Personen, die dieselben Angaben ohnehin einzeln sehen.
- **KI-Entwurf (WK-1508):** `KiEntwurf.Aufgabe` beschreibt den Katalog als Text zum Kopieren, `Lesen` nimmt die Antwort als Beschreibung an, geprüft wird sie wie
  jede andere. Daten gehen nie mit; Werte einer Dimension mit `WerteVertraulich` auch nicht.

Oberfläche in `CorePerfect.Oberflaeche`: `<Auswertungsbaukasten Dienst="…" Geoeffnet="id" Fehlertext="…" />` (interaktive Seite), `<Auswertungsanzeige>` und
`<Auswertungskachel>` für die Startseite. Export läuft über `Datentabelle` und damit ins Ausgabeprotokoll (WK-1204). Die Diagramme sind SVG ohne Skript und
ohne Inline-Styles, höchstens sechs Reihen; Farben `--coreperfect-reihe-1` bis `-6`, die Reihenfolge ist auf Farbfehlsichtigkeit geprüft. Erster Nutzer: VereinPerfekt.

## Personen (`CorePerfect.Personen`)

Eine Person gibt es genau einmal; Rollen und Beziehungen hängen daran, jede mit eigenem Zeitraum (WK-817). Der Baustein bringt Regeln und Oberfläche mit,
Tabellen, Rechte und Speichern gehören ins System. Er setzt weder ein bestimmtes Personenmodell noch bitemporale Tabellen voraus.

- **`Personenvergleich`**: Sind zwei Einträge dieselbe Person? Ergebnis `Sicher`, `Moeglich` oder `Keine` mit `Vergleichsgrund` (vertauschter Name, vertippter
  Geburtstag, Heirat, ähnliche Schreibweise). Er entscheidet nie selbst. Kurze Namen müssen gleich sein, sonst wären Zwillinge wie Tim und Tom ein Treffer.
- **`Personenindex`**: `Bester` für Aufnahme und Import, `Paare` für die Liste möglicher Dubletten, ohne jede Person mit jeder zu vergleichen. Festgehaltene
  Entscheidungen „verschiedene Personen“ gibt das System als Rückfrage mit.
- **`Zusammenfuehrung`**: `Luecken` verteilt Angaben mit Zeitraum. Der bleibende Eintrag hat immer recht, der doppelte füllt nur, was dort fehlt; nie gelten zwei
  Angaben für denselben Tag. `Bleibend` und `Aufgegangen` folgen Ketten (A in B, B in C), z. B. für Namen im Protokoll und für die Löschung.
- **`Sorgeart`, `Befugnis`, `Sperrart`, `Befugnisregel`, `Lebensalter`**: was Eltern, Vormund, Betreuung und Beauftragte am Stichtag dürfen. Eigene Regeln des Systems:
  `auchVolljaehrig` nennt Befugnisse, die über den 18. Geburtstag hinaus bleiben. `Abmeldung` umfasst die Krankmeldung.
- **`Personenrolle`, `Personenbeziehung`, `Personenblatt`**: fertige Zeilen für die Anzeige. Welche Rollen es gibt, bestimmt das System.
- **`Pseudonym`** (WK-1205): `Kurz(id)` für Protokoll und Log, `Kurz(id, zweck)` für fremde Anbieter, damit sich Personen nicht verknüpfen lassen. Schon
  gespeicherte Kennungen anderer Bauart bleiben stehen; umgerechnet werden sie nicht.

Beim Zusammenführen im System: ein Vorgang, zurücknehmbar; vorher eine Vorschau; ablehnen, wenn beide in einer Zeile verbunden sind (Elternteil und Kind);
eine zweite Anmeldung sperren; auch „wer hat gehandelt“ auf den bleibenden Eintrag umstellen, sonst könnte jemand mit zwei Einträgen das Vier-Augen-Prinzip
umgehen, und jede umgestellte Zeile festhalten; beim Löschen die Historie der aufgegangenen Einträge mitnehmen.

Oberfläche in `CorePerfect.Oberflaeche`: `<Rollentabelle>`, `<Beziehungstabelle>`, `<Personenpaar>` (Vergleich nebeneinander mit Wahl, welcher Eintrag bleibt) und
`<Zusammenfuehrungsansicht>` (Vorschau). `Personentexte.Grund` nennt den Vergleichsgrund in der Sprache des Benutzers. Erster Nutzer: VereinPerfekt.

## Abläufe (`CorePerfect.Ablauf`)

- **`Freigabe`** ist das Prüfergebnis eines Dienstes: Grundcode, Text, wer darf, Abhilfe als `Sprungziel`. `Sicherstellen()` macht daraus einen `FachlicherFehler`.
  **`NaechsteSchritte`** ist das Ergebnis einer erfolgreichen Aktion mit Meldung und Folgeschritten.
- **`Korrekturfrist`** (WK-907): Eigene Einträge 30 Minuten lang ohne Begründung berichtigen, danach und bei fremden mit. `Pruefen` liefert eine `Freigabe`,
  `OhneGrund` sagt der Oberfläche, ob sie nach einem Grund fragt.
- Dazu in `CorePerfect.Oberflaeche.Components.Aktionen` (eigener Namensraum, damit gleichnamige Bausteine einer Anwendung nicht stören):
  `<BegruendeterButton Freigabe="…" OnClick="…">`, `<FehlerHinweis Fehler="…">`, `<NaechsteSchritteAnzeige Schritte="…">` und die Basisklasse `Handlungsseite`
  (laden, Aktion ausführen, neu laden).
- **`Verzugsregel`** (WK-1106): Überfälliges erst bei den Zuständigen anmahnen, nach einer Woche an die Leitung geben; ist niemand zuständig, sofort. Gerechnet, nicht gespeichert.
- **`<AutomatischErledigt Laeufe="…" Protokoll="…">`** (WK-911, WK-1101) zeigt auf der Startseite der Verwaltung, was die Automatik heute getan hat. `Automatikuebersicht` fasst
  gleiche Läufe zusammen. Die Anwendung liefert die Läufe aus ihrem Protokoll, ohne Namen.
- **`<Fehlergrenze>@Body</Fehlergrenze>`** ins Layout: verständliche Meldung an Stelle einer leeren oder eingefrorenen Seite. Sie enthält auch `blazor-error-ui`;
  ein eigenes Element mit dieser Id entfällt.
- **`<GesperrteZiele Ziele="…">`** ans Ende des Menüs: Bereiche, die es gibt, die diese Person aber nicht öffnen darf, zusammengeklappt und mit Grund.

## Abstimmungen und Wahlen (`CorePerfect.Abstimmungen`)

Das Auszählen. Welche Regel gilt, wer stimmberechtigt ist und wie geheim abgestimmt wird, legt das System fest.

- **`Mehrheitsregel.Erreicht`**: einfach, zwei Drittel, drei Viertel, einstimmig; Enthaltungen zählen nicht mit (⚑ prüfen: § 32 Abs. 1 BGB, Satzung).
- **`Wahlauswertung.Auswerten`**: ein oder mehrere Sitze, absolut oder relativ. `weitereGueltige` nimmt Nein-Stimmen auf und, wo die Geschäftsordnung es
  verlangt, Enthaltungen. `Strittig` nennt, zwischen wem noch zu entscheiden ist; ob Stichwahl oder Los, entscheidet das System.

- **`Wahlauswertung.NachListen`**: Listenwahl mit Höchstzahlen nach Sainte-Laguë, je Liste in ihrer Reihenfolge; strittig sind die Nächsten der Listen mit gleicher Höchstzahl.

### Umfragen und Terminfindung

Meinungsbild oder „Wann passt es euch?“ (WK-1120), kein verbindlicher Beschluss.

- **`IUmfragequelle`** implementiert der Dienst der Anwendung: Er weiß, wer gefragt werden darf, für wen jemand antwortet und wer Namen sieht.
- **`Umfrageregeln`** prüft Entwurf und Antwort und sagt mit `Vorne`, was am besten passt; festlegen muss ein Mensch. Anonym geht erst ab fünf Gefragten; die Anwendung speichert
  dann getrennt, wer geantwortet hat und was, und gibt vor dem Ende nichts heraus.
- **`<Umfrageliste>`** und **`<Umfrageblatt>`** (`CorePerfect.Oberflaeche.Components.Umfragen`) für zwei interaktive Seiten. Beide laden selbst, deshalb je Seite nur einer davon.

### Geheim abstimmen (`CorePerfect.Stimmgeheimnis`)

Getrennte Tabellen genügen nicht: Wer Vermerk und Stimme in einer Transaktion schreibt, verbindet sie über die Transaktionsnummer der Datenbank (WK-1121). Deshalb:

1. Beim Eröffnen **`VerdeckteUnterschrift.Erzeugen()`**: ein Schlüsselpaar je Abstimmung. Den geheimen Teil nur verschlüsselt speichern und mit dem Ende löschen.
2. **`<Geheimzettel>`** (`CorePerfect.Oberflaeche.Components.Abstimmungen`) würfelt auf dem Gerät eine Nummer und lässt sie verdeckt unterschreiben. `Unterschreiben` ist der Dienst der
   Anwendung: Stimmrecht prüfen, höchstens einmal je Person, den verdeckten Wert und die Unterschrift merken und für denselben Wert wieder herausgeben (verlorene Antwort).
   Danach alle Vermerke dieser Abstimmung in zufälliger Reihenfolge neu schreiben, damit keiner als der jüngste auffällt.
3. Die Stimme schickt das Gerät ohne Cookie an `Adresse`. Der Endpunkt prüft **`VerdeckteUnterschrift.Gueltig`**, Auswahl und ob die Nummer neu ist, und schreibt weder Person noch
   Internetadresse in Datenbank oder Log. Dieselbe Nummer noch einmal ist kein Fehler, zählt aber nicht. Im Webserver das Zugriffsprotokoll für diese Adresse abschalten.
4. Am Ende zählen, Nummern und Stimmzettel getrennt und in zufälliger Reihenfolge neu schreiben, geheimen Schlüssel löschen. Es dürfen nie mehr Nummern als Berechtigungen sein.
   Für Tests und Vorführdaten rechnet `Stimmgeraet` den Teil des Browsers in C#.
5. **`<Pruefcodeliste>`** zeigt Teilnehmenden `Pruefcode.Aus(nummer)` aller gezählten Stimmen; den eigenen sucht der Browser heraus.

Was bleibt, sagt der Stimmzettel selbst: Wer den Server betreibt und währenddessen mitliest oder das Programm ändert, kann Personen erkennen. Eine Zertifizierung gibt es nicht.
Der Browserteil (`wwwroot/lib/blindrsa`, eingecheckt) ist `@cloudflare/blindrsa-ts` 0.4.6 mit sjcl 1.0.9, gebündelt mit `esbuild --bundle --minify --format=esm` aus
`export const verfahren = () => RSABSSA.SHA384.PSS.Deterministic()`.

## Unterschrift auf dem Bildschirm (`<Unterschriftfeld>`)

Protokoll, Übergabe oder Quittung am Handy oder Tablet unterschreiben (WK-1126). `Name` sagt, wer unterschreibt; `Abgeben` bekommt ein PNG mit durchsichtigem Grund. Ohne
Zeichnen geht es mit „Namen einsetzen“. Der Dienst prüft Recht und Dateiformat und speichert das Bild mit Vorgang zu genau der Fassung, die unterschrieben wurde: Eine geänderte
Fassung braucht neue Unterschriften. Es ist eine einfache elektronische Signatur; wo das Gesetz Papier oder mehr verlangt, bleibt der Ausdruck (⚑ prüfen).

## Zahlungsverkehr (`CorePerfect.Zahlungen`)

Offene Bankformate ohne Netz und ohne Datenbank (WK-1503). Konten, Läufe, Buchungen und Rechte gehören ins System.

- **`Iban`**: `Fehler` erklärt, was nicht stimmt; `Verdeckt` für Listen, Mails und Protokoll; `GlaeubigerIdGueltig`.
- **`Bankkalender`**: Ausführungstage von Lastschriften und Überweisungen immer mit `Ab(tag)` bestimmen, sonst nennt die Vorankündigung einen Samstag, und die
  Bank zieht an einem anderen Tag ein. Feiertage der Länder sind Bankarbeitstage.
- **`SepaDatei`**: Basislastschrift pain.008.001.08 (erste und folgende Einzüge getrennt) und Überweisung pain.001.001.09.
- **`Kontoauszugsdatei`**: liest camt.053, auch als ZIP der Bank. Angenommen wird nur, was rechnerisch aufgeht; sonst `KontoauszugException` mit einer Meldung für
  Menschen. Eine Datei kann mehrere Auszüge enthalten. `Erzeugen` schreibt Auszüge für Tests und Vorführungen.

## Abwesenheit einmal melden (`CorePerfect.Ablauf`)

Eine Meldung statt vieler Absagen (WK-1118). Einen Grund fragt der Baustein nie.

- **`IAbwesenheitsquelle`** implementiert der Dienst der Anwendung: Vorschau der betroffenen Termine, Melden, Zurückziehen. **`Abwesenheitsregeln`** prüft den Zeitraum und
  findet die Vertretung für Aufgaben, auch über mehrere Abwesende hinweg und ohne Kreis.
- **`Anfragekette.Stand`** sagt je Termin, ob jemand gefunden ist, eine Antwort aussteht, wer als Nächstes zu fragen ist oder ob alle gefragt sind. Die Wartezeit wird kürzer, je näher
  der Termin rückt. Aufrufen: beim Melden, nach jeder Absage und regelmäßig im Hintergrund.
- **`<EigeneAbwesenheiten>`** (`CorePerfect.Oberflaeche.Components.Abwesenheiten`): Formular mit Vorschau, Reihenfolge der Gefragten, Stand der Suche und „Doch da“. Lädt selbst, deshalb
  je Seite nur einmal.

## Dateiablage (`CorePerfect.Ablage`)

Eine Ablage je Gruppe oder Gremium statt verstreuter Mailanhänge. Tabellen, Rechte und das endgültige Löschen bleiben in der Anwendung.

- **`IAblagequelle`** implementiert der Dienst der Anwendung: Er legt die obersten Ordner fest und prüft bei jedem Aufruf, wer liest und wer ablegt.
- **`Ablageregeln.Pruefen`** lässt nur bekannte Dateiarten zu (Endung und Inhalt müssen passen, keine Makros, kein SVG, Fotos ohne Aufnahmeort) und bereinigt
  den Namen. `ImBrowser` sagt, was sich anzeigen lässt; alles andere liefert der Endpunkt der Anwendung als Download aus.
- Baustein **`<Dateiablage>`** in `CorePerfect.Oberflaeche.Components.Ablage`: Ordnerpfad, Ablegen mehrerer Dateien, frühere Versionen, Umbenennen, Verschieben,
  Papierkorb. Der geöffnete Ordner kommt aus der Adresse. Der Baustein lädt selbst.
- **Suche in Dateien:** `Dateitext.Lesen` liefert beim Ablegen den Text von Word, Excel, PowerPoint, OpenDocument, MusicXML und Textdateien; PDF liest die Anwendung über den
  mitgegebenen Aufruf. Mit `SuchenAsync` und `Durchsuchbar` erscheint das Suchfeld, `Dateitext.Ausschnitt` zeigt die Fundstelle.
- **Links nach außen** (`Freigebbar`): je Datei, höchstens `FreigabeHoechstensTage` Tage, widerrufbar, mit Zahl der Abrufe. Die Anwendung speichert nur den Hash des Codes, prüft bei
  jedem Abruf Frist, Papierkorb und vertrauliche Ordner und begrenzt Abrufe je Adresse (WK-203).
- **Speicherplatz:** `Ablageansicht.Speicher` zeigt Belegtes und Grenze, `Ablageregeln.PasstHinein` weist ab, was nicht mehr hineinpasst.
- Gleicher Name im selben Ordner = neue Version. Gelöschtes bleibt `PapierkorbTage` Tage zurückholbar, dann entfernt es eine tägliche Automatik der Anwendung.

## Auslagen (`CorePerfect.Auslagen`)

Wer etwas ausgelegt hat, fotografiert den Beleg, trägt den Betrag ein und sieht danach, wo die Erstattung steht. Tabellen, Zuständigkeit, Bankverbindung,
Überweisung und Buchung bleiben in der Anwendung.

- **`IAuslagenquelle`** implementiert der Dienst der Anwendung. Er prüft jeden Aufruf mit **`Auslagenregeln`** (vollständige Angaben, Höchstbetrag, Frist, niemand
  gibt die eigene Auslage frei) und **`Belegpruefung`** (Art nach dem Inhalt, Fotos ohne Aufnahmeort). `Auslagenregeln.Stand` leitet den Stand aus dem Geschehenen ab.
- **Verzicht als Spende:** Füllt die Anwendung `Auslagenzeile.Verzicht`, bietet der Baustein „Verzichten und spenden“ an und ruft `AufErstattungVerzichtenAsync`;
  `Auslagenregeln.Verzichten` prüft Stand und Frist (Vorgabe drei Monate nach dem Kauf ⚑ prüfen). Rechtsgrundlage, Buchung und Bestätigung bleiben in der Anwendung.
- Bausteine in `CorePerfect.Oberflaeche.Components.Auslagen`: **`<EigeneAuslagen>`** (einreichen, Stand, zurückziehen, verzichten; zuerst fürs Handy) und
  **`<Auslagenpruefung>`** (Tabelle zum Freigeben und Zurückgeben). Beide laden selbst, deshalb je Seite nur einen verwenden.
- **`<Belegwahl @bind-Belege>`** fotografiert oder wählt Belege in jedem Formular, z. B. direkt beim Buchen. Der Dienst prüft sie mit `Belegpruefung`, das entfernt auch den Aufnahmeort.
- `Belegadresse` ist ein POST-Endpunkt der Anwendung mit Fälschungsschutz, der jede Ausgabe protokolliert.

## Jahresplan (`CorePerfect.Planung`)

Stellt den Jahresplan der Wirklichkeit gegenüber. Tabellen, Fassungen, Beschluss und Rechte bleiben in der Anwendung; sie liefert nur Beträge.

- **`Geldfakt`** ist ein Betrag (Plan, Ist oder Vorgemerkt; Einnahme oder Ausgabe) mit Merkmalen wie Kategorie und Abteilung. **`Planrechner.Rechnen`** fasst
  nach einem **`Planmerkmal`** zusammen, `Filtern` schränkt ein, `Vergleichen` nennt die Unterschiede zweier Fassungen.
- Rest = Plan − Ist − Vorgemerktes. Die Voraussicht nimmt je Posten den größeren Wert aus Plan und Ist mit Vorgemerktem und rechnet nicht vom bisherigen Verlauf
  hoch. Geplant und gebucht werden sollte deshalb auf dieselben Posten: Was ohne Plan fließt, kommt in der Voraussicht hinzu. Ist ein Betrag feiner zugeordnet, als
  geplant wurde (Eintritt eines Konzerts, geplant ist nur „Eintritte“), nennt `Geldfakt.Posten` den Posten, gegen den er rechnet.
- **`IVormerkungsquelle`** ist der Anschluss für zugesagtes Geld aus anderen Teilen der Anwendung, z. B. freigegebene Auslagen. Gebuchtes meldet die Quelle nicht mehr.
- **`<Plantafel>`** (`CorePerfect.Oberflaeche.Components.Planung`) zeigt Summen, Filter, Zusammenfassung und Tabelle; ein Klick auf eine Zeile schlüsselt sie nach dem
  nächsten Merkmal auf, `Detailadresse` führt zur Liste der Beträge. Die Wahl (`Planwahl`) hält die Seite in der Adresse.

## Postausgang (`CorePerfect.Post`)

Alles, was das System verlässt, wird mit der fachlichen Änderung gespeichert und getrennt davon zugestellt. Die Tabellen gehören der Anwendung.

```csharp
var nurScheinbar = new List<Zustellweg>();
if (!builder.Services.AddWebPush(builder.Configuration, schluesselOrdner)) nurScheinbar.Add(Zustellweg.Push);   // Push:Art=WebPush, Push:Kontakt
builder.Services.AddPostausgang<Postausgang>(nurScheinbar);   // Postausgang : IPostspeicher, IPostausgangsquelle
```

- **`IPostspeicher`** (System): `WartendeAsync` gibt heraus, was noch hinaus muss, `FesthaltenAsync` speichert jeden Versuch. Nach fünf Fehlschlägen ist Schluss.
- **`IZustellung`**: Adapter je Weg. Web Push ist dabei (RFC 8291 und 8292 ohne Fremdpaket; `Pushregeln` lässt nur die Dienste der Browserhersteller zu).
  Mail: Die Anwendung bringt einen `IMailversand` mit (z. B. SMTP) und trägt `MailZustellung` ein; Umleitung im Testmodus und Antwortadresse gelten damit für
  jeden Anbieter. `Sendung.Html` und `Bilder` sind für gestaltete Mails.
- **`ScheinbareZustellung`** übernimmt die Wege ohne echten Adapter: Nichts verlässt den Rechner.
- **`Sofortantwort.Folge`** entscheidet über Antworten mit einem Klick (WK-1122): eintragen, nichts tun oder zurücknehmen. Die öffentliche Seite zeigt ein Formular mit
  `data-coreperfect-sofort` und lädt `_content/CorePerfect.Oberflaeche/sofortantwort.js`; der GET ändert nie etwas, erst das Skript schickt ab. `Sendung.Aktionen` gibt Mitteilungen
  Schaltflächen; der Service Worker findet sie unter `aktionen` (`titel`, `adresse`, `erledigt`) und schickt den POST selbst. Safari zeigt keine, dort führt `Link` auf dieselbe Seite.
- **`Zustellwahlregel`**: welcher Weg nach der Wahl der Person gilt und wann auf eine Mitteilung doch eine Mail folgt (WK-1123).
- **`<Postausgangstabelle Quelle="…" Betrieb="…" />`**: Suche, Filter und Sortierung in der Datenbank (`Postabfrage.Treffer`, `Ausschnitt`), ein Klick auf den Betreff
  zeigt die ganze Nachricht. Verweise mit Zugangscode sind dort gekürzt, damit niemand fremde Zugänge benutzt. Rechte prüft die Anwendung.

## Texteditor und Rundschreiben (`CorePerfect.Gestaltung`, `CorePerfect.Post`)

- **`<Texteditor @bind-Text="text" Bezeichnung="Text" Bilder="bilder" />`** (`CorePerfect.Oberflaeche.Components.Editor`): der eine Editor für alle längeren Texte
  (TOAST UI Editor 3.2.2, MIT, eingecheckt unter `wwwroot/lib/toastui-editor`, lädt erst, wenn er sichtbar wird). Gestaltet wird sichtbar, Markdown über „MD“.
  Bilder aus Zwischenablage oder Datei verkleinert der Browser; sie liegen bis zum Speichern unter ihrer vorläufigen `blob:`-Adresse in `Bilder`. Die Anwendung
  speichert sie und ersetzt die Adressen im Text. Ohne `Bilder` gibt es keine. Lädt der Editor nicht, bleibt ein Textfeld.
- **`Gestaltungstext`**: `Html(markdown, bild)` für Seite und Mail, `Klartext(markdown)`, `Bildadressen(markdown)`. HTML im Text erscheint als Text, Verweise gehen nur
  auf Web, Mail und Telefon, Bilder nur über die Anwendung.
- **`<Rundschreibenformular An="…" Muster="…" Vorschau="…" Senden="…" />`** (`Components.Rundschreiben`): Vorlage oder früher Gesendetes übernehmen, Anrede
  (neutral, freundlich, förmlich, für alle gleich), Text, Vorschau an der ersten Person mit Zahl der Empfänger. `Start` füllt es „als Vorlage“ aus dem Archiv.
- **`Rundschreibenangabe.Bereinigt()`/`Pruefen()`**, **`Anreden.Fuer`**, **`Rundschreibentext`** (Klartext, HTML, Rahmen für Mailprogramme) nutzt der Dienst der
  Anwendung. Empfänger, Rechte, Tabellen und Archiv bleiben dort.

## Mandanten (`CorePerfect.Mandanten`)

Eine Software, getrennte Datenbanken und getrennte Konfiguration je Mandant (WK-816, WK-818). In einem Prozess mit einem Port läuft je Mandant eine eigene, vollständige
`WebApplication`: eigener Dienstcontainer, eigene Hintergrunddienste, Schlüssel und Grenzen. Eine Weiche unterhalb von ASP.NET Core wählt sie nach Hostname und Pfad.

```csharp
var bauer = WebApplication.CreateBuilder(args);
if (Mandantenverzeichnis.Eingerichtet(bauer.Configuration))
{
    var verzeichnis = Mandantenverzeichnis.Laden(bauer.Configuration, bauer.Environment.ContentRootPath, vorgaben);
    bauer.AddMandanten(verzeichnis, vorgaben, (b, mandant) => AnwendungAufbauenAsync(b, mandant.Kennung));   // aufbauen, nicht starten
    await bauer.Build().RunAsync();
    return;
}
// sonst dieselbe Methode mit dem eigenen Builder: ein Mandant, alles wie bisher
```

- **Einschalten:** `Mandanten:Ordner` nennt den Ordner mit je einer Datei `<kennung>.json`. Fehlt die Einstellung, ändert sich nichts. Die Kennung (`^[a-z][a-z0-9-]{1,30}$`)
  steckt in Datenbank, Ordnern und Protokoll und bleibt deshalb für immer gleich. Andere Endungen (`.json.beispiel`) zählen nicht. Gelesen wird beim Start.
- **Abgeleitet, einzeln überschreibbar:** Adresse `<gemeinsam>/v/<kennung>`, daraus Hostname und `PathBase`; Datenbank `<gemeinsam>_<kennung>`; Ordner aus `Mandantenvorgaben.Ordner` mit
  Unterordner `<kennung>`. Eine leere Datei `{}` genügt also. Eigenes regelt der Abschnitt `Mandant`: `Aktiv`, `Hostnamen` (weitere), `Datenbank` (nur der Name).
- **Positivliste:** Aus der gemeinsamen Konfiguration kommt nur, was in `Mandantenvorgaben.Gemeinsam` steht. Der Rest wird beim Start mit Namen gemeldet, nie mit Wert.
- **Verbindungen:** höchstens 20 je Mandant (`Mandanten:Poolgroesse`). Die Summe muss unter `max_connections` von PostgreSQL bleiben (Vorgabe 100).
- **Fehler:** Teilen sich zwei Mandanten Datenbank, Ordner oder Adresse, startet keiner von beiden. Wer nicht läuft, antwortet mit 503 und wird nach 5 Sekunden bis 5 Minuten neu versucht (außer bei
  fehlerhafter Datei). Unbekannte Adressen bekommen ein schlichtes 404. `<PathBase>/gesund` meldet 200 nur, wenn alle eingeschalteten Mandanten laufen, und nennt keine Namen.
- **Grenze:** Mandanten unter einem gemeinsamen Hostnamen haben denselben Browser-Ursprung: Ein Skriptfehler bei einem reicht bis zu den Cookies und Speichern der anderen. Im Echtbetrieb bekommt jeder
  Mandant einen eigenen Hostnamen. Cookie-Namen und der Anwendungsname von DataProtection enthalten in jedem Fall die Kennung.

## Tastaturbefehle (`wwwroot/coreperfect.js`)

| Kürzel | Wirkung |
|---|---|
| Alt+Nummer | Ansicht mit dieser Nummer: **Alt gedrückt halten, Nummer auf der oberen Ziffernreihe tippen, Alt loslassen** |
| Suchkürzel des Systems (z. B. Strg+K, /) | ins Feld der Alles-Suche springen |
| ? | Übersicht aller Kürzel (Dialog) |

- **Alt+Nummer:** Ausgewertet wird erst beim Loslassen von Alt; Alt+1 öffnet Nr. 1, Alt gehalten mit 1 und 2 öffnet Nr. 12 – keine
  Mehrdeutigkeit. Solange Alt gehalten wird, zeigt eine Anzeige unten „Ansicht 12: Kalender“ bzw. „Keine Ansicht 12“; **Esc** bricht
  ab. Das Loslassen von Alt wird danach nicht an den Browser weitergegeben (keine Menüleiste). Die Nummer steht im Tooltip der
  Navigation, in `aria-keyshortcuts` (nur einstellige Nummern; eine Tastenfolge kann das Attribut nicht ausdrücken), in den Suchtreffern
  und in der Übersicht mit „?“.
- Solange der Fokus in einem Eingabefeld liegt (Text, Textbereich, Auswahl, `contenteditable`), greift **nur das Suchkürzel**, und
  auch nur mit Strg oder Alt (ein „/“ oder „?“ wird geschrieben).
- Ziffern und Buchstaben werden über die physische Taste (`KeyboardEvent.code`) erkannt, also unabhängig vom Tastaturlayout.
- Es erscheinen nur Nummern und Kürzel für Befehle, die der Benutzer ausführen darf; eine gesperrte Nummer zeigt „Keine Ansicht …“.
- Eigene Aktionen: `window.coreperfect.aktion("name", () => …)` in einem Skript des Systems, Befehl mit `.Aktion("Titel", "name")`.
  Eingebaut: `coreperfect:kuerzel` (Übersicht) und `coreperfect:suche` (Suchfeld fokussieren).

### Grenzen und bekannte Konflikte

- **Firefox unter Linux** (und je nach Desktop auch Chrome/Chromium unter Linux): Alt+1 … Alt+9 wechselt den Browser-Tab, bevor die
  Seite die Taste sieht. Dort helfen nur die Alles-Suche (Strg+K) oder das Menü.
- **Ziffernblock bewusst ausgenommen:** Windows nutzt Alt+Ziffernblock für Zeichencodes (Alt+0228 = ä); ausgewertet wird nur die
  obere Ziffernreihe.
- **macOS:** Option (⌥) gilt als Alt; ⌥+Ziffer schreibt in Feldern Sonderzeichen, außerhalb von Feldern greift die Nummer. ⌘ gilt wie Strg (⌘K).
- **AltGr auf deutscher Tastatur** (Windows meldet AltGr als Strg+Alt, Linux als `AltGraph`): löst nie eine Nummer aus; AltGr+7
  schreibt weiter „{“.
- **Screenreader** (NVDA, JAWS) fangen im Lesemodus einzelne Tasten wie „?“ ab; Alt+Nummer und die Hilfe-Seite funktionieren weiter.

## Als Submodul einbinden

```powershell
git submodule add <URL von coreperfect> extern/coreperfect
```

```xml
<ProjectReference Include="..\..\extern\coreperfect\src\CorePerfect.Oberflaeche\CorePerfect.Oberflaeche.csproj" />
```

Nach dem Klonen eines Systems: `git submodule update --init`. Das Deploy-Kit bricht ab, wenn das Submodul fehlt oder nicht auf dem
eingetragenen Stand ist.
