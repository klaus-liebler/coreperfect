using System.Text.RegularExpressions;

namespace CorePerfect.Gestaltung;

internal enum Knotenart
{
    Absatz,
    Ueberschrift,
    Liste,
    Nummern,
    Listenpunkt,
    Zitat,
    Linie,
    Text,
    Umbruch,
    Fett,
    Kursiv,
    Durchgestrichen,
    Verweis,
    Bild,
}

/// <param name="Wert">Text, Adresse oder erste Nummer; <c>null</c> bei einem Verweis, dessen Ziel nicht erlaubt ist.</param>
internal sealed record Knoten(Knotenart Art, IReadOnlyList<Knoten> Kinder, string? Wert = null, int Stufe = 0);

/// <summary>Zerlegt Markdown in einen Baum, aus dem HTML und Klartext entstehen.</summary>
internal static partial class Zerlegung
{
    /// <summary>Tiefer verschachteltes bleibt Text; schützt vor absichtlich tiefen Eingaben.</summary>
    private const int HoechstTiefe = 12;

    public static IReadOnlyList<Knoten> Bloecke(string? markdown) => Bloecke((markdown ?? "").ReplaceLineEndings("\n").Replace("\t", "    ", StringComparison.Ordinal).Split('\n'), 0);

    private static List<Knoten> Bloecke(IReadOnlyList<string> zeilen, int tiefe)
    {
        var bloecke = new List<Knoten>();
        for (var i = 0; i < zeilen.Count;)
        {
            var zeile = zeilen[i];
            if (Leer(zeile))
            {
                i++;
            }
            else if (Ueberschrift().Match(zeile) is { Success: true } u)
            {
                bloecke.Add(new(Knotenart.Ueberschrift, Zeile(u.Groups[2].Value, 0), null, Math.Min(u.Groups[1].Length, 5)));
                i++;
            }
            else if (Linie().IsMatch(zeile))
            {
                bloecke.Add(new(Knotenart.Linie, []));
                i++;
            }
            else if (tiefe < HoechstTiefe && Zitat().IsMatch(zeile))
            {
                var innen = new List<string>();
                for (; i < zeilen.Count && Zitat().IsMatch(zeilen[i]); i++)
                {
                    innen.Add(Zitat().Replace(zeilen[i], "", 1));
                }

                bloecke.Add(new(Knotenart.Zitat, Bloecke(innen, tiefe + 1)));
            }
            else if (tiefe < HoechstTiefe && Punkt().Match(zeile) is { Success: true } erster)
            {
                bloecke.Add(Liste(zeilen, ref i, erster, tiefe));
            }
            else
            {
                var absatz = new List<string>();
                do
                {
                    absatz.Add(zeilen[i++].Trim());
                }
                while (i < zeilen.Count && !Leer(zeilen[i]) && !Beginnt(zeilen[i], tiefe));
                bloecke.Add(new(Knotenart.Absatz, Zeile(string.Join('\n', absatz), 0)));
            }
        }

        return bloecke;
    }

    private static Knoten Liste(IReadOnlyList<string> zeilen, ref int i, Match erster, int tiefe)
    {
        var nummern = char.IsAsciiDigit(erster.Groups[2].Value[0]);
        var punkte = new List<Knoten>();
        while (i < zeilen.Count && Punkt().Match(zeilen[i]) is { Success: true } p && char.IsAsciiDigit(p.Groups[2].Value[0]) == nummern && !Linie().IsMatch(zeilen[i]) && p.Groups[1].Length <= erster.Groups[1].Length + 1)
        {
            // Alles, was weiter eingerückt ist als das Zeichen, gehört zum Punkt
            var ab = p.Groups[1].Length + 2;
            var innen = new List<string> { p.Groups[3].Value };
            for (i++; i < zeilen.Count; i++)
            {
                var einzug = zeilen[i].Length - zeilen[i].TrimStart().Length;
                if (Leer(zeilen[i]) ? i + 1 >= zeilen.Count || Leer(zeilen[i + 1]) || zeilen[i + 1].Length - zeilen[i + 1].TrimStart().Length < ab : einzug < ab)
                {
                    break;
                }

                innen.Add(Leer(zeilen[i]) ? "" : zeilen[i][Math.Min(einzug, p.Groups[1].Length + p.Groups[2].Length + 1)..]);
            }

            punkte.Add(new(Knotenart.Listenpunkt, Bloecke(innen, tiefe + 1)));
            if (i + 1 < zeilen.Count && Leer(zeilen[i]) && Punkt().IsMatch(zeilen[i + 1]))
            {
                i++;   // Leerzeile zwischen zwei Punkten
            }
        }

        return new(nummern ? Knotenart.Nummern : Knotenart.Liste, punkte, nummern && erster.Groups[2].Value.TrimEnd('.', ')') is not "1" and var ab1 ? ab1 : null);
    }

    private static bool Leer(string zeile) => string.IsNullOrWhiteSpace(zeile) || Nurumbruch().IsMatch(zeile);   // der Editor schreibt leere Absätze als <br>

    private static bool Beginnt(string zeile, int tiefe) => Ueberschrift().IsMatch(zeile) || Linie().IsMatch(zeile) || (tiefe < HoechstTiefe && (Zitat().IsMatch(zeile) || Punkt().IsMatch(zeile)));

    private static List<Knoten> Zeile(string text, int tiefe)
    {
        var teile = new List<Knoten>();
        var offen = new System.Text.StringBuilder();
        void Abschliessen()
        {
            if (offen.Length > 0)
            {
                teile.Add(new(Knotenart.Text, [], offen.ToString()));
                offen.Clear();
            }
        }

        void Dazu(Knoten k)
        {
            Abschliessen();
            teile.Add(k);
        }

        var bis = 0;
        foreach (var m in tiefe < HoechstTiefe ? Auszeichnung().Matches(text).AsEnumerable() : [])
        {
            offen.Append(text, bis, m.Index - bis);
            bis = m.Index + m.Length;
            if (m.Groups["maske"] is { Success: true } maske)
            {
                offen.Append(maske.ValueSpan);
            }
            else if (m.Groups["umbruch"].Success)
            {
                Dazu(new(Knotenart.Umbruch, []));
            }
            else if (m.Groups["adresse"] is { Success: true } adresse)
            {
                Dazu(new(Knotenart.Verweis, [new(Knotenart.Text, [], adresse.Value)], adresse.Value));
            }
            else if (m.Groups["ziel"] is { Success: true } ziel)
            {
                var kinder = Zeile(m.Groups["text"].Value, tiefe + 1);
                Dazu(m.Groups["bild"].Length > 0 ? new(Knotenart.Bild, kinder, ziel.Value) : new(Knotenart.Verweis, kinder, Erlaubt(ziel.Value) ? ziel.Value : null));
            }
            else
            {
                var (art, gruppe) = m.Groups["fett"].Success ? (Knotenart.Fett, "fett") : m.Groups["kursiv"].Success ? (Knotenart.Kursiv, "kursiv") : (Knotenart.Durchgestrichen, "weg");
                Dazu(new(art, Zeile(m.Groups[gruppe].Value, tiefe + 1)));
            }
        }

        offen.Append(text, bis, text.Length - bis);
        Abschliessen();
        return teile;
    }

    /// <summary>Nur Ziele, die nichts ausführen: Web, Mail, Telefon.</summary>
    private static bool Erlaubt(string ziel) => Uri.TryCreate(ziel, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" or "mailto" or "tel";

    [GeneratedRegex(@"^ {0,3}(#{1,6}) +(.+?)(?: +#+)? *$")]
    private static partial Regex Ueberschrift();

    [GeneratedRegex(@"^ {0,3}(?:(?:\* *){3,}|(?:- *){3,}|(?:_ *){3,})$")]
    private static partial Regex Linie();

    [GeneratedRegex(@"^ {0,3}> ?")]
    private static partial Regex Zitat();

    [GeneratedRegex(@"^( *)([-*+]|\d{1,4}[.)]) +(\S.*)$")]
    private static partial Regex Punkt();

    [GeneratedRegex(@"^\s*<br ?/?>\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Nurumbruch();

    [GeneratedRegex("""
        \\(?<maske>[!-/:-@\[-`{-~])
        |(?<umbruch>\n|<br[ ]?/?>)
        |(?<bild>!?)\[(?<text>(?:\\.|[^\[\]\\])*)\]\((?<ziel>[^\s()]+(?:\([^\s()]*\)[^\s()]*)*)(?:[ ]+"[^"]*")?\)
        |<?(?<adresse>https?://[^\s<>"*]*[^\s<>"*.,;:!?)'])>?
        |\*\*(?=\S)(?<fett>.+?)(?<=\S)\*\*(?!\*)
        |(?<!\w)__(?=\S)(?<fett>.+?)(?<=\S)__(?!\w)
        |\*(?=[^\s*])(?<kursiv>.+?)(?<=[^\s])\*
        |(?<!\w)_(?=[^\s_])(?<kursiv>.+?)(?<=[^\s])_(?!\w)
        |~~(?=\S)(?<weg>.+?)(?<=\S)~~
        """, RegexOptions.IgnorePatternWhitespace | RegexOptions.Singleline | RegexOptions.IgnoreCase, 2000)]
    private static partial Regex Auszeichnung();
}
