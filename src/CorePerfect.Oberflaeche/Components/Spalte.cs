using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace CorePerfect.Oberflaeche.Components;

/// <summary>
/// Spalte einer <see cref="Datentabelle{TZeile}"/>. Meist genügen Titel und Wert; der Inhalt ist nur nötig, wenn in der Zelle mehr als Text steht.
/// Bedingte Spalten (<c>@if</c>) müssen beim ersten Anzeigen feststehen.
/// </summary>
public sealed class Spalte<TZeile> : ComponentBase, ITabellenspalte<TZeile>, IDisposable
{
    private string? kennung;

    [CascadingParameter] private Datentabelle<TZeile>? Tabelle { get; set; }

    [Parameter, EditorRequired] public string Titel { get; set; } = string.Empty;

    /// <summary>Zum Sortieren, Suchen, Filtern und Ausgeben. Fehlt er, ist es eine Spalte mit Schaltflächen: Ihr Titel wird nur vorgelesen.</summary>
    [Parameter] public Func<TZeile, object?>? Wert { get; set; }

    /// <summary>Text der Zelle, wenn er anders lauten soll als der Wert, z. B. „12,50 €“.</summary>
    [Parameter] public Func<TZeile, string?>? Text { get; set; }

    [Parameter] public RenderFragment<TZeile>? ChildContent { get; set; }

    /// <summary>Wonach gefiltert wird, wenn es gröber sein soll als der Wert: ein Text oder mehrere (<c>IEnumerable&lt;string&gt;</c>), z. B. Altersgruppen.</summary>
    [Parameter] public Func<TZeile, object?>? Filterwert { get; set; }

    /// <summary>Alle Filterwerte, wenn die Datenbank filtert: Die Tabelle kennt dann nur einen Ausschnitt.</summary>
    [Parameter] public IReadOnlyList<string>? Werte { get; set; }

    /// <summary>Leer = von selbst, wenn sich Werte wiederholen.</summary>
    [Parameter] public bool? Filterbar { get; set; }

    /// <summary>Aus bei Werten, nach denen die Datenbank einer langen Tabelle nicht ordnen kann.</summary>
    [Parameter] public bool Sortierbar { get; set; } = true;

    /// <summary>Nennt die Zeile (Zeilenkopf). Ohne Angabe ist es die erste Spalte.</summary>
    [Parameter] public bool Haupt { get; set; }

    /// <summary>Filterwerte nennen Personen: Sie stehen nie in der Adresse und werden nicht von selbst angeboten.</summary>
    [Parameter] public bool Vertraulich { get; set; }

    /// <summary>Zahlen rechtsbündig.</summary>
    [Parameter] public bool Zahl { get; set; }

    /// <summary>Nur ab Tablet; auf dem Handy ist dafür kein Platz.</summary>
    [Parameter] public bool Breit { get; set; }

    [Parameter] public string? Klasse { get; set; }

    /// <summary>Kurzer Name in der Adresse und für die Abfrage; ohne Angabe der Titel in Kleinbuchstaben.</summary>
    [Parameter] public string? Kennung { get; set; }

    string ITabellenspalte<TZeile>.Kennung => Kurz;

    internal string Kurz => kennung ??= Kennung ?? new string([.. Titel.ToLowerInvariant().Where(char.IsLetterOrDigit)]);

    bool ITabellenspalte<TZeile>.Haupt => Haupt || Tabelle?.Hauptspalte == this;

    object? ITabellenspalte<TZeile>.Wert(TZeile zeile) => Wert?.Invoke(zeile);

    string ITabellenspalte<TZeile>.Text(TZeile zeile) => Anzeigetext(zeile);

    IReadOnlyList<string> ITabellenspalte<TZeile>.Filterwerte(TZeile zeile) => (Filterwert is null ? Wert?.Invoke(zeile) : Filterwert(zeile)) switch
    {
        null or "" => [],
        string s => [s],
        IEnumerable<string> mehrere => [.. mehrere.Where(m => m.Length > 0).Distinct()],
        DateOnly d => [d.Year.ToString(CultureInfo.InvariantCulture)],
        DateTime d => [d.Year.ToString(CultureInfo.InvariantCulture)],
        var w => [Formatieren(w)],
    };

    internal string Anzeigetext(TZeile zeile) => Text is null ? Formatieren(Wert?.Invoke(zeile)) : Text(zeile) ?? "";

    public void Dispose() => Tabelle?.Entfernen(this);

    protected override void OnInitialized() => (Tabelle ?? throw new InvalidOperationException("Eine Spalte gehört in eine Datentabelle.")).Aufnehmen(this);

    private static string Formatieren(object? wert) => wert switch
    {
        null => "",
        bool b => b ? "Ja" : "Nein",
        DateOnly d => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
        DateTime d => d.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
        IEnumerable<string> mehrere => string.Join(", ", mehrere),
        IFormattable f => f.ToString(null, CultureInfo.CurrentCulture),
        _ => wert.ToString() ?? "",
    };
}

/// <summary>Zeigt den Inhalt eine Runde später: Bis dahin haben sich die Spalten angemeldet.</summary>
public sealed class Aufschub : ComponentBase
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder) => builder?.AddContent(0, ChildContent);
}

/// <summary>Die angehakten Zeilen, wie die Aktionen einer Tabelle sie bekommen.</summary>
/// <param name="Zeilen">Filtert die Datenbank, sind es nur die schon geladenen; maßgeblich ist <paramref name="Schluessel"/>.</param>
/// <param name="Name">Wie die Zeile heißt, für Rückfragen und Meldungen.</param>
public sealed record Tabellenauswahl<TZeile>(IReadOnlyList<Guid> Schluessel, IReadOnlyList<TZeile> Zeilen, Action<IEnumerable<Guid>> Setzen, Func<Guid, string> Name)
{
    public int Anzahl => Schluessel.Count;

    /// <summary>Nach getaner Arbeit alle Häkchen wegnehmen.</summary>
    public void Aufheben() => Setzen([]);

    /// <summary>Nach einem Teilerfolg nur die Zeilen angehakt lassen, bei denen es nicht ging.</summary>
    public void Behalten(IEnumerable<Guid> schluessel) => Setzen(schluessel);
}
