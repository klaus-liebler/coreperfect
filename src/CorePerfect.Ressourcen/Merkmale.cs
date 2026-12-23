using System.Globalization;

namespace CorePerfect.Ressourcen;

/// <summary>Werttyp eines Merkmals. Namen stehen so in Datenbanken der Systeme und ändern sich nicht.</summary>
public enum Merkmalstyp
{
    JaNein,

    /// <summary>Einer der festgelegten Werte, z. B. Boden: Parkett, Kunstrasen.</summary>
    Auswahl,

    /// <summary>Ganze Zahl mit Einheit, z. B. Fläche in m².</summary>
    Zahl,

    Text,
}

/// <summary>Wert eines Merkmals; je nach Typ ist genau ein Feld gefüllt. Zahlen sind Zahlen, eine Auswahl verweist auf ihren Eintrag.</summary>
public readonly record struct Merkmalswert(bool? JaNein = null, int? Zahl = null, Guid? Auswahl = null, string? Text = null);

/// <summary>Regel eines Merkmals aus dem Katalog des Systems.</summary>
/// <param name="Auswahl">Wählbare Einträge mit Name, nur bei <see cref="Merkmalstyp.Auswahl"/>.</param>
public sealed record Merkmalsregel(string Name, Merkmalstyp Typ, string? Einheit = null, IReadOnlyDictionary<Guid, string>? Auswahl = null)
{
    public const int TextHoechstens = 500;

    /// <summary>Was am Wert nicht stimmt; <c>null</c> = in Ordnung.</summary>
    public string? Fehler(Merkmalswert w) => Typ switch
    {
        _ when new object?[] { w.JaNein, w.Zahl, w.Auswahl, w.Text }.Count(x => x is not null) != 1 => $"Bitte für „{Name}“ genau einen Wert angeben.",
        Merkmalstyp.JaNein when w.JaNein is null => $"Bitte für „{Name}“ ja oder nein wählen.",
        Merkmalstyp.Zahl when w.Zahl is not >= 0 => $"Bitte für „{Name}“ eine ganze Zahl ab 0 angeben{(Einheit is null ? "" : $" ({Einheit})")}.",
        Merkmalstyp.Auswahl when w.Auswahl is not { } a || Auswahl?.ContainsKey(a) != true => $"Bitte für „{Name}“ einen der Werte wählen.",
        Merkmalstyp.Text when string.IsNullOrWhiteSpace(w.Text) || w.Text.Length > TextHoechstens => $"Bitte für „{Name}“ einen Text mit höchstens {TextHoechstens} Zeichen angeben.",
        _ => null,
    };

    /// <summary>Zur Anzeige, z. B. „1.215 m²“ oder „Kunstrasen“.</summary>
    public string Anzeige(Merkmalswert w) => Typ switch
    {
        Merkmalstyp.JaNein => w.JaNein == true ? "ja" : "nein",
        Merkmalstyp.Zahl => w.Zahl is { } z ? z.ToString("N0", CultureInfo.CurrentCulture) + (Einheit is null ? "" : $" {Einheit}") : "–",
        Merkmalstyp.Auswahl => w.Auswahl is { } a ? Auswahl?.GetValueOrDefault(a) ?? "–" : "–",
        _ => w.Text ?? "–",
    };

    /// <summary>
    /// Erfüllt der Wert, was gebraucht wird? Zahl: mindestens; sonst gleich. <c>null</c> = nicht bekannt, das ist keine Absage. Freitext lässt sich nicht prüfen.
    /// </summary>
    public bool? Erfuellt(Merkmalswert? vorhanden, Merkmalswert gebraucht) => vorhanden is not { } v ? null : Typ switch
    {
        Merkmalstyp.JaNein => v.JaNein == gebraucht.JaNein,
        Merkmalstyp.Zahl => v.Zahl >= gebraucht.Zahl,
        Merkmalstyp.Auswahl => v.Auswahl == gebraucht.Auswahl,
        _ => null,
    };
}
