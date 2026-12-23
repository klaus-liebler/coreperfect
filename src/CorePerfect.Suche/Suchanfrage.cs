namespace CorePerfect.Suche;

/// <summary>
/// Eine Eingabe gegen viele Datensätze: einmal zerlegt, dann je Zeile bewertet oder geprüft. Für Alles-Suchen und Listenfilter.
/// Jedes getippte Wort muss im Titel oder im Zusatz passen; der Zusatz (Ort, Datum, Stichwörter) zählt weniger und verzeiht weniger,
/// sonst findet jede Suche zu viel.
/// </summary>
public sealed class Suchanfrage(string? eingabe)
{
    /// <summary>Gewicht eines Treffers im Zusatz gegenüber dem Titel (1,0).</summary>
    public const double GewichtZusatz = 0.6;

    private readonly IReadOnlyList<string> woerter = Unscharf.Woerter(eingabe);

    /// <summary>Keine Buchstaben oder Ziffern getippt: Listen zeigen dann alles.</summary>
    public bool Leer => woerter.Count == 0;

    /// <summary>0 = passt nicht, sonst bis 100. Beginnt der Titel mit der Eingabe, gibt es einen Zuschlag wie in der Befehlssuche.</summary>
    public int Bewerten(string? titel, string? zusatz = null)
    {
        if (Leer)
        {
            return 0;
        }

        var (t, z) = (Unscharf.Woerter(titel), Unscharf.Woerter(zusatz));
        double summe = 0;
        foreach (var s in woerter)
        {
            var beste = Math.Max(Beste(s, t, Schaerfe.Normal), Beste(s, z, Schaerfe.Streng) * GewichtZusatz);
            if (beste <= 0)
            {
                return 0;
            }

            summe += beste;
        }

        var zuschlag = string.Join(' ', t).StartsWith(string.Join(' ', woerter), StringComparison.Ordinal) ? 5 : 0;
        return (int)Math.Round(Math.Min(100, summe / woerter.Count + zuschlag), MidpointRounding.AwayFromZero);
    }

    /// <summary>Für Listenfilter; eine leere Eingabe passt auf alles.</summary>
    public bool Passt(string? titel, string? zusatz = null) => Leer || Bewerten(titel, zusatz) > 0;

    private static int Beste(string s, IReadOnlyList<string> worte, Schaerfe schaerfe) => worte.Count == 0 ? 0 : worte.Max(w => Unscharf.Wortbewertung(s, w, schaerfe));
}
