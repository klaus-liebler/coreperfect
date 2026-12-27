using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace CorePerfect.Tabellen;

/// <summary>Wert für eine Zelle einer Vorlage. Texte bleiben Text, auch wenn sie wie eine Formel oder Zahl aussehen.</summary>
/// <param name="Spalte">Buchstaben, z. B. „AB“.</param>
public sealed record Vorlagenzelle(string Spalte, int Zeile, string? Text, int? Zahl = null);

/// <summary>
/// Füllt ein Blatt einer fremden Excel-Vorlage. Geändert werden nur die genannten Zellen: Blattschutz (auch mit Kennwort), Auswahllisten, Formate und alle übrigen Teile der Datei bleiben, wie sie sind. Deshalb
/// arbeitet diese Klasse auf dem XML der Datei; beim Öffnen und Speichern über eine Tabellenbibliothek ginge ein Teil davon verloren.
/// </summary>
public sealed class Excelvorlage
{
    private const string Texte = "xl/sharedStrings.xml";
    private static readonly XNamespace Bezug = "http://schemas.openxmlformats.org/package/2006/relationships";

    private readonly List<(string Name, DateTimeOffset Zeit, byte[] Inhalt)> teile;
    private readonly string blattteil;
    private readonly XNamespace ns;
    private readonly byte[] blattinhalt;
    private readonly List<string> texte;
    private readonly List<bool> offen;   // je Zellformat: nicht gesperrt
    private readonly Dictionary<int, XElement> zeilen;
    private readonly List<(int Von, int Bis, int Format)> spaltenformate;
    private readonly bool sonstVerborgen;

    private Excelvorlage(List<(string Name, DateTimeOffset Zeit, byte[] Inhalt)> teile, string blatt)
    {
        this.teile = teile;
        var mappe = Lesen(Teil("xl/workbook.xml"));
        ns = mappe.Root!.Name.Namespace;
        var eintrag = mappe.Descendants(ns + "sheet").FirstOrDefault(s => (string?)s.Attribute("name") == blatt) ?? throw new Tabellenfehler($"In der Datei fehlt das Blatt „{blatt}“.");
        var id = eintrag.Attributes().First(a => a.Name.LocalName == "id" && a.Name.Namespace != XNamespace.None).Value;
        var ziel = Lesen(Teil("xl/_rels/workbook.xml.rels")).Descendants(Bezug + "Relationship").First(r => (string?)r.Attribute("Id") == id).Attribute("Target")!.Value;
        blattteil = ziel.StartsWith('/') ? ziel[1..] : $"xl/{ziel}";
        blattinhalt = Teil(blattteil);
        texte = Lesen(Teil(Texte)).Root!.Elements(ns + "si").Select(Reintext).ToList();
        offen = Lesen(Teil("xl/styles.xml")).Descendants(ns + "cellXfs").Single().Elements(ns + "xf").Select(x => (string?)x.Element(ns + "protection")?.Attribute("locked") is "0" or "false").ToList();
        var seite = Lesen(blattinhalt).Root!;
        zeilen = seite.Element(ns + "sheetData")!.Elements(ns + "row").ToDictionary(r => (int)r.Attribute("r")!);
        spaltenformate = seite.Descendants(ns + "col").Select(c => ((int)c.Attribute("min")!, (int)c.Attribute("max")!, (int?)c.Attribute("style") ?? 0)).ToList();
        sonstVerborgen = Ja(seite.Element(ns + "sheetFormatPr")?.Attribute("zeroHeight"));
    }

    /// <summary>Öffnet das Blatt. Alles, was keine lesbare Arbeitsmappe ohne Makros mit diesem Blatt ist, wird als <see cref="Tabellenfehler"/> abgelehnt.</summary>
    public static Excelvorlage Oeffnen(byte[] inhalt, string blatt, Tabellengrenzen? grenzen = null)
    {
        ArgumentNullException.ThrowIfNull(inhalt);
        var g = grenzen ?? new Tabellengrenzen(EntpacktBytes: 30L * 1024 * 1024);
        if (inhalt.Length > g.Bytes)
        {
            throw new Tabellenfehler($"Die Datei ist zu groß (höchstens {g.Bytes / 1024 / 1024} MB).");
        }

        if (inhalt is not [0x50, 0x4B, ..])
        {
            throw new Tabellenfehler("Das ist keine Excel-Arbeitsmappe (.xlsx).");
        }

        try
        {
            return new(Entpacken(inhalt, g.EntpacktBytes), blatt);
        }
        catch (Exception f) when (f is not Tabellenfehler and not OutOfMemoryException)
        {
            throw new Tabellenfehler("Die Excel-Datei lässt sich nicht lesen.", f);
        }
    }

    /// <summary>Angezeigter Text einer Zelle, leer ohne Inhalt.</summary>
    public string Text(string spalte, int zeile)
    {
        var zelle = Zelle(spalte, zeile);
        return (string?)zelle?.Attribute("t") switch
        {
            null when zelle is null => "",
            "s" => texte.ElementAtOrDefault((int?)zelle.Element(ns + "v") ?? -1) ?? "",
            "inlineStr" => Reintext(zelle.Element(ns + "is")!),
            _ => (string?)zelle!.Element(ns + "v") ?? "",
        };
    }

    /// <summary>Die Zelle ist sichtbar und trotz Blattschutz zum Ausfüllen gedacht.</summary>
    public bool Ausfuellbar(string spalte, int zeile) =>
        !(zeilen.TryGetValue(zeile, out var r) ? Ja(r.Attribute("hidden")) : sonstVerborgen) && offen.ElementAtOrDefault(Format(spalte, r, Zelle(spalte, zeile)));

    /// <summary>Kopie der Vorlage mit den Werten; die Vorlage selbst bleibt unverändert.</summary>
    public byte[] Fuellen(IReadOnlyList<Vorlagenzelle> zellen)
    {
        ArgumentNullException.ThrowIfNull(zellen);
        if (zellen.FirstOrDefault(z => !Ausfuellbar(z.Spalte, z.Zeile)) is { } gesperrt)
        {
            throw new Tabellenfehler($"Die Zelle {gesperrt.Spalte}{gesperrt.Zeile} ist in der Vorlage gesperrt.");
        }

        var (seite, textteil) = (Lesen(blattinhalt), Lesen(Teil(Texte)));
        var daten = seite.Root!.Element(ns + "sheetData")!;
        var jeZeile = daten.Elements(ns + "row").ToDictionary(r => (int)r.Attribute("r")!);
        var neu = 0;
        foreach (var z in zellen)
        {
            if (!jeZeile.TryGetValue(z.Zeile, out var r))
            {
                r = new XElement(ns + "row", new XAttribute("r", z.Zeile));
                Einreihen(daten, r, x => (int)x.Attribute("r")! > z.Zeile);
                jeZeile[z.Zeile] = r;
            }

            var name = $"{z.Spalte}{z.Zeile}";
            var c = r.Elements(ns + "c").FirstOrDefault(x => (string?)x.Attribute("r") == name);
            if (c is null)
            {
                c = new XElement(ns + "c", new XAttribute("r", name), new XAttribute("s", Format(z.Spalte, r, null)));
                Einreihen(r, c, x => Nummer(Buchstaben((string)x.Attribute("r")!)) > Nummer(z.Spalte));
                r.Attribute("spans")?.Remove();   // nur ein Hinweis zur Beschleunigung, der nun nicht mehr stimmt
            }

            c.RemoveNodes();
            c.Attribute("t")?.Remove();
            if (z.Zahl is { } zahl)
            {
                c.Add(new XElement(ns + "v", zahl.ToString(CultureInfo.InvariantCulture)));
            }
            else if (z.Text is { Length: > 0 } text)
            {
                textteil.Root!.Add(new XElement(ns + "si", new XElement(ns + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), string.Concat(text.EnumerateRunes().Where(Erlaubt)))));
                c.SetAttributeValue("t", "s");
                c.Add(new XElement(ns + "v", texte.Count + neu++));
            }
        }

        foreach (var name in new[] { "count", "uniqueCount" })
        {
            if (textteil.Root!.Attribute(name) is { } a)
            {
                a.Value = ((int)a + neu).ToString(CultureInfo.InvariantCulture);
            }
        }

        using var strom = new MemoryStream();
        using (var zip = new ZipArchive(strom, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, zeit, inhalt) in teile)
            {
                var eintrag = zip.CreateEntry(name);
                eintrag.LastWriteTime = zeit;
                using var ziel = eintrag.Open();
                ziel.Write(name == blattteil ? Schreiben(seite) : name == Texte ? Schreiben(textteil) : inhalt);
            }
        }

        return strom.ToArray();
    }

    // ---- Datei ----

    /// <summary>Zählt beim Entpacken mit: Den Größenangaben in der Datei ist nicht zu trauen.</summary>
    private static List<(string, DateTimeOffset, byte[])> Entpacken(byte[] inhalt, long hoechstens)
    {
        using var zip = new ZipArchive(new MemoryStream(inhalt, false), ZipArchiveMode.Read);
        if (zip.Entries.Count > 1000 || zip.Entries.Sum(e => e.Length) > hoechstens)
        {
            throw new Tabellenfehler("Die Datei ist entpackt zu groß.");
        }

        if (zip.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)))
        {
            throw new Tabellenfehler("Die Datei enthält Makros und wird deshalb nicht angenommen.");
        }

        var liste = new List<(string, DateTimeOffset, byte[])>();
        var puffer = new byte[81_920];
        var gesamt = 0L;
        foreach (var e in zip.Entries)
        {
            using var quelle = e.Open();
            using var ziel = new MemoryStream();
            for (var n = quelle.Read(puffer); n > 0; n = quelle.Read(puffer))
            {
                if ((gesamt += n) > hoechstens)
                {
                    throw new Tabellenfehler("Die Datei ist entpackt zu groß.");
                }

                ziel.Write(puffer, 0, n);
            }

            liste.Add((e.FullName, e.LastWriteTime, ziel.ToArray()));
        }

        return liste;
    }

    private byte[] Teil(string name) => teile.FirstOrDefault(t => t.Name == name).Inhalt ?? throw new Tabellenfehler("Das ist keine vollständige Excel-Arbeitsmappe (.xlsx).");

    private static XDocument Lesen(byte[] inhalt)
    {
        using var leser = XmlReader.Create(new MemoryStream(inhalt, false), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(leser, LoadOptions.PreserveWhitespace);
    }

    private static byte[] Schreiben(XDocument dokument)
    {
        using var strom = new MemoryStream();
        using (var schreiber = XmlWriter.Create(strom, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false }))
        {
            dokument.Save(schreiber);
        }

        return strom.ToArray();
    }

    // ---- Blatt ----

    private XElement? Zelle(string spalte, int zeile) => zeilen.GetValueOrDefault(zeile)?.Elements(ns + "c").FirstOrDefault(c => (string?)c.Attribute("r") == $"{spalte}{zeile}");

    /// <summary>Format der Zelle, sonst das der Zeile, sonst das der Spalte.</summary>
    private int Format(string spalte, XElement? zeile, XElement? zelle)
    {
        var nr = Nummer(spalte);
        return zelle is not null ? (int?)zelle.Attribute("s") ?? 0
            : Ja(zeile?.Attribute("customFormat")) ? (int?)zeile!.Attribute("s") ?? 0
            : spaltenformate.FirstOrDefault(s => s.Von <= nr && nr <= s.Bis).Format;
    }

    private string Reintext(XElement e) => string.Concat(e.Descendants(ns + "t").Where(t => t.Parent!.Name != ns + "rPh").Select(t => t.Value));

    private static void Einreihen(XElement eltern, XElement neu, Func<XElement, bool> danach)
    {
        if (eltern.Elements(neu.Name).FirstOrDefault(danach) is { } naechstes)
        {
            naechstes.AddBeforeSelf(neu);
        }
        else
        {
            eltern.Add(neu);
        }
    }

    private static bool Ja(XAttribute? a) => (string?)a is "1" or "true";

    private static bool Erlaubt(Rune r) => r.Value is 0x9 or 0xA or 0xD or (>= 0x20 and not 0xFFFE and not 0xFFFF);

    private static string Buchstaben(string zelle) => zelle.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');

    private static int Nummer(string spalte) => spalte.Aggregate(0, (n, c) => (n * 26) + c - 'A' + 1);
}
