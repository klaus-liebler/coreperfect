using System.Text;
using CorePerfect.Oberflaeche.Components;

namespace CorePerfect.Oberflaeche.Tests;

public class TabellensichtTests
{
    private sealed record Zeile(Guid Id, string Name, int? Alter, string[] Gruppen, Guid? Ueber = null);

    private sealed class Feld(string kennung, Func<Zeile, object?> wert, bool haupt = false) : ITabellenspalte<Zeile>
    {
        public string Kennung => kennung;

        public string Titel => kennung;

        public bool Haupt => haupt;

        public object? Wert(Zeile zeile) => wert(zeile);

        public string Text(Zeile zeile) => wert(zeile) is IEnumerable<string> m ? string.Join(", ", m) : wert(zeile)?.ToString() ?? "";

        public IReadOnlyList<string> Filterwerte(Zeile zeile) => wert(zeile) switch { null => [], string s => [s], IEnumerable<string> m => [.. m], var w => [w.ToString()!] };
    }

    private static readonly Guid[] Id = [.. Enumerable.Range(0, 6).Select(_ => Guid.NewGuid())];

    private static readonly ITabellenspalte<Zeile>[] Spalten = [new Feld("name", z => z.Name, true), new Feld("alter", z => z.Alter), new Feld("gruppen", z => z.Gruppen)];

    private static readonly Zeile[] Personen =
    [
        new(Id[0], "Meyer, Jonas", 9, ["Fußball", "F10-Jugend"]), new(Id[1], "Ott, Anna", 41, ["Tennis"]), new(Id[2], "Adam, Kai", null, []),
        new(Id[3], "Maier, Ben", 9, ["Fußball", "F9-Jugend"]),
    ];

    private static string[] Namen(IEnumerable<Zeile> zeilen) => [.. zeilen.Select(z => z.Name.Split(',')[0])];

    [Fact]
    public void Filter_innerhalb_einer_Spalte_oder_zwischen_Spalten_und()
    {
        var stand = new Tabellenstand();
        stand.Umschalten("gruppen", "Tennis");
        stand.Umschalten("gruppen", "Fußball");
        Namen(Tabellensicht.Treffer(Personen, Spalten, stand)).ShouldBe(["Meyer", "Ott", "Maier"]);
        stand.Umschalten("alter", "9");
        Namen(Tabellensicht.Treffer(Personen, Spalten, stand)).ShouldBe(["Meyer", "Maier"]);
        Tabellensicht.Angebote(Personen, Spalten, stand, Spalten[2]).ShouldBe([new("F9-Jugend", 1), new("F10-Jugend", 1), new("Fußball", 2), new("Tennis", 0), new("", 0)]);

        stand.Zuruecksetzen();
        stand.Umschalten("gruppen", "");   // ohne Angabe
        Namen(Tabellensicht.Treffer(Personen, Spalten, stand)).ShouldBe(["Adam"]);
    }

    [Fact]
    public void Suche_verzeiht_Tippfehler_im_Namen_und_findet_Nummern_genau()
    {
        Namen(Tabellensicht.Treffer(Personen, Spalten, new() { Suche = "meier" })).ShouldBe(["Meyer", "Maier"]);
        Namen(Tabellensicht.Treffer(Personen, Spalten, new() { Suche = "41" })).ShouldBe(["Ott"]);
    }

    [Fact]
    public void Sortieren_mehrstufig_mit_Leerem_immer_unten()
    {
        var stand = new Tabellenstand();
        stand.SortierenNach("alter", false);
        stand.SortierenNach("name", true);
        Namen(Tabellensicht.Sortieren(Personen, Spalten, stand.Sortierung)).ShouldBe(["Maier", "Meyer", "Ott", "Adam"]);
        stand.SortierenNach("alter", true);
        stand.Sortierung.ShouldBe([new("alter", true), new("name")]);
        Namen(Tabellensicht.Sortieren(Personen, Spalten, stand.Sortierung)).ShouldBe(["Ott", "Maier", "Meyer", "Adam"]);
        stand.SortierenNach("alter", true);
        stand.Sortierung.ShouldBe([new("name")]);
        stand.SortierenNach("alter", false);
        stand.Sortierung.ShouldBe([new("alter")]);
        Namen(Tabellensicht.Sortieren(Personen, Spalten, [new("gibtsnicht")])).ShouldBe(["Meyer", "Ott", "Adam", "Maier"]);
    }

    [Fact]
    public void Adresse_haelt_Filter_und_Sortierung_ohne_Suchtext_und_Vertrauliches()
    {
        var stand = new Tabellenstand { Suche = "Meyer" };
        stand.Umschalten("gruppen", "Fußball");
        stand.Umschalten("gruppen", "");
        stand.Umschalten("name", "Ott, Anna");
        stand.SortierenNach("alter", false);
        stand.SortierenNach("alter", false);
        var teile = stand.Adressteile("t", new HashSet<string> { "name" }).ToList();
        teile.ShouldBe([("t.gruppen", "-"), ("t.gruppen", "Fußball"), ("t.sortierung", "-alter")]);

        var gelesen = Tabellenstand.Lesen("t", [.. teile.Select(t => (t.Name, t.Wert!)), ("einheit", "x")]);
        gelesen.Suche.ShouldBeNull();
        gelesen.Filter.Keys.ShouldBe(["gruppen"]);
        gelesen.Gewaehlt("gruppen", "").ShouldBeTrue();
        gelesen.Sortierung.ShouldBe([new("alter", true)]);
    }

    // 0 Verein; 1 Fußball mit 2 Jugend, darunter 3 E-Jugend; 4 Tennis; 5 hängt an etwas Fremdem
    private static readonly Zeile[] Baum =
    [
        new(Id[0], "Verein", null, []), new(Id[4], "Tennis", null, [], Id[0]), new(Id[1], "Fußball", null, [], Id[0]), new(Id[2], "Jugend", null, [], Id[1]),
        new(Id[3], "E-Jugend", 9, [], Id[2]), new(Id[5], "Gast", null, [], Guid.NewGuid()),
    ];

    private static IReadOnlyList<Sichtzeile<Zeile>> Sicht(Tabellenstand stand, params int[] zu) => Tabellensicht.Baum(Baum, Spalten, stand, z => z.Id, z => z.Ueber, zu.Select(i => Id[i]).ToHashSet());

    [Fact]
    public void Baum_sortiert_je_Ebene_und_klappt_zu()
    {
        Namen(Sicht(new()).Select(z => z.Zeile)).ShouldBe(["Verein", "Tennis", "Fußball", "Jugend", "E-Jugend", "Gast"]);
        var stand = new Tabellenstand();
        stand.SortierenNach("name", false);
        var sicht = Sicht(stand, 2);
        Namen(sicht.Select(z => z.Zeile)).ShouldBe(["Gast", "Verein", "Fußball", "Jugend", "Tennis"]);
        sicht.Select(z => z.Tiefe).ShouldBe([0, 0, 1, 2, 1]);
        sicht[3].ShouldSatisfyAllConditions(z => z.HatUnterebenen.ShouldBeTrue(), z => z.Offen.ShouldBeFalse());
    }

    [Fact]
    public void Baumlinien_laufen_nur_weiter_solange_unter_derselben_Oberebene_etwas_folgt()
    {
        var sicht = Sicht(new());   // Verein, Tennis, Fußball, Jugend, E-Jugend, Gast
        sicht.Select(z => string.Concat(z.Linien.Select(l => l ? '|' : '.'))).ShouldBe(["", "|", ".", "..", "...", ""]);
        var stand = new Tabellenstand();
        stand.SortierenNach("name", false);
        Sicht(stand).Select(z => string.Concat(z.Linien.Select(l => l ? '|' : '.'))).ShouldBe(["", "", "|", "|.", "|..", "."]);
    }

    [Fact]
    public void Treffer_im_Baum_zeigen_ihre_Vorfahren_auch_wenn_die_zugeklappt_sind()
    {
        var stand = new Tabellenstand();
        stand.Umschalten("alter", "9");
        var sicht = Sicht(stand, 0, 1);
        Namen(sicht.Select(z => z.Zeile)).ShouldBe(["Verein", "Fußball", "Jugend", "E-Jugend"]);
        sicht.Select(z => z.Treffer).ShouldBe([false, false, false, true]);
        Tabellensicht.MitUnterebenen(Baum, z => z.Id, z => z.Ueber, [Id[1]]).ShouldBe([Id[1], Id[2], Id[3]], ignoreOrder: true);
    }

    [Fact]
    public void Csv_laesst_Texte_nie_zu_Formeln_werden()
    {
        var csv = Encoding.UTF8.GetString(Tabellenausgabe.Csv(["Name", "Betrag", "Tag"], [["=1+1", -12.5m, new DateOnly(2026, 12, 21)], ["a;\"b\"", null, true]]).AsSpan(3));
        csv.ShouldBe("Name;Betrag;Tag\r\n'=1+1;-12,5;21.12.2026\r\n\"a;\"\"b\"\"\";;Ja\r\n");
    }
}
