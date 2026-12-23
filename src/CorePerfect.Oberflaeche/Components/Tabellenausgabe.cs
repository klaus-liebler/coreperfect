using System.Globalization;
using System.Text;

namespace CorePerfect.Oberflaeche.Components;

/// <summary>Schreibt eine Excel-Datei. Die Anwendung trägt dafür <c>Tabellenschreiber.Excel</c> aus CorePerfect.Tabellen ein; ohne Eintrag bieten Tabellen nur CSV an.</summary>
public delegate byte[] Excelausgabe(string blatt, IReadOnlyList<string> kopf, IReadOnlyList<IReadOnlyList<object?>> zeilen);

/// <summary>Was ausgegeben wurde: welche Liste, wie viele Zeilen, welche Spalten, welches Format und mit welcher Suche und welchen Filtern.</summary>
public sealed record Ausgabeangaben(int Zeilen, IReadOnlyList<string> Spalten, string Format, string Liste = "", string? Auswahl = null);

/// <summary>
/// Hält jede Ausgabe einer <see cref="Datentabelle{TZeile}"/> fest (Datenschutz: wer, wann, was). Die Anwendung trägt eine Umsetzung als Dienst ein;
/// die Tabelle ruft sie vor jeder Datei, sodass keine Seite es vergessen kann. Ohne Eintrag wird nichts festgehalten.
/// </summary>
public interface IAusgabeprotokoll
{
    Task FesthaltenAsync(Ausgabeangaben angaben, CancellationToken abbruch = default);
}

public static class Tabellenausgabe
{
    /// <summary>CSV, wie Excel es in deutscher Einstellung öffnet: Strichpunkt, UTF-8 mit Kennung.</summary>
    public static byte[] Csv(IReadOnlyList<string> kopf, IReadOnlyList<IReadOnlyList<object?>> zeilen)
    {
        ArgumentNullException.ThrowIfNull(kopf);
        ArgumentNullException.ThrowIfNull(zeilen);
        var text = new StringBuilder();
        foreach (var z in zeilen.Prepend(kopf))
        {
            text.AppendJoin(';', z.Select(Feld)).Append("\r\n");
        }

        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static string Feld(object? wert)
    {
        var text = wert switch
        {
            null => "",
            bool b => b ? "Ja" : "Nein",
            DateOnly d => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
            DateTime d => d.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.GetCultureInfo("de-DE")),
            _ => wert.ToString() ?? "",
        };

        // Beginnt ein Text wie eine Formel, würde Excel ihn ausführen (CSV-Injektion)
        if (wert is string && text.Length > 0 && "=+-@\t\r".Contains(text[0], StringComparison.Ordinal))
        {
            text = "'" + text;
        }

        return text.AsSpan().IndexOfAny(";\"\r\n") < 0 ? text : $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
