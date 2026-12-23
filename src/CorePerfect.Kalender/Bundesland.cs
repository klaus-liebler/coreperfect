namespace CorePerfect.Kalender;

/// <summary>Die 16 Länder. Die Namen stehen so in Datenbanken der Systeme und ändern sich nicht.</summary>
public enum Bundesland
{
    BadenWuerttemberg,
    Bayern,
    Berlin,
    Brandenburg,
    Bremen,
    Hamburg,
    Hessen,
    MecklenburgVorpommern,
    Niedersachsen,
    NordrheinWestfalen,
    RheinlandPfalz,
    Saarland,
    Sachsen,
    SachsenAnhalt,
    SchleswigHolstein,
    Thueringen,
}

public static class Bundeslaender
{
    /// <summary>Amtlicher Name, z. B. „Nordrhein-Westfalen“.</summary>
    public static string Name(this Bundesland land) => land switch
    {
        Bundesland.BadenWuerttemberg => "Baden-Württemberg",
        Bundesland.MecklenburgVorpommern => "Mecklenburg-Vorpommern",
        Bundesland.NordrheinWestfalen => "Nordrhein-Westfalen",
        Bundesland.RheinlandPfalz => "Rheinland-Pfalz",
        Bundesland.SachsenAnhalt => "Sachsen-Anhalt",
        Bundesland.SchleswigHolstein => "Schleswig-Holstein",
        Bundesland.Thueringen => "Thüringen",
        _ => land.ToString(),
    };
}
