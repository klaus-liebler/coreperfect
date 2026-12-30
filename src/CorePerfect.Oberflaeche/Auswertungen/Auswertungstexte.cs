using System.Globalization;
using CorePerfect.Auswertung;
using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche.Auswertungen;

/// <summary>Zahlen, Zeiträume und Werte einer Auswertung, wie sie auf der Seite stehen.</summary>
internal static class Auswertungstexte
{
    public static string Zahl(decimal wert, Kennzahl k) => wert.ToString(k.Nachkommastellen is { } n ? $"N{n}" : "#,0.##", CultureInfo.CurrentCulture);

    /// <summary>Verdeckt heißt „&lt;5“, wenn Personen gezählt werden; bei Stunden oder Prozent wäre das eine falsche Aussage über den Wert.</summary>
    public static string Zahl(Texte T, decimal? wert, Kennzahl k, int mindestens) => wert is { } w ? Zahl(w, k) : k.Art == Zusammenfassung.Personen ? $"<{mindestens}" : T["verdeckt"];

    /// <summary>„2026-03“ als „Mär 2026“; alles andere steht schon richtig im Katalog.</summary>
    public static string Wert(string dimension, string wert) =>
        dimension == Zeitdimension.Monat && DateOnly.TryParseExact(wert + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tag) ? tag.ToString("MMM yyyy", CultureInfo.CurrentCulture) : wert;

    public static string Zeitraum(Texte T, Auswertungsantwort a) =>
        a.Kennzahl?.Stichtag == true ? T["Stand {0}", a.Bis.ToString("d", CultureInfo.CurrentCulture)] : $"{a.Von.ToString("d", CultureInfo.CurrentCulture)} – {a.Bis.ToString("d", CultureInfo.CurrentCulture)}";
}
