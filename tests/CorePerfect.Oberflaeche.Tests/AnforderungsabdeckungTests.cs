using System.Text.RegularExpressions;

using CorePerfect.Oberflaeche.Anforderungen;

namespace CorePerfect.Oberflaeche.Tests;

public sealed partial class AnforderungsabdeckungTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("coreperfect-anforderungen").FullName;

    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    [Fact]
    public void Kataloge_haben_jede_Nummer_nur_einmal()
    {
        var nummern = Anforderungsabdeckung.Nummern(Wurzel());

        nummern.ShouldBeUnique();
        nummern.ShouldContain("WK-101");
        nummern.ShouldContain("WK-709");
        nummern.ShouldContain("WK-801");
        nummern.ShouldContain("WK-1610");
    }

    [Fact]
    public void Verweise_in_den_Anforderungen_zeigen_auf_vorhandene_Nummern()
    {
        var nummern = Anforderungsabdeckung.Nummern(Wurzel()).ToHashSet(StringComparer.Ordinal);
        var verweise = Directory.GetFiles(Path.Combine(Wurzel(), "docs", "anforderungen"), "*.md")
            .SelectMany(d => Verweis().Matches(File.ReadAllText(d)).Select(m => m.Value));

        verweise.Where(v => !nummern.Contains(v)).Distinct().ShouldBeEmpty();
    }

    [Fact]
    public void Vollstaendiger_Stand_hat_keine_Befunde()
    {
        var coreperfect = Katalog("WK-801", "WK-802", "WK-1001");
        var stand = Datei("stand.md", "| Nr. | Stand | Umsetzung |", "|---|---|---|", "| WK-801 | ✅ | |", "| WK-802 | ⚠️ | Grund fehlt noch |", "| WK-1001 | entfällt | keine Listen |");

        Anforderungsabdeckung.Befunde(coreperfect, stand).ShouldBeEmpty();
    }

    [Fact]
    public void Luecken_Doppelte_Unbekannte_und_Unbegruendetes_werden_gemeldet()
    {
        var coreperfect = Katalog("WK-801", "WK-802", "WK-803", "WK-804");
        var stand = Datei("stand.md", "| WK-802 | ❌ | |", "| WK-803 | bald | kommt |", "| WK-804 | ✅ | |", "| WK-804 | ✅ | |", "| WK-899 | ✅ | |");

        Anforderungsabdeckung.Befunde(coreperfect, stand).ShouldBe(
        [
            "WK-801: kein Stand",
            "WK-899: in coreperfect unbekannt oder entfallen",
            "WK-804: mehrfach genannt",
            "WK-802: Begründung fehlt",
            "WK-803: Stand „bald“ ist weder ✅, ⚠️, ❌ noch „entfällt“",
        ]);
    }

    private string Katalog(params string[] nummern)
    {
        Datei("docs/sicherheit-und-betrieb/anforderungen.md", "| WK-101 | entfallen |");
        Datei("docs/mehrsprachigkeit/konzept.md", "ohne Tabelle");
        Datei("docs/anforderungen/anwendungen.md", [.. nummern.Select(n => $"| {n} | A | Text | – |")]);
        return _ordner;
    }

    private string Datei(string name, params string[] zeilen)
    {
        var pfad = Path.Combine(_ordner, name);
        Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
        File.WriteAllLines(pfad, zeilen);
        return pfad;
    }

    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "CorePerfect.slnx")))
        {
            ordner = ordner.Parent;
        }

        return ordner?.FullName ?? throw new InvalidOperationException("Wurzel von coreperfect nicht gefunden.");
    }

    [GeneratedRegex(@"WK-\d{3,4}\b")]
    private static partial Regex Verweis();
}
