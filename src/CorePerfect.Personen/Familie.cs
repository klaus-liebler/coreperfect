using System.ComponentModel;

namespace CorePerfect.Personen;

/// <summary>Art der Sorgebeziehung; bestimmt die Standardbefugnisse (<see cref="Befugnisregel"/>).</summary>
public enum Sorgeart
{
    [Description("gemeinsames Sorgerecht")]
    GemeinsamesSorgerecht,
    [Description("alleiniges Sorgerecht")]
    AlleinigesSorgerecht,
    [Description("Elternteil ohne Sorgerecht")]
    ElternteilOhneSorgerecht,
    Vormundschaft,
    Pflegeeltern,

    /// <summary>Betreuung einer erwachsenen Person; ihre Befugnisse enden nicht mit der Volljährigkeit.</summary>
    [Description("rechtliche Betreuung")]
    RechtlicheBetreuung,

    /// <summary>Von den Eltern beauftragt, z. B. Großeltern oder Tagesmutter: nur an- und abmelden und abholen.</summary>
    [Description("Erziehungsbeauftragte/r")]
    Erziehungsbeauftragt,
}

/// <summary>Einzelne Rechte aus einer Sorgebeziehung.</summary>
public enum Befugnis
{
    Auskunft,
    Zustellung,

    /// <summary>Von einem Termin ab- und anmelden, auch die Krankmeldung.</summary>
    [Description("An- und Abmeldung")]
    Abmeldung,
    Einwilligung,
    Zahlung,
    Abholung,
}

/// <summary>Gerichtliche oder behördliche Sperre gegen eine Person in Bezug auf ein Kind.</summary>
public enum Sperrart
{
    Auskunftssperre,
    Kontaktsperre,
    Abholverbot,
}

/// <summary>Wer sonst noch für jemanden da ist, ohne Sorgebeziehung.</summary>
public enum Bezugsfunktion
{
    Notfallkontakt,
    Abholberechtigt,
    Kontaktperson,

    /// <summary>Assistenz: sieht Termine, meldet mit an.</summary>
    Begleitperson,
}

/// <summary>Standardbefugnisse je Art (⚑ prüfen: § 1686, § 1688 BGB), Volljährigkeit und Sperren.</summary>
public static class Befugnisregel
{
    public static bool Standard(Sorgeart art, Befugnis befugnis) => art switch
    {
        Sorgeart.GemeinsamesSorgerecht or Sorgeart.AlleinigesSorgerecht or Sorgeart.Vormundschaft or Sorgeart.RechtlicheBetreuung => true,
        Sorgeart.Pflegeeltern => befugnis != Befugnis.Einwilligung,
        Sorgeart.Erziehungsbeauftragt => befugnis is Befugnis.Abmeldung or Befugnis.Abholung,
        _ => false,
    };

    /// <summary>Befugnisse, die mit der Volljährigkeit enden; bei rechtlicher Betreuung bleiben sie (⚑ Umfang der Betreuung prüfen).</summary>
    public static bool EndetMitVolljaehrigkeit(Sorgeart art, Befugnis befugnis) => art != Sorgeart.RechtlicheBetreuung && befugnis != Befugnis.Abholung;

    /// <summary>
    /// Wirksame Befugnisse zum Stichtag: Standard der Art, dann einzelne Abweichungen, dann Ende mit Volljährigkeit; zuletzt die Sperren:
    /// Ein Abholverbot nimmt nur das Abholen, jede andere Sperre alles. Notfallkontakte sind davon unberührt.
    /// </summary>
    /// <param name="auchVolljaehrig">Was in der Anwendung über die Volljährigkeit hinaus bleibt, z. B. die Zahlung durch die Eltern in einer Schule.</param>
    public static IReadOnlyList<Befugnis> Wirksam(Sorgeart art, IReadOnlyDictionary<Befugnis, bool> abweichungen, bool volljaehrig,
        IReadOnlyCollection<Sperrart> sperren, IReadOnlyCollection<Befugnis>? auchVolljaehrig = null)
    {
        ArgumentNullException.ThrowIfNull(abweichungen);
        ArgumentNullException.ThrowIfNull(sperren);
        if (sperren.Any(s => s != Sperrart.Abholverbot))
        {
            return [];
        }

        return [.. Enum.GetValues<Befugnis>()
            .Where(b => abweichungen.TryGetValue(b, out var erteilt) ? erteilt : Standard(art, b))
            .Where(b => !volljaehrig || !EndetMitVolljaehrigkeit(art, b) || auchVolljaehrig?.Contains(b) == true)
            .Where(b => b != Befugnis.Abholung || sperren.Count == 0)];
    }
}

/// <summary>Alter und Volljährigkeit, immer zur Laufzeit zum Stichtag berechnet, nie gespeichert.</summary>
public static class Lebensalter
{
    /// <summary>
    /// Vollendete Lebensjahre am Stichtag. Wer am 29. Februar geboren ist, wird in Gemeinjahren erst am 1. März ein Jahr älter
    /// (Ablauf des 28. Februar, §§ 187, 188 BGB ⚑ prüfen).
    /// </summary>
    public static int Alter(DateOnly geburtsdatum, DateOnly stichtag)
    {
        var alter = stichtag.Year - geburtsdatum.Year;
        var geburtstag = geburtsdatum is { Month: 2, Day: 29 } && !DateTime.IsLeapYear(stichtag.Year)
            ? new DateOnly(stichtag.Year, 3, 1)
            : new DateOnly(stichtag.Year, geburtsdatum.Month, geburtsdatum.Day);
        return stichtag < geburtstag ? alter - 1 : alter;
    }

    public static bool Volljaehrig(DateOnly geburtsdatum, DateOnly stichtag, int grenze = 18) => Alter(geburtsdatum, stichtag) >= grenze;
}
