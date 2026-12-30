using CorePerfect.Ablauf;
using CorePerfect.Ressourcen;

namespace CorePerfect.Ablage;

/// <summary>Geprüfte Datei: Art nach Endung und Inhalt, Fotos ohne Aufnahmeort und Gerät.</summary>
public sealed record Ablageinhalt(string Name, string Medientyp, byte[] Inhalt);

/// <summary>Was in die Ablage darf und wie es heißen darf. Ausführbares, Makros und SVG bleiben draußen, weil andere die Datei öffnen.</summary>
public static class Ablageregeln
{
    public const int HoechstensBytes = 20 * 1024 * 1024;

    /// <summary>So viele Dateien auf einmal.</summary>
    public const int HoechstensDateien = 20;

    public const int HoechstlaengeName = 120;

    /// <summary>So tief dürfen Ordner liegen, den obersten mitgezählt.</summary>
    public const int HoechstensEbenen = 6;

    /// <summary>So lange lässt sich Gelöschtes zurückholen; danach entfernt es die Anwendung endgültig.</summary>
    public const int PapierkorbTage = 30;

    /// <summary>So lange gilt ein Link nach außen höchstens, und so lange als Vorschlag.</summary>
    public const int FreigabeHoechstensTage = 90, FreigabeVorschlagTage = 14;

    /// <summary>Wirft, wenn die neuen Dateien nicht mehr in die Ablage passen.</summary>
    public static void PasstHinein(Ablagespeicher speicher, long neu)
    {
        ArgumentNullException.ThrowIfNull(speicher);
        if (speicher.Belegt + neu > speicher.Grenze)
        {
            throw new FachlicherFehler("ABLAGE_VOLL", $"Die Ablage ist voll: {Groesse(speicher.Belegt)} von {Groesse(speicher.Grenze)} sind belegt. Bitte Altes löschen; Platz gibt es, sobald der Papierkorb nach {PapierkorbTage} Tagen leer ist.");
        }
    }

    /// <summary>Wirft, wenn der letzte Tag eines Links nicht zwischen heute und <see cref="FreigabeHoechstensTage"/> liegt.</summary>
    public static void FreigabePruefen(DateOnly bis, DateOnly heute)
    {
        if (bis < heute || bis > heute.AddDays(FreigabeHoechstensTage))
        {
            throw new FachlicherFehler("FRIST_UNGUELTIG", $"Ein Link nach außen gilt höchstens {FreigabeHoechstensTage} Tage.");
        }
    }

    private enum Kopf { Pdf, Bild, Zip, Text, Ton }

    private static readonly Dictionary<string, (string Typ, Kopf Kopf)> Arten = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = ("application/pdf", Kopf.Pdf),
        [".jpg"] = ("image/jpeg", Kopf.Bild), [".jpeg"] = ("image/jpeg", Kopf.Bild), [".png"] = ("image/png", Kopf.Bild), [".gif"] = ("image/gif", Kopf.Bild), [".webp"] = ("image/webp", Kopf.Bild),
        [".docx"] = ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", Kopf.Zip),
        [".xlsx"] = ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Kopf.Zip),
        [".pptx"] = ("application/vnd.openxmlformats-officedocument.presentationml.presentation", Kopf.Zip),
        [".odt"] = ("application/vnd.oasis.opendocument.text", Kopf.Zip), [".ods"] = ("application/vnd.oasis.opendocument.spreadsheet", Kopf.Zip), [".odp"] = ("application/vnd.oasis.opendocument.presentation", Kopf.Zip),
        [".mxl"] = ("application/vnd.recordare.musicxml", Kopf.Zip),
        [".txt"] = ("text/plain", Kopf.Text), [".md"] = ("text/markdown", Kopf.Text), [".csv"] = ("text/csv", Kopf.Text), [".ics"] = ("text/calendar", Kopf.Text),
        [".mp3"] = ("audio/mpeg", Kopf.Ton),
    };

    /// <summary>Für das Auswahlfeld im Browser.</summary>
    public static string Endungen { get; } = string.Join(",", Arten.Keys);

    /// <summary>PDF und Bilder zeigt der Browser an, alles andere wird heruntergeladen.</summary>
    public static bool ImBrowser(string medientyp) => medientyp is "application/pdf" or "image/jpeg" or "image/png" or "image/gif" or "image/webp";

    /// <summary>Prüft und bereinigt; wirft einen <see cref="FachlicherFehler"/>, der die Datei nennt und sagt, was geht.</summary>
    public static Ablageinhalt Pruefen(Ablagedatei datei)
    {
        ArgumentNullException.ThrowIfNull(datei);
        var name = Name(datei.Name);
        if (datei.Inhalt.Length == 0)
        {
            throw new FachlicherFehler("DATEI_LEER", $"„{name}“ ist leer.");
        }

        if (datei.Inhalt.Length > HoechstensBytes)
        {
            throw new FachlicherFehler("DATEI_ZU_GROSS", $"„{name}“ ist größer als {HoechstensBytes / 1024 / 1024} MB.");
        }

        if (!Arten.TryGetValue(Path.GetExtension(name), out var art))
        {
            throw new FachlicherFehler("DATEIART", $"„{name}“: Diese Dateiart geht nicht. Möglich sind PDF, Bilder, Word, Excel, PowerPoint und OpenDocument (ohne Makros), Text, Kalender, MP3 und MusicXML.");
        }

        var i = datei.Inhalt;
        var inhalt = art.Kopf switch
        {
            Kopf.Pdf => i.AsSpan().StartsWith("%PDF-"u8) ? i : null,
            Kopf.Bild => Fotos.Erkennen(i)?.Typ == art.Typ ? Fotos.BildBereinigen(i) : null,
            Kopf.Zip => i.AsSpan().StartsWith("PK\u0003\u0004"u8) ? i : null,
            Kopf.Text => i.AsSpan().Contains((byte)0) ? null : i,
            _ => i.AsSpan().StartsWith("ID3"u8) || i is [0xFF, >= 0xE0, ..] ? i : null,
        };
        return new(name, art.Typ, inhalt ?? throw new FachlicherFehler("DATEI_UNLESBAR", $"„{name}“ ist beschädigt oder hat die falsche Endung."));
    }

    /// <summary>Name einer Datei oder eines Ordners ohne Pfad und ohne Zeichen, die auf manchen Geräten nicht gehen.</summary>
    public static string Name(string? name)
    {
        var n = new string([.. (name ?? "").Split('/', '\\')[^1].Where(c => !char.IsControl(c) && !"<>:\"|?*".Contains(c, StringComparison.Ordinal))]).Trim().TrimEnd('.');
        return n.Length == 0 ? throw new FachlicherFehler("NAME_FEHLT", "Bitte einen Namen angeben.")
            : n.Length > HoechstlaengeName ? throw new FachlicherFehler("NAME_ZU_LANG", $"Der Name darf höchstens {HoechstlaengeName} Zeichen haben.") : n;
    }

    /// <summary>Beim Umbenennen bleibt die Endung, sonst öffnet sich die Datei nicht mehr.</summary>
    public static string NeuerName(string alt, string? neu)
    {
        var (endung, name) = (Path.GetExtension(alt), Name(neu));
        return string.Equals(Path.GetExtension(name), endung, StringComparison.OrdinalIgnoreCase) ? name : Name(name + endung);
    }

    /// <summary>Letzter Moment im Papierkorb.</summary>
    public static DateTimeOffset EndgueltigAb(DateTimeOffset geloescht) => geloescht.AddDays(PapierkorbTage);

    public static string Groesse(long bytes) => bytes < 1024 * 1024 ? $"{Math.Max(1, bytes / 1024)} KB" : bytes < 1024L * 1024 * 1024 ? $"{bytes / 1024d / 1024d:0.0} MB" : $"{bytes / 1024d / 1024d / 1024d:0.0} GB";
}
