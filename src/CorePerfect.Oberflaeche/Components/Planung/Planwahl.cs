using CorePerfect.Planung;

namespace CorePerfect.Oberflaeche.Components.Planung;

/// <summary>Was die Plantafel gerade zeigt; die Seite hält es in der Adresse.</summary>
/// <param name="Nach">Merkmal, nach dem zusammengefasst wird; leer = das erste.</param>
/// <param name="Filter">Je Merkmal höchstens ein Wert; ein leerer Wert heißt „ohne Zuordnung“.</param>
public sealed record Planwahl(string? Nach, Geldseite? Seite, IReadOnlyDictionary<string, string> Filter)
{
    public static readonly Planwahl Alles = new(null, null, new Dictionary<string, string>());

    public Planwahl MitFilter(string merkmal, string? wert)
    {
        var filter = Filter.Where(f => f.Key != merkmal).ToDictionary(f => f.Key, f => f.Value);
        if (wert is not null)
        {
            filter[merkmal] = wert;
        }

        return this with { Filter = filter };
    }
}

/// <summary>Beträge hinter einer Zahl der Tafel, für den Sprung zur Liste.</summary>
/// <param name="Filter">Filter der Tafel und der Wert der Zeile.</param>
public sealed record Planstelle(Geldart Art, Geldseite Seite, IReadOnlyDictionary<string, string> Filter);
