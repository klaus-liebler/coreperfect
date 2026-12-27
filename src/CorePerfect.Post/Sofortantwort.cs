namespace CorePerfect.Post;

/// <summary>Was zu einer Einladung zuletzt gespeichert ist.</summary>
/// <param name="Antwort">Leer = zurückgenommen, die Frage ist wieder offen.</param>
/// <param name="Seit">Zeitpunkt der Antwort.</param>
/// <param name="DirektAusMail">Entstand beim Öffnen des Links aus einer Mail, nicht auf einer Schaltfläche.</param>
public sealed record Antwortstand<T>(T? Antwort, DateTimeOffset Seit, bool DirektAusMail) where T : struct;

public enum Antwortfolge
{
    Eintragen,

    /// <summary>Es bleibt, wie es ist; die Seite zeigt den Stand und die Schaltfläche zum Ändern.</summary>
    Unveraendert,

    /// <summary>Die frühere Antwort gilt nicht mehr, die Seite fragt nach.</summary>
    Zuruecknehmen,
}

/// <summary>
/// Antwort mit einem Klick aus einer Mail, ohne Anmeldung (WK-1122). Mailprogramme und Virenscanner öffnen Verweise vorab, manche führen dabei auch Skripte aus. Deshalb trägt
/// ein Verweis aus der Mail nur die erste Antwort ein, und zwei gegensätzliche kurz nacheinander heben sich auf. Schaltflächen auf der Seite und in Mitteilungen gelten immer.
/// </summary>
public static class Sofortantwort
{
    /// <summary>Öffnet jemand so schnell auch den Verweis für die Gegenantwort, war es vermutlich ein Prüfprogramm.</summary>
    public static readonly TimeSpan Widerspruchsfrist = TimeSpan.FromMinutes(2);

    /// <param name="gewuenscht">Antwort, die der Verweis oder die Schaltfläche nennt.</param>
    /// <param name="bisher">Letzter Stand; <c>null</c>, wenn es zu dieser Einladung noch keine Antwort gab.</param>
    /// <param name="direktAusMail">Verweis aus der Mail, der sich beim Öffnen selbst absendet.</param>
    /// <param name="jetzt">Zeitpunkt.</param>
    public static Antwortfolge Folge<T>(T gewuenscht, Antwortstand<T>? bisher, bool direktAusMail, DateTimeOffset jetzt) where T : struct
    {
        if (bisher is null)
        {
            return Antwortfolge.Eintragen;
        }

        var gleich = bisher.Antwort is { } a && EqualityComparer<T>.Default.Equals(a, gewuenscht);
        if (!direktAusMail)
        {
            return gleich && !bisher.DirektAusMail ? Antwortfolge.Unveraendert : Antwortfolge.Eintragen;   // Bestätigen macht eine Antwort aus der Mail fest
        }

        return !gleich && bisher is { Antwort: not null, DirektAusMail: true } && jetzt - bisher.Seit < Widerspruchsfrist ? Antwortfolge.Zuruecknehmen : Antwortfolge.Unveraendert;
    }
}
