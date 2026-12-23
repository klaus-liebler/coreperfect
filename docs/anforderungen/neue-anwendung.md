# Neue Anwendung beginnen

Reihenfolge für ein leeres Repository. Nach Schritt 4 sind die gemeinsamen Anforderungen bekannt, ohne dass jemand daran erinnern muss.

1. **coreperfect einbinden:** `git submodule add ../coreperfect.git extern/coreperfect`, dann Projektverweise wie im [README](../../README.md#als-submodul-einbinden).
2. **`CLAUDE.md` anlegen** nach der Vorlage unten. Die Zeile mit `@` lädt die [Kurzfassung](kurzfassung.md) in jede Sitzung.
3. **Ist-Stand anlegen:** `docs/sicherheit-und-betrieb.md` nach [Vorlage](../sicherheit-und-betrieb/systemprofil-vorlage.md) für WK-1nn bis WK-6nn und
   `docs/coreperfect-anforderungen.md` (unten) für alle übrigen Nummern.
4. **Test anlegen,** der beide Dateien gegen coreperfect prüft (unten).
5. **Spezifikation schreiben:** nur Fachliches. Je Modul prüfen: Was davon ist nicht fachlich eigen und entsteht deshalb in coreperfect (WK-1604)?
   Welche Daten sind bitemporal? Was ist besonders geschützt und wann wird es gelöscht?
   Was findet die Alles-Suche? Was darf in den Export? Welche Automatik läuft? Welche Tour gehört dazu?
   Portale von Anfang an mitdenken, gebaut wird die Verwaltung zuerst.
6. **Erste Iteration** erfüllt alles mit **A** im [Katalog](anwendungen.md): Vorgang, Zeitlichkeit, Rechte im Dienst, Postausgang, Verzeichnis der
   Personendaten, Seitenrahmen mit Alles-Suche, eine vollständige Tabelle mit Dialog und Detailseite. Danach kommt Fachliches dazu.

## Vorlage `CLAUDE.md`

```markdown
# <Anwendung> – Hinweise für Claude Code

<Ein Satz: wofür, für wen. Demodaten zeigen Erfundenes.>

Gemeinsame Regeln aller Anwendungen (verbindlich, Nummern WK-…):

@extern/coreperfect/docs/anforderungen/kurzfassung.md

- Vor neuen Tabellen, Seiten, Automatiken und Schnittstellen den passenden Abschnitt in `extern/coreperfect/docs/anforderungen/anwendungen.md` lesen.
- Stand je WK-Nummer in `docs/coreperfect-anforderungen.md` und `docs/sicherheit-und-betrieb.md` im selben Commit nachziehen.
- Neue Regeln, die für alle Anwendungen gelten, zuerst in coreperfect eintragen.

## Nur in dieser Anwendung

<Befehle, Struktur, fachliche Regeln, Abweichungen mit Grund>
```

Ohne `git submodule update --init` fehlt die eingebundene Datei; deshalb gehört der Befehl unter „Befehle“ an die erste Stelle.

## Vorlage `docs/coreperfect-anforderungen.md`

✅ umgesetzt · ⚠️ teilweise · ❌ noch nicht · entfällt. Außer bei ✅ steht immer dabei, was fehlt oder warum.
„entfällt“ steht erst da, wenn auf Nachfrage bestätigt ist, dass die Regel hier nicht passt.

```markdown
| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-801 | ✅ | `BitemporaleVersion`, Architekturtest |
| WK-812 | entfällt | keine Finanzdaten |
| WK-1301 | ❌ | Touren, Fahrplan I6 |
```

## Test

```csharp
[Fact]
public void Zu_jeder_coreperfect_Anforderung_steht_ein_Stand() =>
    Anforderungsabdeckung.Befunde(Path.Combine(wurzel, "extern/coreperfect"),
        Path.Combine(wurzel, "docs/sicherheit-und-betrieb.md"),
        Path.Combine(wurzel, "docs/coreperfect-anforderungen.md")).ShouldBeEmpty();
```

`Anforderungsabdeckung` (Namensraum `CorePerfect.Oberflaeche.Anforderungen`) meldet fehlende, doppelte und unbekannte Nummern, ungültige Stände und
fehlende Begründungen. Kommt mit einem neuen coreperfect-Stand eine Anforderung dazu, schlägt der Test fehl, bis die Anwendung sich dazu äußert.

## Bestehende Anwendung nachziehen

coreperfect aktualisieren, die `@`-Zeile in `CLAUDE.md` ergänzen, doppelte Regeln dort streichen, Ist-Stand anlegen (ehrlich mit ❌) und den Test
dazunehmen. Eigene Querschnittsregeln der Spezifikation behalten ihre Nummern und verweisen auf die WK-Nummer.
