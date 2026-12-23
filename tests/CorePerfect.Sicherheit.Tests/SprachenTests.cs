using System.Globalization;

using CorePerfect.Sprache;
using CorePerfect.Sprache.Werkzeug;

namespace CorePerfect.Sicherheit.Tests;

/// <summary>Sprachpakete des Bausteins „Anmeldung“ (WK-701, WK-705).</summary>
public sealed class SprachenTests
{
    private static string Wurzel()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "CorePerfect.slnx")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new InvalidOperationException("CorePerfect.slnx nicht gefunden.");
    }

    [Fact]
    public void Anmeldetexte_sind_in_allen_Sprachen_uebersetzt()
    {
        var befunde = Pruefung.Projekt(Path.Combine(Wurzel(), "src", "CorePerfect.Sicherheit"), ["en", "es", "ar", "uk"]);
        befunde.Where(b => b.Fehler).Select(b => b.ToString()).ShouldBeEmpty();
    }

    [Fact]
    public void Eingebettete_Sprachpakete_werden_geladen()
    {
        var pakete = Sprachpakete.AusAssemblies(typeof(AnmeldeOptionen).Assembly);
        pakete.Sprachen.ShouldBe(["ar", "en", "es", "uk"]);
        foreach (var s in pakete.Sprachen)
        {
            pakete.Stand(s).Uebersetzt.ShouldBe(pakete.Stand(s).Gesamt);
        }

        var texte = new Texte(pakete);
        var (formate, oberflaeche) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            Kultur.Setzen(Sprachen.Ukrainisch);
            texte["Anmelden"].ShouldBe("Увійти");
        }
        finally
        {
            CultureInfo.CurrentCulture = formate;
            CultureInfo.CurrentUICulture = oberflaeche;
        }
    }
}
