using static CorePerfect.Kalender.Bundesland;

namespace CorePerfect.Kalender;

/// <param name="Datum">Tag.</param>
/// <param name="Name">Name, z. B. „Fronleichnam“.</param>
/// <param name="NurIn">Gilt nur in einem Teil des Landes, z. B. „Augsburg“; leer = im ganzen Land.</param>
public sealed record Feiertag(DateOnly Datum, string Name, string? NurIn = null)
{
    public bool Landesweit => NurIn is null;
}

/// <summary>
/// Gesetzliche Feiertage je Bundesland, berechnet und nicht importiert. ⚑ prüfen: Die Zuordnung zu den Ländern ist noch nicht gegen die
/// Feiertagsgesetze geprüft, vor allem die Sonderfälle (siehe README, „Kalender“). Ändert ein Land sein Gesetz, muss diese Datei nachziehen.
/// </summary>
public static class Feiertage
{
    /// <summary>Für frühere Jahre galten in mehreren Ländern andere Regeln; sie sind hier nicht abgebildet.</summary>
    public const int ErstesJahr = 2018;

    public const int LetztesJahr = 2199;

    /// <summary>Ostersonntag im gregorianischen Kalender (anonyme Osterformel nach Meeus/Jones/Butcher).</summary>
    public static DateOnly Ostersonntag(int jahr)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(jahr, 1583);
        var a = jahr % 19;
        var (b, c) = (jahr / 100, jahr % 100);
        var (d, e) = (b / 4, b % 4);
        var g = (b - ((b + 8) / 25) + 1) / 3;
        var h = ((19 * a) + b - d - g + 15) % 30;
        var l = (32 + (2 * e) + (2 * (c / 4)) - h - (c % 4)) % 7;
        var m = (a + (11 * h) + (22 * l)) / 451;
        var n = h + l - (7 * m) + 114;
        return new DateOnly(jahr, n / 31, (n % 31) + 1);
    }

    /// <summary>Alle Feiertage des Jahres im Land, nach Datum, auch solche, die nur in einem Teil des Landes gelten.</summary>
    public static IReadOnlyList<Feiertag> Fuer(int jahr, Bundesland land)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(jahr, ErstesJahr);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(jahr, LetztesJahr);
        if (!Enum.IsDefined(land))
        {
            throw new ArgumentOutOfRangeException(nameof(land));
        }

        var ostern = Ostersonntag(jahr);
        var liste = new List<Feiertag>();
        void Am(int monat, int tag, string name, string? nurIn = null) => liste.Add(new(new(jahr, monat, tag), name, nurIn));
        void Ostern(int abstand, string name, string? nurIn = null) => liste.Add(new(ostern.AddDays(abstand), name, nurIn));

        Am(1, 1, "Neujahr");
        Ostern(-2, "Karfreitag");
        Ostern(1, "Ostermontag");
        Am(5, 1, "Tag der Arbeit");
        Ostern(39, "Christi Himmelfahrt");
        Ostern(50, "Pfingstmontag");
        Am(10, 3, "Tag der Deutschen Einheit");
        Am(12, 25, "1. Weihnachtstag");
        Am(12, 26, "2. Weihnachtstag");

        if (land is BadenWuerttemberg or Bayern or SachsenAnhalt)
        {
            Am(1, 6, "Heilige Drei Könige");
        }

        // ⚑ prüfen: Berlin seit 2019, Mecklenburg-Vorpommern seit 2023
        if ((land == Berlin && jahr >= 2019) || (land == MecklenburgVorpommern && jahr >= 2023))
        {
            Am(3, 8, "Internationaler Frauentag");
        }

        // ⚑ prüfen: einmalige Feiertage in Berlin
        if (land == Berlin && jahr is 2020 or 2025)
        {
            Am(5, 8, "Tag der Befreiung");
        }

        if (land == Berlin && jahr == 2028)
        {
            Am(6, 17, "75. Jahrestag des Volksaufstands vom 17. Juni 1953");
        }

        if (land == Brandenburg)
        {
            Ostern(0, "Ostersonntag");
            Ostern(49, "Pfingstsonntag");
        }

        switch (land)
        {
            case BadenWuerttemberg or Bayern or Hessen or NordrheinWestfalen or RheinlandPfalz or Saarland:
                Ostern(60, "Fronleichnam");
                break;
            case Sachsen or Thueringen:   // ⚑ prüfen: nur in einzelnen, vorwiegend katholischen Gemeinden
                Ostern(60, "Fronleichnam", "einzelnen Gemeinden");
                break;
        }

        if (land == Saarland)
        {
            Am(8, 15, "Mariä Himmelfahrt");
        }

        if (land == Bayern)   // ⚑ prüfen
        {
            Am(8, 8, "Augsburger Friedensfest", "Augsburg");
            Am(8, 15, "Mariä Himmelfahrt", "Gemeinden mit überwiegend katholischer Bevölkerung");
        }

        if (land == Thueringen && jahr >= 2019)   // ⚑ prüfen
        {
            Am(9, 20, "Weltkindertag");
        }

        // ⚑ prüfen: Bremen, Hamburg, Niedersachsen und Schleswig-Holstein seit 2018
        if (land is Brandenburg or Bremen or Hamburg or MecklenburgVorpommern or Niedersachsen or Sachsen or SachsenAnhalt or SchleswigHolstein or Thueringen)
        {
            Am(10, 31, "Reformationstag");
        }

        if (land is BadenWuerttemberg or Bayern or NordrheinWestfalen or RheinlandPfalz or Saarland)
        {
            Am(11, 1, "Allerheiligen");
        }

        if (land == Sachsen)
        {
            // Mittwoch vor dem 23. November
            var tag = new DateOnly(jahr, 11, 22);
            liste.Add(new(tag.AddDays(-(((int)tag.DayOfWeek - (int)DayOfWeek.Wednesday + 7) % 7)), "Buß- und Bettag"));
        }

        return liste.OrderBy(f => f.Datum).ThenBy(f => f.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>Feiertag an diesem Tag; <c>null</c>, wenn keiner ist oder das Jahr nicht abgedeckt ist. Landesweite gehen vor.</summary>
    public static Feiertag? Am(DateOnly tag, Bundesland land) => tag.Year is < ErstesJahr or > LetztesJahr ? null
        : Fuer(tag.Year, land).Where(f => f.Datum == tag).OrderByDescending(f => f.Landesweit).FirstOrDefault();
}
