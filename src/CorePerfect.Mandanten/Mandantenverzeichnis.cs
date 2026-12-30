using System.Data.Common;
using System.Text;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace CorePerfect.Mandanten;

/// <summary>
/// Liest die Mandantendateien, stellt je Mandant die Konfiguration zusammen und prüft, dass sich keine zwei etwas teilen. Eine fehlerhafte Datei
/// betrifft nur ihren Mandanten. Gelesen wird einmal beim Start.
/// </summary>
public sealed partial class Mandantenverzeichnis
{
    public const string Ordnerschluessel = "Mandanten:Ordner";

    private const string Eigenabschnitt = "Mandant";
    private const int LaengsterDatenbankname = 63;   // PostgreSQL kürzt längere Namen stillschweigend, zwei Mandanten könnten sich treffen
    private static readonly string[] ImmerGemeinsam = ["Mandanten", "Kestrel", "Logging", "urls", "http_ports", "https_ports"];

    private Mandantenverzeichnis(IReadOnlyList<Mandant> mandanten, IReadOnlyList<string> nichtUebernommen, IReadOnlyList<string> abgeschaltet)
    {
        Mandanten = mandanten;
        NichtUebernommen = nichtUebernommen;
        Abgeschaltet = abgeschaltet;
    }

    /// <summary>Alle eingeschalteten Mandanten, auch die fehlerhaften.</summary>
    public IReadOnlyList<Mandant> Mandanten { get; }

    /// <summary>Namen gemeinsamer Einstellungen, die kein Mandant bekommt.</summary>
    public IReadOnlyList<string> NichtUebernommen { get; }

    public IReadOnlyList<string> Abgeschaltet { get; }

    /// <summary>Ob diese Installation mehrere Mandanten führt. Ohne <c>Mandanten:Ordner</c> läuft die Anwendung wie eh und je mit einem.</summary>
    public static bool Eingerichtet(IConfiguration konfiguration)
    {
        ArgumentNullException.ThrowIfNull(konfiguration);
        return !string.IsNullOrWhiteSpace(konfiguration[Ordnerschluessel]);
    }

    /// <param name="stammordner">Ordner der Anwendung; relative Pfade gelten von hier.</param>
    public static Mandantenverzeichnis Laden(IConfiguration gemeinsam, string stammordner, Mandantenvorgaben vorgaben)
    {
        ArgumentNullException.ThrowIfNull(gemeinsam);
        ArgumentNullException.ThrowIfNull(vorgaben);
        var ordner = Path.GetFullPath(Path.Combine(stammordner, gemeinsam[Ordnerschluessel]!.Trim()));
        if (!Directory.Exists(ordner))
        {
            throw new InvalidOperationException($"{Ordnerschluessel}: Den Ordner {ordner} gibt es nicht.");
        }

        var (mandanten, abgeschaltet) = (new List<Mandant>(), new List<string>());
        foreach (var datei in Directory.EnumerateFiles(ordner).Where(d => Path.GetExtension(d) == ".json").Order(StringComparer.Ordinal))
        {
            var mandant = new Mandant(Path.GetFileNameWithoutExtension(datei));
            if (Lesen(mandant, datei, stammordner, gemeinsam, vorgaben))
            {
                mandanten.Add(mandant);
            }
            else
            {
                abgeschaltet.Add(mandant.Kennung);
            }
        }

        Vergleichen(mandanten, "dieselbe Datenbank", m => Datenbank(m, vorgaben));
        Vergleichen(mandanten, "denselben Datenordner", m => vorgaben.Ordner.Keys.Concat(vorgaben.EigeneDateien)
            .Select(k => m.Konfiguration.GetValueOrDefault(k)).Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => Voll(stammordner, p!)));
        Vergleichen(mandanten, "dieselbe Adresse", m => m.Adressen.Select(a => a.Host + a.Pfad));
        return new(mandanten, NichtVererbt(gemeinsam, vorgaben), abgeschaltet);
    }

    [GeneratedRegex("^[a-z][a-z0-9-]{1,30}$", RegexOptions.CultureInvariant)]
    private static partial Regex Kennungsmuster();

    /// <returns><c>false</c>, wenn der Mandant abgeschaltet ist.</returns>
    private static bool Lesen(Mandant mandant, string datei, string stammordner, IConfiguration gemeinsam, Mandantenvorgaben vorgaben)
    {
        if (!Kennungsmuster().IsMatch(mandant.Kennung))
        {
            mandant.Beanstanden("Der Dateiname taugt nicht als Kennung: 2 bis 31 Zeichen aus a–z, 0–9 und Bindestrich, vorn ein Buchstabe.");
            return true;
        }

        IConfigurationRoot eigene;
        try
        {
            using var inhalt = File.OpenRead(datei);
            eigene = new ConfigurationBuilder().AddJsonStream(inhalt).Build();
        }
        catch (Exception e) when (e is FormatException or InvalidDataException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            // Ohne Text der Ausnahme: Er kann eine Zeile der Datei enthalten
            mandant.Beanstanden(e is IOException or UnauthorizedAccessException ? "Die Datei lässt sich nicht lesen (Rechte prüfen)." : "Die Datei ist kein gültiges JSON.");
            return true;
        }

        var werte = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, wert) in gemeinsam.AsEnumerable().Where(e => e.Value is not null && Trifft(vorgaben.Gemeinsam, e.Key)))
        {
            werte[name] = wert;
        }

        foreach (var (name, wert) in eigene.AsEnumerable().Where(e => e.Value is not null))
        {
            if (Trifft(ImmerGemeinsam, name) || Trifft(vorgaben.NurGemeinsam, name))
            {
                mandant.Beanstanden($"{name} gilt für alle Mandanten und gehört in die gemeinsame Konfiguration.");
            }

            werte[name] = wert;
        }

        mandant.Konfiguration = werte;
        switch (eigene[$"{Eigenabschnitt}:Aktiv"])
        {
            case null: break;
            case { } aktiv when bool.TryParse(aktiv, out var an):
                if (!an)
                {
                    return false;
                }

                break;
            default:
                mandant.Beanstanden($"{Eigenabschnitt}:Aktiv muss true oder false sein.");
                break;
        }

        werte[Mandant.Kennungsschluessel] = mandant.Kennung;
        AdresseAbleiten(mandant, werte, eigene, gemeinsam, vorgaben);
        VerbindungAbleiten(mandant, werte, eigene, gemeinsam, vorgaben);
        foreach (var (name, vorgabe) in vorgaben.Ordner)
        {
            werte[name] = Voll(stammordner, Belegt(eigene[name]) ?? Path.Combine(Belegt(gemeinsam[name]) ?? vorgabe, mandant.Kennung));
        }

        return true;
    }

    private static void AdresseAbleiten(Mandant mandant, Dictionary<string, string?> werte, IConfiguration eigene, IConfiguration gemeinsam, Mandantenvorgaben vorgaben)
    {
        var name = vorgaben.OeffentlicheAdresse;
        var adresse = Belegt(eigene[name]) ?? (Belegt(gemeinsam[name]) is { } basis ? $"{basis.TrimEnd('/')}/v/{mandant.Kennung}" : null);
        if (!Uri.TryCreate(adresse, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) || uri.Query.Length + uri.Fragment.Length > 0)
        {
            mandant.Beanstanden($"{name} fehlt oder ist keine vollständige Adresse (https://…).");
            return;
        }

        var pfad = "/" + (Belegt(eigene["PathBase"]) ?? Uri.UnescapeDataString(uri.AbsolutePath)).Trim('/');
        werte[name] = adresse;
        werte["PathBase"] = pfad = pfad == "/" ? "" : pfad;
        var weitere = eigene.GetSection($"{Eigenabschnitt}:Hostnamen");
        var hosts = weitere.GetChildren().Select(h => h.Value).Append(weitere.Value).Select(Belegt).OfType<string>().ToList();
        if (hosts.Exists(h => Uri.CheckHostName(h) is UriHostNameType.Unknown))
        {
            mandant.Beanstanden($"{Eigenabschnitt}:Hostnamen enthält einen ungültigen Namen (nur Hostnamen, ohne https:// und Port).");
            hosts.Clear();
        }

        mandant.Adressen = [.. hosts.Select(h => new UriBuilder("http", h).Uri.IdnHost).Prepend(uri.IdnHost).Select(h => new Mandantenadresse(Hostname(h), pfad)).Distinct()];
    }

    /// <summary>Hostname zum Vergleichen: klein, ohne Klammern einer IPv6-Adresse und ohne Punkt am Ende.</summary>
    internal static string Hostname(string host) => host.Trim('[', ']').TrimEnd('.').ToLowerInvariant();

    /// <summary>Hostname aus dem rohen Host-Kopf, ohne Port.</summary>
    internal static string HostnameAusKopf(string? kopf) => string.IsNullOrEmpty(kopf) ? "" : Hostname(new HostString(kopf).Host);

    private static void VerbindungAbleiten(Mandant mandant, Dictionary<string, string?> werte, IConfiguration eigene, IConfiguration gemeinsam, Mandantenvorgaben vorgaben)
    {
        var name = $"ConnectionStrings:{vorgaben.Verbindung}";
        try
        {
            if (Belegt(eigene[name]) is not null)
            {
                _ = new DbConnectionStringBuilder { ConnectionString = werte[name] };
                return;
            }

            if (Belegt(gemeinsam[name]) is not { } vorlage)
            {
                mandant.Beanstanden($"{name} fehlt, sowohl gemeinsam als auch in der Datei des Mandanten.");
                return;
            }

            var verbindung = new DbConnectionStringBuilder { ConnectionString = vorlage };
            var datenbank = Belegt(eigene[$"{Eigenabschnitt}:Datenbank"]) ?? (Teil(verbindung, "Database", "DB") is { } stamm ? $"{stamm}_{mandant.Kennung}" : null);
            if (datenbank is null)
            {
                mandant.Beanstanden($"{name} nennt keine Datenbank, aus der sich der Name ableiten ließe.");
                return;
            }

            Ersetzen(verbindung, "Database", datenbank, "DB");
            Ersetzen(verbindung, "Maximum Pool Size", (gemeinsam.GetValue<int?>("Mandanten:Poolgroesse") ?? 20).ToString(System.Globalization.CultureInfo.InvariantCulture), "MaxPoolSize");
            werte[name] = verbindung.ConnectionString;
            if (Encoding.UTF8.GetByteCount(datenbank) > LaengsterDatenbankname)
            {
                mandant.Beanstanden($"Der Name der Datenbank hätte mehr als {LaengsterDatenbankname} Zeichen. Bitte {Eigenabschnitt}:Datenbank setzen.");
            }
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            mandant.Beanstanden($"{name} oder Mandanten:Poolgroesse ist unlesbar.");
        }
    }

    private static string? Teil(DbConnectionStringBuilder verbindung, params ReadOnlySpan<string> namen)
    {
        foreach (var n in namen)
        {
            if (verbindung.TryGetValue(n, out var wert) && Belegt(wert.ToString()) is { } w)
            {
                return w;
            }
        }

        return null;
    }

    private static void Ersetzen(DbConnectionStringBuilder verbindung, string name, string wert, string anderer)
    {
        verbindung.Remove(anderer);
        verbindung[name] = wert;
    }

    /// <summary>Server, Port und Name. Alle Schreibweisen für „dieser Rechner“ zählen als derselbe Server.</summary>
    private static IEnumerable<string> Datenbank(Mandant mandant, Mandantenvorgaben vorgaben)
    {
        if (mandant.Konfiguration.GetValueOrDefault($"ConnectionStrings:{vorgaben.Verbindung}") is not { Length: > 0 } text)
        {
            return [];
        }

        DbConnectionStringBuilder v;
        try
        {
            v = new() { ConnectionString = text };
        }
        catch (ArgumentException)
        {
            return [];   // schon beanstandet
        }

        var host = Hostname(Teil(v, "Host", "Server") ?? "localhost");
        return [$"{(host is "localhost" or "::1" || host.StartsWith("127.", StringComparison.Ordinal) ? "localhost" : host)}|{Teil(v, "Port") ?? "5432"}|{Teil(v, "Database", "DB") ?? Teil(v, "Username", "User Id", "UserId")}"];
    }

    /// <summary>Beanstandet alle Beteiligten, nicht nur den zweiten: Wem die Daten gehören, lässt sich hier nicht entscheiden.</summary>
    private static void Vergleichen(List<Mandant> mandanten, string was, Func<Mandant, IEnumerable<string>> merkmale)
    {
        foreach (var gruppe in mandanten.SelectMany(m => merkmale(m).Distinct(StringComparer.OrdinalIgnoreCase).Select(w => (Wert: w, Mandant: m)))
            .GroupBy(x => x.Wert, x => x.Mandant, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            foreach (var m in gruppe)
            {
                m.Beanstanden($"Nutzt {was} wie {string.Join(", ", gruppe.Where(a => a != m).Select(a => a.Kennung))}.");
            }
        }
    }

    private static List<string> NichtVererbt(IConfiguration gemeinsam, Mandantenvorgaben vorgaben)
    {
        // Namen ohne Abschnitt sind fast immer Umgebungsvariablen des Betriebssystems und keine Einstellungen
        string[] bekannt = [.. ImmerGemeinsam, .. vorgaben.Gemeinsam, .. vorgaben.NurGemeinsam, .. vorgaben.Ordner.Keys, vorgaben.OeffentlicheAdresse, $"ConnectionStrings:{vorgaben.Verbindung}"];
        return [.. gemeinsam.AsEnumerable().Where(e => e.Value is not null && e.Key.Contains(':', StringComparison.Ordinal) && !Trifft(bekannt, e.Key))
            .Select(e => e.Key).Order(StringComparer.OrdinalIgnoreCase)];
    }

    private static bool Trifft(IEnumerable<string> abschnitte, string name) => abschnitte.Any(a =>
        name.StartsWith(a, StringComparison.OrdinalIgnoreCase) && (name.Length == a.Length || name[a.Length] == ':'));

    private static string? Belegt(string? wert) => string.IsNullOrWhiteSpace(wert) ? null : wert.Trim();

    private static string Voll(string stammordner, string pfad) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(stammordner, pfad)));
}
