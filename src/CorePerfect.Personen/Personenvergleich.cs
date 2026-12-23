using CorePerfect.Suche;

namespace CorePerfect.Personen;

public enum Uebereinstimmung
{
    Keine,

    /// <summary>Könnte dieselbe Person sein: Das entscheidet ein Mensch.</summary>
    Moeglich,

    Sicher,
}

/// <summary>Warum zwei Einträge dieselbe Person sein könnten; den Text dazu zeigt die Oberfläche in der Sprache des Benutzers.</summary>
public enum Vergleichsgrund
{
    Keiner,
    NameUndGeburtstag,

    /// <summary>Gleicher Name, bei mindestens einem Eintrag fehlt der Geburtstag.</summary>
    NameOhneGeburtstag,

    /// <summary>Gleicher Name, Geburtstag in einer Stelle anders oder Tag und Monat vertauscht.</summary>
    GeburtstagVertippt,

    /// <summary>Vor- und Nachname vertauscht.</summary>
    NameVertauscht,

    /// <summary>Gleicher Geburtstag und Vorname, anderer Nachname: vielleicht geheiratet.</summary>
    AndererNachname,

    /// <summary>Gleicher Geburtstag, ähnlich geschriebener oder gleich klingender Name.</summary>
    AehnlicherName,
}

public sealed record Personenangaben(string Vorname, string Nachname, DateOnly? Geburtsdatum);

public readonly record struct Vergleichsergebnis(Uebereinstimmung Stand, Vergleichsgrund Grund)
{
    public static readonly Vergleichsergebnis Keine = new(Uebereinstimmung.Keine, Vergleichsgrund.Keiner);
}

/// <summary>
/// Sind zwei Einträge dieselbe Person? Feste Regeln für Aufnahme, Import und die Suche nach Dubletten; sie führen nie selbst zusammen.
/// Umlaute, Akzente, Groß- und Kleinschreibung und Bindestriche zählen nicht. Sehr kurze Namen gelten nur gleich als gleich („Tim“ ist nicht „Tom“).
/// </summary>
public static class Personenvergleich
{
    public static Vergleichsergebnis Vergleichen(Personenangaben a, Personenangaben b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        var (vorA, vorB) = (Unscharf.Woerter(a.Vorname), Unscharf.Woerter(b.Vorname));
        var (nachA, nachB) = (Schluessel(a.Nachname), Schluessel(b.Nachname));
        if (vorA.Count == 0 || vorB.Count == 0)
        {
            return Vergleichsergebnis.Keine;
        }

        // „Anna Maria“ und „Anna“ sind dieselbe, „Anna Maria“ und „Anna Lena“ vielleicht
        var gleicherName = nachA == nachB && vorA.Zip(vorB).All(p => p.First == p.Second);
        var vertauscht = nachA.Length > 0 && nachB.Length > 0 && Schluessel(a.Vorname) == nachB && Schluessel(b.Vorname) == nachA;
        if (a.Geburtsdatum is not { } x || b.Geburtsdatum is not { } y)
        {
            return gleicherName ? Moeglich(Vergleichsgrund.NameOhneGeburtstag) : vertauscht ? Moeglich(Vergleichsgrund.NameVertauscht) : Vergleichsergebnis.Keine;
        }

        if (x != y)
        {
            return gleicherName && Vertippt(x, y) ? Moeglich(Vergleichsgrund.GeburtstagVertippt) : Vergleichsergebnis.Keine;
        }

        return gleicherName ? new(Uebereinstimmung.Sicher, Vergleichsgrund.NameUndGeburtstag)
            : vertauscht ? Moeglich(Vergleichsgrund.NameVertauscht)
            : Aehnlich(vorA[0], vorB[0]) && (Aehnlich(nachA, nachB) || Unscharf.Woerter(a.Nachname).Intersect(Unscharf.Woerter(b.Nachname)).Any()) ? Moeglich(Vergleichsgrund.AehnlicherName)
            : vorA[0] == vorB[0] ? Moeglich(Vergleichsgrund.AndererNachname)
            : Vergleichsergebnis.Keine;
    }

    /// <summary>Name zum Vergleichen: klein, Umlaute aufgelöst, ohne Leer- und Satzzeichen.</summary>
    internal static string Schluessel(string text) => string.Concat(Unscharf.Woerter(text));

    private static Vergleichsergebnis Moeglich(Vergleichsgrund grund) => new(Uebereinstimmung.Moeglich, grund);

    private static bool Aehnlich(string a, string b) =>
        a == b || (Math.Min(a.Length, b.Length) >= 4
            && ((Unscharf.Klang(a) is { Length: > 0 } k && k == Unscharf.Klang(b)) || Unscharf.Abstand(a, b) <= (Math.Min(a.Length, b.Length) >= 8 ? 2 : 1)));

    /// <summary>Tag und Monat vertauscht oder eine der drei Angaben anders.</summary>
    private static bool Vertippt(DateOnly x, DateOnly y) =>
        (x.Day == y.Month && x.Month == y.Day && x.Year == y.Year) || (x.Day == y.Day ? 1 : 0) + (x.Month == y.Month ? 1 : 0) + (x.Year == y.Year ? 1 : 0) == 2;
}
