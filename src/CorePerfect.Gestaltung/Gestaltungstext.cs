using System.Net;
using System.Text;

namespace CorePerfect.Gestaltung;

/// <summary>
/// Text aus dem Texteditor (<c>Texteditor</c>), gespeichert als Markdown. Unterstützt wird, was dessen Symbolleiste kann: Überschriften, fett, kursiv,
/// durchgestrichen, Listen, Zitat, Linie, Verweise, Bilder. Eingebettetes HTML erscheint als Text, deshalb ist die Ausgabe ohne weitere Prüfung sicher.
/// Ein einfacher Zeilenumbruch bleibt einer: So passen auch Texte, die ohne Editor entstanden sind.
/// </summary>
public static class Gestaltungstext
{
    /// <summary>HTML für Seite und Mail.</summary>
    /// <param name="markdown">Text.</param>
    /// <param name="bild">Liefert zur Adresse eines Bildes die Quelle für die Ausgabe, z. B. <c>cid:…</c> in Mails; <c>null</c> = nicht erlaubt, dann steht nur die Beschreibung da.</param>
    public static string Html(string? markdown, Func<string, string?>? bild = null)
    {
        var s = new StringBuilder();
        HtmlBloecke(s, Zerlegung.Bloecke(markdown), bild ?? (_ => null));
        return s.ToString();
    }

    /// <summary>Lesbar ohne Gestaltung, für Mailprogramme ohne HTML und für Vorschauen.</summary>
    public static string Klartext(string? markdown)
    {
        var s = new StringBuilder();
        TextBloecke(s, Zerlegung.Bloecke(markdown), "");
        return s.ToString().Trim();
    }

    /// <summary>Adressen aller Bilder, jede einmal, in der Reihenfolge des Textes.</summary>
    public static IReadOnlyList<string> Bildadressen(string? markdown) =>
        [.. Alle(Zerlegung.Bloecke(markdown)).Where(k => k.Art == Knotenart.Bild).Select(k => k.Wert!).Distinct()];

    private static IEnumerable<Knoten> Alle(IEnumerable<Knoten> knoten) => knoten.SelectMany(k => Alle(k.Kinder).Prepend(k));

    // ---- HTML ----

    private static void HtmlBloecke(StringBuilder s, IReadOnlyList<Knoten> bloecke, Func<string, string?> bild)
    {
        foreach (var b in bloecke)
        {
            switch (b.Art)
            {
                case Knotenart.Linie:
                    s.Append("<hr>");
                    break;
                case Knotenart.Zitat:
                    s.Append("<blockquote>");
                    HtmlBloecke(s, b.Kinder, bild);
                    s.Append("</blockquote>");
                    break;
                case Knotenart.Liste or Knotenart.Nummern:
                    var liste = b.Art == Knotenart.Liste ? "ul" : "ol";
                    s.Append('<').Append(liste).Append(b.Wert is { } ab ? $" start=\"{ab}\"" : "").Append('>');
                    foreach (var p in b.Kinder)
                    {
                        s.Append("<li>");
                        if (p.Kinder is [{ Art: Knotenart.Absatz } erster, ..] && p.Kinder.Skip(1).All(k => k.Art is Knotenart.Liste or Knotenart.Nummern))
                        {
                            HtmlZeile(s, erster.Kinder, bild);
                            HtmlBloecke(s, [.. p.Kinder.Skip(1)], bild);
                        }
                        else
                        {
                            HtmlBloecke(s, p.Kinder, bild);
                        }

                        s.Append("</li>");
                    }

                    s.Append("</").Append(liste).Append('>');
                    break;
                default:
                    var element = b.Art == Knotenart.Ueberschrift ? $"h{b.Stufe + 1}" : "p";   // h1 gehört der Seite
                    s.Append('<').Append(element).Append('>');
                    HtmlZeile(s, b.Kinder, bild);
                    s.Append("</").Append(element).Append('>');
                    break;
            }
        }
    }

    private static void HtmlZeile(StringBuilder s, IReadOnlyList<Knoten> teile, Func<string, string?> bild)
    {
        foreach (var t in teile)
        {
            switch (t.Art)
            {
                case Knotenart.Text:
                    s.Append(WebUtility.HtmlEncode(t.Wert));
                    break;
                case Knotenart.Umbruch:
                    s.Append("<br>");
                    break;
                case Knotenart.Bild:
                    var text = WebUtility.HtmlEncode(Rein(t.Kinder));
                    s.Append(bild(t.Wert!) is { } quelle ? $"<img src=\"{WebUtility.HtmlEncode(quelle)}\" alt=\"{text}\">" : text);
                    break;
                case Knotenart.Verweis when t.Wert is { } ziel:
                    s.Append("<a href=\"").Append(WebUtility.HtmlEncode(ziel)).Append("\" rel=\"noopener noreferrer\">");
                    HtmlZeile(s, t.Kinder, bild);
                    s.Append("</a>");
                    break;
                default:
                    var element = t.Art switch { Knotenart.Fett => "strong", Knotenart.Kursiv => "em", Knotenart.Durchgestrichen => "s", _ => "span" };
                    s.Append('<').Append(element).Append('>');
                    HtmlZeile(s, t.Kinder, bild);
                    s.Append("</").Append(element).Append('>');
                    break;
            }
        }
    }

    // ---- Klartext ----

    private static void TextBloecke(StringBuilder s, IReadOnlyList<Knoten> bloecke, string einzug)
    {
        foreach (var b in bloecke)
        {
            switch (b.Art)
            {
                case Knotenart.Linie:
                    s.Append(einzug).Append("----------").Append("\n\n");
                    break;
                case Knotenart.Zitat:
                    TextBloecke(s, b.Kinder, einzug + "> ");
                    break;
                case Knotenart.Liste or Knotenart.Nummern:
                    var nummer = int.TryParse(b.Wert, out var ab) ? ab : 1;
                    foreach (var p in b.Kinder)
                    {
                        var zeichen = b.Art == Knotenart.Liste ? "- " : $"{nummer++}. ";
                        var punkt = new StringBuilder();
                        TextBloecke(punkt, p.Kinder, "");
                        s.Append(einzug).Append(zeichen).Append(punkt.ToString().Trim().Replace("\n\n", "\n", StringComparison.Ordinal).Replace("\n", "\n" + einzug + new string(' ', zeichen.Length), StringComparison.Ordinal)).Append('\n');
                    }

                    s.Append('\n');
                    break;
                default:
                    s.Append(einzug).Append(Rein(b.Kinder).Replace("\n", "\n" + einzug, StringComparison.Ordinal)).Append("\n\n");
                    break;
            }
        }
    }

    private static string Rein(IReadOnlyList<Knoten> teile) => string.Concat(teile.Select(t => t.Art switch
    {
        Knotenart.Text => t.Wert,
        Knotenart.Umbruch => "\n",
        Knotenart.Bild => Rein(t.Kinder) is { Length: > 0 } text ? $"[Bild: {text}]" : "[Bild]",
        Knotenart.Verweis when t.Wert is { } ziel => Rein(t.Kinder) is var text && (text == ziel || "mailto:" + text == ziel) ? text : $"{text} ({(ziel.StartsWith("mailto:", StringComparison.Ordinal) ? ziel[7..] : ziel)})",
        _ => Rein(t.Kinder),
    }));
}
