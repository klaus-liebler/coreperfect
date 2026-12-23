using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace CorePerfect.Auswertung;

/// <summary>
/// Entwurf durch eine KI (WK-1508): Sie bekommt den Katalog und liefert eine Beschreibung als JSON. Daten der Einrichtung stehen in beidem nicht;
/// geprüft und gerechnet wird hier.
/// </summary>
public static class KiEntwurf
{
    private static readonly JsonSerializerOptions Lesbar = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Aufgabe samt Katalog zum Einfügen in eine KI; die Frage schreibt die Person selbst darunter.</summary>
    public static string Aufgabe(Auswertungskatalog katalog, DateOnly heute)
    {
        ArgumentNullException.ThrowIfNull(katalog);
        var benutzt = katalog.Kennzahlen.SelectMany(k => k.Dimensionen).ToHashSet();
        var inhalt = JsonSerializer.Serialize(new
        {
            kennzahlen = katalog.Kennzahlen.Select(k => new { schluessel = k.Schluessel, name = k.Name, einheit = k.Einheit, dimensionen = k.Dimensionen, stichtag = k.Stichtag }),
            dimensionen = katalog.Dimensionen.Where(d => benutzt.Contains(d.Schluessel))
                .Select(d => new { schluessel = d.Schluessel, name = d.Name, filterwerte = d.WerteVertraulich ? null : d.Werte }),
            zeitraeume = Enum.GetNames<Zeitraumart>(),
            darstellungen = Enum.GetNames<Darstellung>(),
        }, Lesbar);
        var beispiel = JsonSerializer.Serialize(new
        {
            kennzahl = katalog.Kennzahlen.Count > 0 ? katalog.Kennzahlen[0].Schluessel : "…",
            dimensionen = katalog.Kennzahlen.Count > 0 ? katalog.Kennzahlen[0].Dimensionen.Take(1) : [],
            filter = new Dictionary<string, string[]>(),
            zeitraum = nameof(Zeitraumart.Fest),
            von = $"{heute.Year}-01-01",
            bis = $"{heute.Year}-12-31",
            darstellung = nameof(Darstellung.Balken),
        }, Lesbar);
        return $"""
            Beschreibe eine Auswertung als JSON. Verwende nur Schlüssel aus dem Katalog. Antworte nur mit dem JSON.
            Heute ist der {heute.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}. „von“ und „bis“ stehen nur beim Zeitraum „Fest“.
            Höchstens {Auswertungsbeschreibung.HoechstensDimensionen} Dimensionen. Filtern geht nur nach genannten Filterwerten. „Linie“ braucht „monat“ oder „jahr“.

            Katalog:
            {inhalt}

            Aufbau der Antwort:
            {beispiel}

            Frage:
            """ + " ";
    }

    /// <summary>Liest die Antwort, auch wenn Text oder ein Codeblock darum steht. Ob der Inhalt zum Katalog passt, sagt <see cref="Auswertungsbeschreibung.Pruefen"/>.</summary>
    public static Auswertungsbeschreibung? Lesen(string? antwort)
    {
        var (anfang, ende) = (antwort?.IndexOf('{', StringComparison.Ordinal) ?? -1, antwort?.LastIndexOf('}') ?? -1);
        if (anfang < 0 || ende < anfang)
        {
            return null;
        }

        try
        {
            using var dokument = JsonDocument.Parse(antwort!.AsMemory(anfang, ende - anfang + 1));
            var w = dokument.RootElement;
            string? Text(string name) => w.TryGetProperty(name, out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
            DateOnly? Tag(string name) => DateOnly.TryParseExact(Text(name), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;
            var filter = w.TryGetProperty("filter", out var f) && f.ValueKind == JsonValueKind.Object
                ? f.EnumerateObject().ToDictionary(p => p.Name, p => Texte(p.Value)) : [];
            if (Text("kennzahl") is not { } kennzahl || !Aufzaehlung(Text("zeitraum"), Zeitraumart.Fest, out var art) || !Aufzaehlung(Text("darstellung"), Darstellung.Tabelle, out var darstellung))
            {
                return null;
            }

            return new(kennzahl, w.TryGetProperty("dimensionen", out var d) ? Texte(d) : [], filter,
                art == Zeitraumart.Fest ? new(art, Tag("von"), Tag("bis")) : new(art), darstellung);
        }
        catch (Exception e) when (e is JsonException or ArgumentException)
        {
            return null;   // kein JSON oder doppelte Namen
        }
    }

    private static IReadOnlyList<string> Texte(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Array => [.. e.EnumerateArray().Select(x => x.ToString())],
        JsonValueKind.String => [e.GetString()!],
        _ => [],
    };

    private static bool Aufzaehlung<T>(string? text, T sonst, out T wert) where T : struct, Enum
    {
        wert = sonst;
        return text is null || (Enum.TryParse(text, true, out wert) && Enum.IsDefined(wert));
    }
}
