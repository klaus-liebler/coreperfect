using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace CorePerfect.Ablage;

/// <summary>
/// Lesbarer Text einer geprüften Datei, damit die Suche auch Inhalte findet: Word, Excel, PowerPoint, OpenDocument, MusicXML (Titel und Text), Text, CSV und Kalender. PDF liest die
/// Anwendung mit ihrer eigenen PDF-Bibliothek. Kaputte Dateien und Archive, die sich beim Entpacken aufblähen, liefern nichts, statt das Ablegen zu verhindern.
/// </summary>
public static partial class Dateitext
{
    /// <summary>Mehr Text hält die Suche nicht vor.</summary>
    public const int HoechstensZeichen = 200_000;

    /// <summary>So viel entpackt eine Datei höchstens.</summary>
    private const long HoechstensEntpackt = 60L * 1024 * 1024;

    /// <param name="pdf">Liest PDF; leer = PDF nicht durchsuchbar.</param>
    /// <returns>Text mit einfachen Leerzeichen, <c>null</c> = nichts Lesbares.</returns>
    public static string? Lesen(Ablageinhalt datei, Func<byte[], string?>? pdf = null)
    {
        ArgumentNullException.ThrowIfNull(datei);
        try
        {
            return Bereinigt(Path.GetExtension(datei.Name).ToLowerInvariant() switch
            {
                ".pdf" => pdf?.Invoke(datei.Inhalt),
                ".txt" or ".md" or ".csv" or ".ics" => Entschluesselt(datei.Inhalt),
                ".docx" => Archiv(datei.Inhalt, n => n.StartsWith("word/", StringComparison.Ordinal) && !n.Contains("/theme/", StringComparison.Ordinal) && !n.EndsWith("styles.xml", StringComparison.Ordinal) && !n.EndsWith("ettings.xml", StringComparison.Ordinal)),
                ".xlsx" => Archiv(datei.Inhalt, n => n == "xl/sharedStrings.xml" || n.StartsWith("xl/comments", StringComparison.Ordinal)) + " " + Archiv(datei.Inhalt, n => n.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal), "t"),
                ".pptx" => Archiv(datei.Inhalt, n => n.StartsWith("ppt/slides/slide", StringComparison.Ordinal) || n.StartsWith("ppt/notesSlides/", StringComparison.Ordinal)),
                ".odt" or ".ods" or ".odp" => Archiv(datei.Inhalt, n => n == "content.xml"),
                ".mxl" => Archiv(datei.Inhalt, n => !n.StartsWith("META-INF/", StringComparison.Ordinal), "work-title", "movement-title", "creator", "credit-words", "part-name", "text"),
                _ => null,
            });
        }
        catch (Exception e) when (e is InvalidDataException or XmlException or IOException or NotSupportedException or ArgumentException or DecoderFallbackException)
        {
            return null;
        }
    }

    /// <summary>Kurzer Ausschnitt um das erste gefundene Wort; <c>null</c>, wenn keins vorkommt.</summary>
    public static string? Ausschnitt(string? text, IReadOnlyCollection<string> woerter, int umfeld = 60)
    {
        ArgumentNullException.ThrowIfNull(woerter);
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var stelle = woerter.Select(w => text.IndexOf(w, StringComparison.OrdinalIgnoreCase)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
        if (stelle < 0)
        {
            return null;
        }

        var (von, bis) = (Math.Max(0, stelle - umfeld), Math.Min(text.Length, stelle + umfeld * 2));
        von = von == 0 ? 0 : Math.Max(0, text.IndexOf(' ', von) is >= 0 and var a && a < stelle ? a + 1 : von);
        bis = bis == text.Length ? bis : text.LastIndexOf(' ', bis) is var e && e > stelle ? e : bis;
        return $"{(von > 0 ? "… " : "")}{text[von..bis]}{(bis < text.Length ? " …" : "")}";
    }

    private static string? Bereinigt(string? text)
    {
        var t = Leerraum().Replace(new string([.. (text ?? "").Select(c => char.IsControl(c) || c == '\uFFFE' || char.IsSurrogate(c) ? ' ' : c)]), " ").Trim();
        return t.Length == 0 ? null : t.Length > HoechstensZeichen ? t[..HoechstensZeichen] : t;
    }

    private static string Entschluesselt(byte[] inhalt)
    {
        try
        {
            return new UTF8Encoding(false, true).GetString(inhalt);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(inhalt);   // ältere Listen aus Windows
        }
    }

    /// <param name="nur">Nur der Text in diesen Elementen; leer = alles.</param>
    private static string Archiv(byte[] inhalt, Func<string, bool> teile, params string[] nur)
    {
        using var zip = new ZipArchive(new MemoryStream(inhalt, false), ZipArchiveMode.Read);
        var text = new StringBuilder();
        var rest = HoechstensEntpackt;
        foreach (var teil in zip.Entries.Where(e => teile(e.FullName) && Path.GetExtension(e.FullName) is ".xml" or ".musicxml"))
        {
            using var quelle = new Begrenzt(teil.Open(), rest);
            using var xml = XmlReader.Create(quelle, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, IgnoreComments = true, IgnoreProcessingInstructions = true });
            var in_ = nur.Length == 0 ? 1 : 0;
            while (text.Length < HoechstensZeichen * 2 && xml.Read())
            {
                switch (xml.NodeType)
                {
                    case XmlNodeType.Element when !xml.IsEmptyElement && nur.Contains(xml.LocalName):
                        in_++;
                        break;
                    case XmlNodeType.Element when xml.LocalName is "br" or "tab" or "s" or "line-break":
                        text.Append(' ');
                        break;
                    case XmlNodeType.EndElement:
                        in_ -= nur.Contains(xml.LocalName) ? 1 : 0;
                        // Nur nach Absatz, Zelle oder Eintrag trennen: Ein Wort kann auf mehrere Textstücke verteilt sein
                        text.Append(xml.LocalName is "p" or "si" or "h" or "table-cell" || nur.Length > 0 ? " " : "");
                        break;
                    case XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.CDATA when in_ > 0:
                        text.Append(xml.Value);
                        break;
                }
            }

            rest -= quelle.Gelesen;
        }

        return text.ToString();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Leerraum();

    /// <summary>Bricht ab, wenn ein Archiv beim Entpacken zu groß wird.</summary>
    private sealed class Begrenzt(Stream innen, long hoechstens) : Stream
    {
        public long Gelesen { get; private set; }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => Gelesen; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var n = innen.Read(buffer, offset, count);
            Gelesen += n;
            return Gelesen > hoechstens ? throw new InvalidDataException("Das Archiv ist entpackt zu groß.") : n;
        }

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                innen.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
