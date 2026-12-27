using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace CorePerfect.Kataloge;

/// <summary>Liest gedruckte Noten und Texte aus MARC-21-XML, wie es Bibliotheken über SRU liefern. Tonaufnahmen und Dateien fallen weg.</summary>
public static partial class Marcleser
{
    private static readonly XNamespace Marc = "http://www.loc.gov/MARC21/slim";

    [GeneratedRegex(@"(?:1[4-9]|20)\d\d")]
    private static partial Regex Jahreszahl();

    [GeneratedRegex(@"\s+(?::|\().*$|^(?:No|Nr|Best\.-Nr)\.?\s+")]
    private static partial Regex Beiwerk();

    /// <exception cref="KatalogException">Kein lesbares XML oder eine Fehlermeldung des Katalogs.</exception>
    public static IReadOnlyList<Katalogtreffer> Lesen(Stream antwort, Katalogbestand bestand)
    {
        ArgumentNullException.ThrowIfNull(antwort);
        XDocument dokument;
        try
        {
            using var leser = XmlReader.Create(antwort, new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 20_000_000 });
            dokument = XDocument.Load(leser);
        }
        catch (XmlException e)
        {
            throw new KatalogException("Die Antwort des Katalogs ist nicht lesbar.", e);
        }

        if (dokument.Descendants().Any(e => e.Name.LocalName == "diagnostic"))
        {
            throw new KatalogException("Der Katalog lehnt die Anfrage ab.");
        }

        return dokument.Descendants(Marc + "record").Where(r => Gedruckt(r, bestand)).Select(Treffer).OfType<Katalogtreffer>().ToList();
    }

    private static bool Gedruckt(XElement satz, Katalogbestand bestand)
    {
        var art = satz.Element(Marc + "leader")?.Value is { Length: > 6 } l ? l[6] : ' ';
        var traeger = Felder(satz, "338").Select(f => Teil(f, "b")).OfType<string>().ToList();
        return (bestand == Katalogbestand.Noten ? art is 'c' or 'd' : art is 'a' or 't') && (traeger.Count == 0 || traeger.Contains("nc"));   // nc = Band, Blätter
    }

    private static Katalogtreffer? Treffer(XElement satz)
    {
        var titel = Felder(satz, "245").FirstOrDefault();
        if (satz.Elements(Marc + "controlfield").FirstOrDefault(f => (string?)f.Attribute("tag") == "001")?.Value.Trim() is not { Length: > 0 } kennung || titel is null || Teil(titel, "a") is not { } name)
        {
            return null;
        }

        // Der Copyrightvermerk (Zweitindikator 4) nennt keinen Verlag
        var verlag = Felder(satz, "264").Concat(Felder(satz, "260")).OrderBy(f => (string?)f.Attribute("ind2") == "1" ? 0 : 1).ToList();
        return new(kennung, name, Teil(titel, "b"), Teil(titel, "c"), Felder(satz, "100").Concat(Felder(satz, "700")).Select(Person).OfType<Katalogperson>().Distinct().ToList(),
            verlag.Select(f => Teil(f, "b")).FirstOrDefault(v => v is not null)?.Trim('[', ']', ' '),
            Felder(satz, "028").Select(f => Teil(f, "a")).OfType<string>().Select(n => Beiwerk().Replace(n, "").Trim()).FirstOrDefault(n => n.Length > 0),
            verlag.Select(f => Jahreszahl().Match(Teil(f, "c") ?? "")).FirstOrDefault(m => m.Success) is { } jahr ? int.Parse(jahr.Value, System.Globalization.CultureInfo.InvariantCulture) : null,
            Felder(satz, "024").Where(f => (string?)f.Attribute("ind1") == "2").Concat(Felder(satz, "020")).Select(f => Teil(f, "a")).FirstOrDefault(n => n is not null),
            Teil(Felder(satz, "300").FirstOrDefault(), "a"), Felder(satz, "500").Select(f => Teil(f, "a")).OfType<string>().ToList());
    }

    private static Katalogperson? Person(XElement feld)
    {
        if (Teil(feld, "a") is not { } name)
        {
            return null;
        }

        var rolle = Unterfelder(feld, "4").Select(r => r switch
        {
            "cmp" => Katalogrolle.Komposition,
            "arr" => Katalogrolle.Bearbeitung,
            "aut" or "lbt" or "lyr" => Katalogrolle.Text,
            "trl" => Katalogrolle.Uebersetzung,
            "chr" => Katalogrolle.Choreografie,
            _ => Katalogrolle.Sonstiges,
        }).DefaultIfEmpty(Katalogrolle.Sonstiges).Min();
        var teile = name.Split(',', 2, StringSplitOptions.TrimEntries);
        return new(teile[0], teile.Length > 1 && teile[1].TrimEnd(',').Length > 0 ? teile[1].TrimEnd(',') : null, rolle);
    }

    private static IEnumerable<XElement> Felder(XElement satz, string nummer) => satz.Elements(Marc + "datafield").Where(f => (string?)f.Attribute("tag") == nummer);

    private static IEnumerable<string> Unterfelder(XElement feld, string code) =>
        feld.Elements(Marc + "subfield").Where(u => (string?)u.Attribute("code") == code).Select(u => Sauber(u.Value)).Where(t => t.Length > 0);

    private static string? Teil(XElement? feld, string code) => feld is null ? null : Unterfelder(feld, code).FirstOrDefault();

    /// <summary>Ohne Steuerzeichen (sie klammern Artikel beim Sortieren aus) und mit zusammengesetzten Umlauten.</summary>
    private static string Sauber(string text) => string.Concat(text.Where(c => !char.IsControl(c))).Normalize(NormalizationForm.FormC).Trim();
}
