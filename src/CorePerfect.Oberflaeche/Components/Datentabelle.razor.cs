using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.JSInterop;

namespace CorePerfect.Oberflaeche.Components;

public partial class Datentabelle<TZeile>
{
    private const int Schritt = 50;

    /// <summary>Ab so vielen Zeilen stehen Suche und Filter darüber; eine Handvoll überblickt man auch so.</summary>
    private const int Werkzeugschwelle = 8;

    private readonly string kurz = "wt" + Guid.NewGuid().ToString("N")[..8];
    private readonly List<Spalte<TZeile>> spalten = [];
    private readonly HashSet<Guid> gewaehlt = [];
    private readonly HashSet<Guid> zu = [];
    private readonly SemaphoreSlim abfrage = new(1, 1);
    private readonly List<TZeile> nachgeladen = [];
    private readonly HashSet<Guid> ebenenGeladen = [];
    private Tabellenstand stand = new();
    private IReadOnlyList<TZeile>? zeilen;
    private object? auffrischung;
    private string? pfad;
    private IReadOnlyList<TZeile> alle = [];
    private IReadOnlyList<TZeile> treffer = [];
    private IReadOnlyList<Sichtzeile<TZeile>> sichtbar = [];
    private List<(Spalte<TZeile> Spalte, IReadOnlyList<Filterangebot> Werte)> filter = [];
    private List<(Spalte<TZeile> Spalte, string Wert)> badges = [];
    private HashSet<Guid> zuklappbar = [];
    private bool veraltet = true, bereit, werkzeuge, laedt, alleGewaehlt, mitUnterebenen, alsKalender;
    private int anzahl = Schritt, gesamt, trefferzahl, sichtbarGesamt, verdeckt, runde;

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Inject] private IJSRuntime Js { get; set; } = default!;

    [Inject] private IServiceProvider Dienste { get; set; } = default!;

    /// <summary>Name für Vorleseprogramme, z. B. „Mitglieder am 21.12.2026“.</summary>
    [Parameter, EditorRequired] public string Bezeichnung { get; set; } = string.Empty;

    [Parameter, EditorRequired] public RenderFragment Spalten { get; set; } = default!;

    /// <summary>Alle Zeilen; Suche, Filter und Sortierung rechnet dann die Tabelle.</summary>
    [Parameter] public IReadOnlyList<TZeile>? Zeilen { get; set; }

    /// <summary>An Stelle von <see cref="Zeilen"/> bei Tabellen, die ohne Grenze wachsen: Der Dienst sucht, filtert, sortiert und zählt in der Datenbank.</summary>
    [Parameter] public Func<Tabellenabfrage, Task<Tabellenseite<TZeile>>>? Laden { get; set; }

    /// <summary>Mit <see cref="Laden"/>: Ändert sich dieser Wert, wird neu geladen.</summary>
    [Parameter] public object? Auffrischung { get; set; }

    /// <summary>Nötig für Auswahl und Baum.</summary>
    [Parameter] public Func<TZeile, Guid>? Schluessel { get; set; }

    /// <summary>Macht die Tabelle zum Baum: die übergeordnete Zeile, leer auf der obersten Ebene.</summary>
    [Parameter] public Func<TZeile, Guid?>? Ueber { get; set; }

    /// <summary>Im Baum: Unterebenen erst beim Aufklappen holen. Vor Suche, Filter und „Alle aufklappen“ holt die Tabelle den Rest.</summary>
    [Parameter] public Func<TZeile, Task<IReadOnlyList<TZeile>>>? UnterebenenLaden { get; set; }

    /// <summary>Mit <see cref="UnterebenenLaden"/>: ob es darunter etwas zu holen gibt.</summary>
    [Parameter] public Func<TZeile, bool>? HatUnterebenen { get; set; }

    /// <summary>Was sich mit den angehakten Zeilen tun lässt; ohne Aktionen gibt es keine Häkchen. Rechte und Grenzen prüft der Dienst je Zeile.</summary>
    [Parameter] public RenderFragment<Tabellenauswahl<TZeile>>? Aktionen { get; set; }

    /// <summary>Welche Zeilen schon angehakt sind, sobald neue <see cref="Zeilen"/> kommen, z. B. in der Vorschau eines Imports. Eine eigene Auswahl geht dabei verloren.</summary>
    [Parameter] public Func<TZeile, bool>? Vorauswahl { get; set; }

    /// <summary>Name der Datei beim Exportieren; leer = kein Export.</summary>
    /// <summary>Falsch bei Auswertungen mit festen Zeilen: keine Suche und keine Filter, nur Sortieren und Ausgabe.</summary>
    [Parameter] public bool Suchbar { get; set; } = true;

    [Parameter] public string? Ausgabename { get; set; }

    /// <summary>Vor dem Herunterladen, etwa um die Ausgabe personenbezogener Daten festzuhalten. Ein Fehler verhindert sie.</summary>
    [Parameter] public EventCallback<Ausgabeangaben> BeimAusgeben { get; set; }

    /// <summary>Hält Filter und Sortierung in der Adresse; je Seite eindeutig, z. B. „t“.</summary>
    [Parameter] public string? Kennung { get; set; }

    /// <summary>Eigene Felder der Seite neben den Filtern, die mehr sind als eine Auswahl aus Werten, z. B. ein Stichtag.</summary>
    [Parameter] public RenderFragment? Filterzusatz { get; set; }

    /// <summary>Text im leeren Suchfeld.</summary>
    [Parameter] public string? Platzhalter { get; set; }

    [Parameter] public string? Leer { get; set; }

    [Parameter] public Func<TZeile, string?>? Zeilenklasse { get; set; }

    /// <summary>Macht aus der Tabelle eine Liste von Panels: für wenige Einträge mit viel Inhalt. Die Spalten dienen dann nur zum Suchen, Filtern, Sortieren und Ausgeben.</summary>
    [Parameter] public RenderFragment<TZeile>? Panel { get; set; }

    /// <summary>Für Einträge mit Zeiten: die gefilterten Zeilen als <see cref="Kalender"/>. Suche und Filter gelten für beide Ansichten, die Wahl steht in der Adresse.</summary>
    [Parameter] public RenderFragment<IReadOnlyList<TZeile>>? Kalenderansicht { get; set; }

    /// <summary>Beginnt mit dem Kalender statt mit der Tabelle.</summary>
    [Parameter] public bool KalenderZuerst { get; set; }

    /// <summary>Summenzeile(n), <c>tr</c>.</summary>
    [Parameter] public RenderFragment? Fuss { get; set; }

    internal Spalte<TZeile>? Hauptspalte => spalten.FirstOrDefault(s => s.Haupt) ?? spalten.FirstOrDefault();

    private string Leertext => stand.Eingeschraenkt ? T["Darauf passt kein Eintrag."] : Leer ?? T["Noch keine Einträge."];

    private int Weitere => sichtbarGesamt - anzahl;

    private IReadOnlyList<TZeile> Vorhandene => nachgeladen.Count == 0 ? zeilen ?? [] : [.. zeilen ?? [], .. nachgeladen];

    public void Dispose()
    {
        Navigation.LocationChanged -= Verschoben;
        abfrage.Dispose();
    }

    internal void Aufnehmen(Spalte<TZeile> spalte)
    {
        spalten.Add(spalte);
        veraltet = true;
    }

    internal void Entfernen(Spalte<TZeile> spalte)
    {
        spalten.Remove(spalte);
        veraltet = true;
    }

    protected override void OnInitialized()
    {
        alsKalender = KalenderZuerst;
        if (Kennung is { Length: > 0 } k)
        {
            var adresse = QueryHelpers.ParseQuery(new Uri(Navigation.Uri).Query);
            stand = Tabellenstand.Lesen(k, adresse.SelectMany(q => q.Value.OfType<string>().Select(w => (q.Key, w))));
            alsKalender = adresse.TryGetValue($"{k}.{Tabellenstand.Ansicht}", out var ansicht) ? ansicht == "kalender" : KalenderZuerst;
            pfad = new Uri(Navigation.Uri).AbsolutePath;
            Navigation.LocationChanged += Verschoben;
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if ((Aktionen is not null || Ueber is not null) && Schluessel is null)
        {
            throw new InvalidOperationException("Auswahl und Baum brauchen einen Schlüssel.");
        }

        if (Laden is not null)
        {
            if (runde == 0 || !Equals(auffrischung, Auffrischung))
            {
                auffrischung = Auffrischung;
                await AbfragenAsync();
            }
        }
        else if (!ReferenceEquals(zeilen, Zeilen))
        {
            zeilen = Zeilen;
            nachgeladen.Clear();
            ebenenGeladen.Clear();
            zu.UnionWith(Ungeladen().Select(z => Schluessel!(z)));
            if (Vorauswahl is not null && Aktionen is not null)
            {
                gewaehlt.Clear();
                gewaehlt.UnionWith((Zeilen ?? []).Where(Vorauswahl).Select(Schluessel!));
            }

            veraltet = true;
            if (stand.Eingeschraenkt)
            {
                await AlleEbenenLadenAsync();
            }
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            bereit = true;
            StateHasChanged();
        }
    }

    // ---- Rechnen: erst beim Anzeigen, dann kennt die Tabelle ihre Spalten ----

    private void Rechnen()
    {
        if (veraltet)
        {
            veraltet = false;
            if (Laden is null)
            {
                alle = Vorhandene;
                treffer = Tabellensicht.Treffer(alle, spalten, stand);
                sichtbar = Ueber is null
                    ? Tabellensicht.Sortieren(treffer, spalten, stand.Sortierung).Select(z => new Sichtzeile<TZeile>(z, 0, true, false, false)).ToList()
                    : Tabellensicht.Baum(alle, spalten, stand, Schluessel!, Ueber, zu, UnterebenenLaden is null ? null : z => !ebenenGeladen.Contains(Schluessel!(z)) && HatUnterebenen?.Invoke(z) != false);
                (gesamt, trefferzahl, sichtbarGesamt) = (alle.Count, treffer.Count, sichtbar.Count);
                if (Schluessel is not null)
                {
                    gewaehlt.IntersectWith(alle.Select(Schluessel));   // was es nicht mehr gibt, ist auch nicht mehr angehakt
                }
            }

            werkzeuge = (Suchbar && (Laden is null ? gesamt : trefferzahl) >= Werkzeugschwelle) || stand.Eingeschraenkt || Filterzusatz is not null || Kalenderansicht is not null;
            filter = werkzeuge ? [.. spalten.Where(s => s.Wert is not null).Select(s => (s, Angebot(s))).Where(f => f.Item2.Count > 0)] : [];
        }

        // Häkchen ändern sich auch ohne neue Zeilen
        badges = [.. spalten.Where(s => !Sofort(s)).SelectMany(s => stand.Filter.GetValueOrDefault(s.Kurz)?.Select(w => (s, w)) ?? [])];
        if (Aktionen is not null)
        {
            var ids = treffer.Select(Schluessel!).ToHashSet();
            verdeckt = Laden is null ? gewaehlt.Count(g => !ids.Contains(g)) : 0;
            alleGewaehlt = trefferzahl > 0 && gewaehlt.Count >= trefferzahl && ids.IsSubsetOf(gewaehlt);
        }

        zuklappbar = Ueber is null ? [] : [.. alle.Select(Ueber).OfType<Guid>().Concat(Ungeladen().Select(z => Schluessel!(z)))];
    }

    private IReadOnlyList<Filterangebot> Angebot(Spalte<TZeile> s)
    {
        if (s.Werte is { } fest)
        {
            return [.. fest.Select(w => new Filterangebot(w, null))];
        }

        if (Laden is not null || s.Filterbar == false || (s.Filterbar is null && (s.Vertraulich || s == Hauptspalte)))
        {
            return [];
        }

        var werte = Tabellensicht.Angebote(alle, spalten, stand, s);
        return s.Filterbar == true || stand.Filter.ContainsKey(s.Kurz) || (werte.Count is > 1 and <= 40 && werte.Count < alle.Count * 0.7 && Gruppierbar(s)) ? werte : [];
    }

    /// <summary>Zahlen bekommen nur mit eigenem Filterwert einen Filter, z. B. Altersgruppen.</summary>
    private bool Gruppierbar(Spalte<TZeile> s) =>
        s.Filterwert is not null || alle.Select(s.Wert!).FirstOrDefault(w => w is not null) is string or IEnumerable<string> or bool or DateOnly or DateTime;

    /// <summary>Wenige Werte stehen gleich als Knöpfe da, viele hinter einer Schaltfläche.</summary>
    private bool Sofort(Spalte<TZeile> s) => filter.Where(f => f.Werte.Count <= 5).Take(1).Any(f => f.Spalte == s);

    // ---- Suchen, filtern, sortieren ----

    private Task SuchenAsync(string? text)
    {
        stand.Suche = text;
        return NeuAsync();
    }

    private Task FilternAsync(Spalte<TZeile> spalte, string wert)
    {
        stand.Umschalten(spalte.Kurz, wert);
        return NeuAsync(true);
    }

    private Task ZuruecksetzenAsync()
    {
        stand.Zuruecksetzen();
        return NeuAsync(true);
    }

    private Task SortierenAsync(Spalte<TZeile> spalte, bool dazu)
    {
        stand.SortierenNach(spalte.Kurz, dazu);
        return NeuAsync(true);
    }

    private Task PanelsortierungAsync(ChangeEventArgs e)
    {
        if (e.Value is string { Length: > 0 } s)
        {
            stand.SortierenNach(s.TrimStart('-'), false, s[0] == '-');
        }

        return NeuAsync(true);
    }

    private Task AnsichtAsync(bool kalender)
    {
        alsKalender = kalender;
        return NeuAsync(true);
    }

    private async Task NeuAsync(bool adresse = false)
    {
        anzahl = Schritt;
        veraltet = true;
        if (adresse && Kennung is { Length: > 0 })
        {
            await AdresseAsync();
        }

        if (Laden is not null)
        {
            await AbfragenAsync();
        }
        else if (stand.Eingeschraenkt)
        {
            await AlleEbenenLadenAsync();
        }
    }

    private ValueTask AdresseAsync()
    {
        var vertraulich = spalten.Where(s => s.Vertraulich).Select(s => s.Kurz).ToHashSet();
        IEnumerable<(string Name, string? Wert)> ansicht = Kalenderansicht is null || alsKalender == KalenderZuerst ? [] : [($"{Kennung}.{Tabellenstand.Ansicht}", alsKalender ? "kalender" : "tabelle")];
        return SkriptAsync("coreperfect.adresse", Kennung, stand.Adressteile(Kennung!, vertraulich).Concat(ansicht).Select(a => new[] { a.Name, a.Wert }).ToArray());
    }

    /// <summary>Ändert die Seite ihren Teil der Adresse, etwa den Stichtag, trägt die Tabelle ihren wieder ein.</summary>
    private void Verschoben(object? sender, LocationChangedEventArgs e)
    {
        if (new Uri(e.Location).AbsolutePath == pfad)
        {
            _ = InvokeAsync(async () => await AdresseAsync());
        }
    }

    private Task MehrAsync()
    {
        anzahl += Schritt;
        return Laden is null ? Task.CompletedTask : AbfragenAsync();
    }

    /// <summary>Eine Abfrage nach der anderen: Sie teilen sich meist eine Datenbankverbindung. Überholte entfallen.</summary>
    private async Task AbfragenAsync()
    {
        var meine = ++runde;
        laedt = true;
        await abfrage.WaitAsync();
        try
        {
            if (meine != runde)
            {
                return;
            }

            var seite = await Laden!(new(stand.Suche, stand.Filter, stand.Sortierung, 0, anzahl));
            alle = treffer = seite.Zeilen;
            sichtbar = [.. seite.Zeilen.Select(z => new Sichtzeile<TZeile>(z, 0, true, false, false))];
            (gesamt, trefferzahl, sichtbarGesamt, veraltet) = (seite.Gesamt, seite.Gesamt, seite.Gesamt, true);
        }
        finally
        {
            laedt = meine != runde && laedt;
            abfrage.Release();
        }
    }

    /// <summary>Alle Treffer oder genau die genannten Zeilen, nicht nur die angezeigten.</summary>
    private async Task<IReadOnlyList<TZeile>> AllesAsync(IReadOnlyCollection<Guid>? nur)
    {
        await abfrage.WaitAsync();
        try
        {
            var gefragt = nur is null ? stand : new Tabellenstand();
            return (await Laden!(new(gefragt.Suche, gefragt.Filter, stand.Sortierung, 0, int.MaxValue, nur))).Zeilen;
        }
        finally
        {
            abfrage.Release();
        }
    }

    // ---- Baum ----

    private IEnumerable<TZeile> Ungeladen() =>
        UnterebenenLaden is null ? [] : Vorhandene.Where(z => HatUnterebenen?.Invoke(z) != false && !ebenenGeladen.Contains(Schluessel!(z)));

    private async Task UmschaltenAsync(Sichtzeile<TZeile> z)
    {
        var id = Schluessel!(z.Zeile);
        veraltet = true;
        if (!zu.Remove(id))
        {
            zu.Add(id);
        }
        else if (UnterebenenLaden is not null && !ebenenGeladen.Contains(id))
        {
            await EbeneLadenAsync(z.Zeile);
        }
    }

    private async Task EbeneLadenAsync(TZeile z)
    {
        ebenenGeladen.Add(Schluessel!(z));
        var darunter = await UnterebenenLaden!(z);
        nachgeladen.AddRange(darunter);
        zu.UnionWith(Ungeladen().Select(u => Schluessel!(u)).Intersect(darunter.Select(Schluessel!)));
        veraltet = true;
    }

    private async Task AlleEbenenLadenAsync()
    {
        while (Ungeladen().ToList() is { Count: > 0 } offen)
        {
            foreach (var z in offen)
            {
                await EbeneLadenAsync(z);
            }
        }
    }

    private async Task AufklappenAsync()
    {
        await AlleEbenenLadenAsync();
        zu.Clear();
        veraltet = true;
    }

    private void Zuklappen()
    {
        zu.UnionWith(zuklappbar);
        veraltet = true;
    }

    // ---- Auswahl ----

    private async Task AnhakenAsync(TZeile z, bool an)
    {
        if (mitUnterebenen && Ueber is not null)
        {
            await AlleEbenenLadenAsync();
        }

        Setzen([Schluessel!(z)], an);
    }

    /// <summary>Alle Treffer, auch die noch nicht angezeigten.</summary>
    private async Task AlleAsync(ChangeEventArgs e)
    {
        if (Ueber is not null)
        {
            await AlleEbenenLadenAsync();
            Rechnen();
        }

        Setzen([.. (Laden is null ? treffer : await AllesAsync(null)).Select(Schluessel!)], e.Value is true);
    }

    private void Setzen(IReadOnlyCollection<Guid> ids, bool an)
    {
        var betroffen = mitUnterebenen && Ueber is not null ? Tabellensicht.MitUnterebenen(Vorhandene, Schluessel!, Ueber, ids) : ids;
        if (an)
        {
            gewaehlt.UnionWith(betroffen);
        }
        else
        {
            gewaehlt.ExceptWith(betroffen);
        }
    }

    private void AuswahlAufheben() => gewaehlt.Clear();

    private Tabellenauswahl<TZeile> Auswahl() => new([.. gewaehlt], [.. alle.Where(z => gewaehlt.Contains(Schluessel!(z)))], ids =>
    {
        gewaehlt.IntersectWith([.. ids]);
        _ = InvokeAsync(StateHasChanged);   // die Aktion lief auf der Seite
    }, id => alle.Where(z => Schluessel!(z) == id).Select(Zeilenname).FirstOrDefault() ?? "?");

    // ---- Ausgeben: die angehakten Zeilen, sonst alle Treffer ----

    private async Task AusgebenAsync(Excelausgabe? excel)
    {
        var aus = Laden is not null
            ? await AllesAsync(gewaehlt.Count > 0 ? [.. gewaehlt] : null)
            : Tabellensicht.Sortieren(gewaehlt.Count > 0 ? alle.Where(z => gewaehlt.Contains(Schluessel!(z))) : treffer, spalten, stand.Sortierung);
        var felder = spalten.Where(s => s.Wert is not null).ToList();
        List<string> kopf = [.. felder.Select(s => s.Titel)];
        List<IReadOnlyList<object?>> werte = [.. aus.Select(z => (IReadOnlyList<object?>)[.. felder.Select(s => s.Wert!(z) is var w and not IEnumerable<string> ? w : s.Anzeigetext(z))])];
        var titel = spalten.ToDictionary(s => s.Kurz, s => s.Titel);
        var auswahl = string.Join("; ", new[] { gewaehlt.Count > 0 ? $"{gewaehlt.Count} angehakt" : null, string.IsNullOrWhiteSpace(stand.Suche) ? null : $"Suche „{stand.Suche}“" }
            .Concat(stand.Filter.Select(f => $"{titel.GetValueOrDefault(f.Key, f.Key == "suche" ? "Suche" : f.Key)}: {string.Join(", ", f.Value)}")).OfType<string>());
        var angaben = new Ausgabeangaben(aus.Count, kopf, excel is null ? "CSV" : "Excel", Bezeichnung, auswahl.Length == 0 ? null : auswahl);
        if (Dienste.GetService(typeof(IAusgabeprotokoll)) is IAusgabeprotokoll protokoll)
        {
            await protokoll.FesthaltenAsync(angaben);
        }

        await BeimAusgeben.InvokeAsync(angaben);
        var datei = excel is null ? Tabellenausgabe.Csv(kopf, werte) : excel(Bezeichnung, kopf, werte);
        using var strom = new DotNetStreamReference(new MemoryStream(datei));
        await SkriptAsync("coreperfect.speichern", $"{Ausgabename}.{(excel is null ? "csv" : "xlsx")}",
            excel is null ? "text/csv" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", strom);
    }

    private async ValueTask SkriptAsync(string funktion, params object?[] werte)
    {
        try
        {
            await Js.InvokeVoidAsync(funktion, werte);
        }
        catch (JSDisconnectedException)
        {
            // Das Fenster ist schon zu
        }
    }

    // ---- Anzeige ----

    private object Id(TZeile z) => Schluessel is null ? z! : Schluessel(z);

    private string Name(string wert) => wert.Length == 0 ? T["ohne Angabe"] : wert;

    private string Zeilenname(TZeile z) => Hauptspalte?.Anzeigetext(z) ?? "";

    private string? Zeile(Sichtzeile<TZeile> z) => Klassen(z.Treffer ? null : "coreperfect-kontext",
        Schluessel is not null && gewaehlt.Contains(Schluessel(z.Zeile)) ? "coreperfect-angehakt" : null, Zeilenklasse?.Invoke(z.Zeile));

    private static string? Zellklasse(Spalte<TZeile> s) => Klassen(s.Zahl ? "coreperfect-zahl" : null, s.Breit ? "coreperfect-breit" : null, s.Klasse);

    private static string? Klassen(params string?[] klassen) => string.Join(' ', klassen.OfType<string>()) is { Length: > 0 } text ? text : null;

    private string? Richtung(Spalte<TZeile> s) => stand.Sortierung.FirstOrDefault(x => x.Spalte == s.Kurz) is not { } r ? null : r.Absteigend ? "descending" : "ascending";

    private string Pfeil(Spalte<TZeile> s)
    {
        var stelle = stand.Sortierung.Select(x => x.Spalte).ToList().IndexOf(s.Kurz);
        return stelle < 0 ? "" : (stand.Sortierung[stelle].Absteigend ? " ▼" : " ▲") + (stand.Sortierung.Count > 1 ? (stelle + 1).ToString(CultureInfo.InvariantCulture) : "");
    }
}
