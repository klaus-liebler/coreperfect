using Microsoft.Extensions.Configuration;

namespace CorePerfect.Mandanten.Tests;

/// <summary>Stammordner mit Mandantendateien für einen Test.</summary>
internal sealed class Testordner : IDisposable
{
    public static readonly Mandantenvorgaben Vorgaben = new()
    {
        Verbindung = "Haupt",
        OeffentlicheAdresse = "Anwendung:Adresse",
        Gemeinsam = ["Mail:Smtp", "Proxy"],
        NurGemeinsam = ["Sprachen"],
        Ordner = new Dictionary<string, string> { ["Speicher:Schluessel"] = "data/schluessel", ["Speicher:Medien"] = "data/medien" },
        EigeneDateien = ["Feldschutz:Datei"],
    };

    public Testordner(params (string Datei, string Inhalt)[] dateien)
    {
        Directory.CreateDirectory(Path.Combine(Stamm, "mandanten"));
        foreach (var (datei, inhalt) in dateien)
        {
            File.WriteAllText(Path.Combine(Stamm, "mandanten", datei), inhalt);
        }
    }

    public string Stamm { get; } = Directory.CreateTempSubdirectory("mandanten").FullName;

    public Dictionary<string, string?> Gemeinsam { get; } = new()
    {
        ["Mandanten:Ordner"] = "mandanten",
        ["Anwendung:Adresse"] = "https://verein.example.org/app",
        ["ConnectionStrings:Haupt"] = "Host=127.0.0.1;Port=5444;Database=app;Username=app;Password=geheim;MaxPoolSize=100",
    };

    public Mandantenverzeichnis Laden() => Mandantenverzeichnis.Laden(new ConfigurationBuilder().AddInMemoryCollection(Gemeinsam).Build(), Stamm, Vorgaben);

    public void Dispose() => Directory.Delete(Stamm, recursive: true);
}
