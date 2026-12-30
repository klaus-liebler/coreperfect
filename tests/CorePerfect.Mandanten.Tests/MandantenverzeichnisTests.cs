using System.Data.Common;

using Microsoft.Extensions.Configuration;

namespace CorePerfect.Mandanten.Tests;

public sealed class MandantenverzeichnisTests
{
    [Fact]
    public void Ohne_Ordner_gibt_es_keinen_Mandantenbetrieb()
    {
        Mandantenverzeichnis.Eingerichtet(new ConfigurationBuilder().Build()).ShouldBeFalse();
        Mandantenverzeichnis.Eingerichtet(new ConfigurationBuilder().AddInMemoryCollection([new("Mandanten:Ordner", " ")]).Build()).ShouldBeFalse();
        using var t = new Testordner();
        t.Gemeinsam["Mandanten:Ordner"] = "gibt-es-nicht";
        Should.Throw<InvalidOperationException>(t.Laden).Message.ShouldContain("gibt-es-nicht");
    }

    [Fact]
    public void Leitet_Adresse_Datenbank_und_Ordner_aus_der_Kennung_ab()
    {
        using var t = new Testordner(("musik.json", "{}"));
        var m = t.Laden().Mandanten.ShouldHaveSingleItem();
        m.Fehler.ShouldBeEmpty();
        m.Adressen.ShouldBe([new("verein.example.org", "/app/v/musik")]);
        m.Konfiguration["PathBase"].ShouldBe("/app/v/musik");
        m.Konfiguration["Anwendung:Adresse"].ShouldBe("https://verein.example.org/app/v/musik");
        m.Konfiguration[Mandant.Kennungsschluessel].ShouldBe("musik");
        var v = new DbConnectionStringBuilder { ConnectionString = m.Konfiguration["ConnectionStrings:Haupt"] };
        (v["Database"], v["Maximum Pool Size"], v["Password"], v.ContainsKey("MaxPoolSize")).ShouldBe(("app_musik", "20", "geheim", false));
        m.Konfiguration["Speicher:Schluessel"].ShouldBe(Path.Combine(t.Stamm, "data", "schluessel", "musik"));
        m.Konfiguration["Speicher:Medien"].ShouldBe(Path.Combine(t.Stamm, "data", "medien", "musik"));
    }

    [Fact]
    public void Jede_Ableitung_laesst_sich_ueberschreiben()
    {
        using var t = new Testordner(
            ("sport.json", """{ "Anwendung": { "Adresse": "https://Sport.example.org/" }, "Mandant": { "Hostnamen": ["www.sport.example.org", "bücher.example.org"], "Datenbank": "alt" }, "Speicher": { "Medien": "eigene" } }"""),
            ("theater.json", """{ "ConnectionStrings": { "Haupt": "Host=db2;Database=theater" }, "Mandant": { "Hostnamen": "buehne.example.org" } }"""));
        var (sport, theater) = (t.Laden().Mandanten[0], t.Laden().Mandanten[1]);
        sport.Adressen.ShouldBe([new("sport.example.org", ""), new("www.sport.example.org", ""), new("xn--bcher-kva.example.org", "")]);
        sport.Konfiguration["ConnectionStrings:Haupt"]!.ShouldContain("Database=alt", Case.Insensitive);
        sport.Konfiguration["Speicher:Medien"].ShouldBe(Path.Combine(t.Stamm, "eigene"));
        theater.Konfiguration["ConnectionStrings:Haupt"].ShouldBe("Host=db2;Database=theater");
        theater.Adressen.ShouldContain(new Mandantenadresse("buehne.example.org", "/app/v/theater"));
    }

    [Fact]
    public void Uebernimmt_nur_ausdruecklich_Gemeinsames_und_nennt_den_Rest_ohne_Werte()
    {
        using var t = new Testordner(("a1.json", """{ "Mail": { "Smtp": { "Host": "eigener" } } }"""));
        t.Gemeinsam["Mail:Smtp:Host"] = "mail";
        t.Gemeinsam["Mail:Smtp:Port"] = "25";
        t.Gemeinsam["Mail:SmtpGeheim"] = "fast-gleich";
        t.Gemeinsam["Zahlung:Schluessel"] = "streng-geheim";
        t.Gemeinsam["PATH"] = "vom Betriebssystem";
        var verzeichnis = t.Laden();
        var k = verzeichnis.Mandanten[0].Konfiguration;
        (k["Mail:Smtp:Host"], k["Mail:Smtp:Port"]).ShouldBe(("eigener", "25"));
        k.Values.ShouldNotContain("streng-geheim");
        k.Values.ShouldNotContain("fast-gleich");
        k.Values.ShouldNotContain("vom Betriebssystem");
        verzeichnis.NichtUebernommen.ShouldBe(["Mail:SmtpGeheim", "Zahlung:Schluessel"]);
    }

    [Theory]
    [InlineData("""{ "ConnectionStrings": { "Haupt": "Server=localhost;Port=5444;DB=app_b1" } }""", "dieselbe Datenbank")]
    [InlineData("""{ "Mandant": { "Datenbank": "APP_B1" } }""", "dieselbe Datenbank")]
    [InlineData("""{ "Speicher": { "Medien": "data/schluessel/b1/" } }""", "denselben Datenordner")]
    [InlineData("""{ "Anwendung": { "Adresse": "https://verein.example.org:444/APP/v/b1/" } }""", "dieselbe Adresse")]
    public void Zwei_Mandanten_mit_demselben_Ort_starten_beide_nicht(string a, string grund)
    {
        using var t = new Testordner(("a1.json", a), ("b1.json", "{}"), ("c1.json", "{}"));
        var m = t.Laden().Mandanten;
        m[0].Fehler.ShouldHaveSingleItem().ShouldBe($"Nutzt {grund} wie b1.");
        m[1].Fehler.ShouldHaveSingleItem().ShouldBe($"Nutzt {grund} wie a1.");
        m[2].Startbar.ShouldBeTrue();
    }

    [Fact]
    public void Gemeinsame_Schluesseldatei_faellt_auf()
    {
        const string Inhalt = """{ "Feldschutz": { "Datei": "x.json" } }""";
        using var t = new Testordner(("a1.json", Inhalt), ("b1.json", Inhalt));
        t.Laden().Mandanten.ShouldAllBe(m => !m.Startbar);
    }

    [Theory]
    [InlineData("a1.json", "{ kaputt geheim123", "JSON")]
    [InlineData("a1.json", """{ "Sprachen": { "Angebot": "en" } }""", "Sprachen:Angebot")]
    [InlineData("a1.json", """{ "Logging": { "LogLevel": { "Default": "Debug" } } }""", "Logging")]
    [InlineData("a1.json", """{ "Mandant": { "Aktiv": "vielleicht" } }""", "Aktiv")]
    [InlineData("a1.json", """{ "Anwendung": { "Adresse": "verein.example.org" } }""", "Anwendung:Adresse")]
    [InlineData("a1.json", """{ "Mandant": { "Hostnamen": ["https://x.example.org"] } }""", "Hostnamen")]
    [InlineData("a1.json", """{ "Mandant": { "Datenbank": "ein-viel-zu-langer-datenbankname-den-postgresql-stillschweigend-kuerzen-wuerde" } }""", "63")]
    [InlineData("Gross.json", "{}", "Kennung")]
    [InlineData("a.json", "{}", "Kennung")]
    public void Eine_fehlerhafte_Datei_betrifft_nur_ihren_Mandanten(string datei, string inhalt, string grund)
    {
        using var t = new Testordner((datei, inhalt), ("z1.json", "{}"));
        var m = t.Laden().Mandanten;
        var fehler = m.Single(x => x.Kennung != "z1").Fehler.ShouldHaveSingleItem();
        fehler.ShouldContain(grund);
        fehler.ShouldNotContain("geheim123");
        m.Single(x => x.Kennung == "z1").Startbar.ShouldBeTrue();
    }

    [Fact]
    public void Abgeschaltete_und_fremde_Dateien_zaehlen_nicht()
    {
        using var t = new Testordner(("a1.json", """{ "Mandant": { "Aktiv": false } }"""), ("b1.json.beispiel", "{}"), ("c1.json~", "{}"));
        var v = t.Laden();
        v.Mandanten.ShouldBeEmpty();
        v.Abgeschaltet.ShouldBe(["a1"]);
    }
}
