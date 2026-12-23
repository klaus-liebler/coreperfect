namespace CorePerfect.Tabellen;

/// <summary>Eine eingelesene Tabelle, noch nichts gedeutet: Überschriften und Zeilen als Text.</summary>
/// <param name="Pruefsumme">SHA-256 der Datei, um dieselbe Datei wiederzuerkennen.</param>
/// <param name="Herkunft">Wie gelesen wurde, für die Anzeige: „Excel, Blatt Mitglieder“ oder „CSV, Trennzeichen ;, Windows-1252“.</param>
public sealed record Tabelle(string Dateiname, string Pruefsumme, string Herkunft, IReadOnlyList<string> Spalten, IReadOnlyList<Tabellenzeile> Zeilen);

/// <param name="Nummer">Zeile, wie Excel sie zählt; so finden die Leute sie in ihrer Datei wieder.</param>
/// <param name="Werte">Genau so viele wie Spalten, ohne Leerzeichen am Rand.</param>
public sealed record Tabellenzeile(int Nummer, IReadOnlyList<string> Werte);

/// <summary>Die Datei lässt sich nicht lesen. Der Text ist für die Anwendenden gedacht.</summary>
public sealed class Tabellenfehler(string text, Exception? ursache = null) : Exception(text, ursache);

/// <summary>Obergrenzen gegen übergroße und absichtlich aufgeblähte Dateien.</summary>
public sealed record Tabellengrenzen(int Bytes = 5 * 1024 * 1024, int Zeilen = 20_000, int Spalten = 200, long EntpacktBytes = 100L * 1024 * 1024);
