using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using ClosedXML.Excel;

namespace CorePerfect.Tabellen;

/// <summary>
/// Liest CSV (UTF-8, UTF-16 oder Windows-1252; Semikolon, Tabulator oder Komma) und Excel (.xlsx, erstes Blatt mit Inhalt). Zeilen über der Überschrift
/// (Titel, Stand) werden übersprungen. Formeln werden nicht gerechnet, es zählt das gespeicherte Ergebnis.
/// </summary>
public static class Tabellenleser
{
    private static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

    public static Tabelle Lesen(string dateiname, byte[] inhalt, Tabellengrenzen? grenzen = null)
    {
        ArgumentNullException.ThrowIfNull(inhalt);
        var g = grenzen ?? new Tabellengrenzen();
        if (inhalt.Length > g.Bytes)
        {
            throw new Tabellenfehler($"Die Datei ist zu groß (höchstens {g.Bytes / 1024 / 1024} MB).");
        }

        var (herkunft, zeilen) = inhalt switch
        {
            [0x50, 0x4B, ..] => Excel(inhalt, g),
            [0xD0, 0xCF, 0x11, 0xE0, ..] => throw new Tabellenfehler("Das ist das alte Excel-Format (.xls) oder eine Datei mit Kennwort. Bitte in Excel als „Excel-Arbeitsmappe (.xlsx)“ ohne Kennwort speichern."),
            _ => Csv(inhalt),
        };
        zeilen = zeilen.Where(z => z.Werte.Any(w => w.Length > 0)).ToList();
        if (zeilen.Count == 0)
        {
            throw new Tabellenfehler("Die Datei ist leer.");
        }

        if (zeilen.Count > g.Zeilen)
        {
            throw new Tabellenfehler($"Die Datei hat mehr als {g.Zeilen.ToString("N0", Deutsch)} Zeilen. Bitte aufteilen.");
        }

        var kopf = Kopfzeile(zeilen);
        var ueberschriften = zeilen[kopf].Werte.ToList();
        var breite = zeilen.Skip(kopf).Max(z => z.Werte.Count(w => w.Length > 0) == 0 ? 0 : z.Werte.Select((w, i) => w.Length > 0 ? i + 1 : 0).Max());
        if (breite > g.Spalten)
        {
            throw new Tabellenfehler($"Die Datei hat mehr als {g.Spalten} Spalten.");
        }

        return new Tabelle(dateiname, Convert.ToHexStringLower(SHA256.HashData(inhalt)), herkunft,
            Enumerable.Range(0, breite).Select(i => ueberschriften.ElementAtOrDefault(i) is { Length: > 0 } u ? u : $"Spalte {Buchstaben(i)}").ToList(),
            zeilen.Skip(kopf + 1).Select(z => z with { Werte = Enumerable.Range(0, breite).Select(i => z.Werte.ElementAtOrDefault(i) ?? string.Empty).ToList() }).ToList());
    }

    /// <summary>Die erste Zeile, die fast so breit gefüllt ist wie die breiteste am Anfang; ein Titel darüber füllt nur ein, zwei Felder.</summary>
    private static int Kopfzeile(List<Tabellenzeile> zeilen)
    {
        var gefuellt = zeilen.Take(20).Select(z => z.Werte.Count(w => w.Length > 0)).ToList();
        var noetig = Math.Max(1, (int)Math.Ceiling(gefuellt.Max() * 0.6));
        return gefuellt.FindIndex(n => n >= noetig);
    }

    private static string Buchstaben(int i) => i < 26 ? ((char)('A' + i)).ToString() : Buchstaben((i / 26) - 1) + Buchstaben(i % 26);

    // ---- Excel ----

    private static (string Herkunft, List<Tabellenzeile> Zeilen) Excel(byte[] inhalt, Tabellengrenzen g)
    {
        try
        {
            using (var zip = new ZipArchive(new MemoryStream(inhalt, false), ZipArchiveMode.Read))
            {
                if (zip.GetEntry("[Content_Types].xml") is null || !zip.Entries.Any(e => e.FullName.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new Tabellenfehler("Das ist keine Excel-Arbeitsmappe (.xlsx).");
                }

                if (zip.Entries.Sum(e => e.Length) > g.EntpacktBytes)
                {
                    throw new Tabellenfehler("Die Datei ist entpackt zu groß.");
                }
            }

            using var mappe = new XLWorkbook(new MemoryStream(inhalt, false));
            var blatt = mappe.Worksheets.FirstOrDefault(b => b.Visibility == XLWorksheetVisibility.Visible && b.FirstCellUsed(XLCellsUsedOptions.Contents) is not null)
                        ?? throw new Tabellenfehler("Die Datei ist leer.");
            var letzte = blatt.LastCellUsed(XLCellsUsedOptions.Contents)!.Address;
            if (letzte.ColumnNumber > g.Spalten)
            {
                throw new Tabellenfehler($"Die Datei hat mehr als {g.Spalten} Spalten.");
            }

            var zeilen = blatt.RowsUsed(XLCellsUsedOptions.Contents).Take(g.Zeilen + 1)
                .Select(z => new Tabellenzeile(z.RowNumber(), Enumerable.Range(1, letzte.ColumnNumber).Select(s => Text(z.Cell(s))).ToList())).ToList();
            return ($"Excel, Blatt „{blatt.Name}“", zeilen);
        }
        catch (Exception f) when (f is not Tabellenfehler and not OutOfMemoryException)
        {
            throw new Tabellenfehler("Die Excel-Datei lässt sich nicht lesen. Bitte in Excel öffnen und neu als .xlsx oder als CSV speichern.", f);
        }
    }

    private static string Text(IXLCell zelle)
    {
        var wert = zelle.HasFormula ? zelle.CachedValue : zelle.Value;
        // Reine Uhrzeiten und Dauern (3:45) stehen in Excel als Bruchteil eines Tages, ohne Datum
        if (wert.IsTimeSpan || (wert.IsDateTime && wert.GetUnifiedNumber() < 1))
        {
            var dauer = TimeSpan.FromSeconds(Math.Round(wert.GetUnifiedNumber() * 86_400));
            return string.Create(CultureInfo.InvariantCulture, $"{(int)dauer.TotalHours:00}:{dauer.Minutes:00}:{dauer.Seconds:00}");
        }

        if (wert.IsDateTime)
        {
            var t = wert.GetDateTime();
            return t.ToString(t.TimeOfDay == TimeSpan.Zero ? "dd.MM.yyyy" : "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        if (wert.IsBoolean)
        {
            return wert.GetBoolean() ? "ja" : "nein";
        }

        if (wert.IsNumber)
        {
            // Führende Nullen (Postleitzahl) stehen im Zellformat; ohne Format darf Excel lange Nummern nicht als 1,2E+11 anzeigen.
            var format = zelle.Style.NumberFormat.Format;
            return format.Length > 0 && format.All(c => c == '0')
                ? ((decimal)wert.GetNumber()).ToString(format, CultureInfo.InvariantCulture)
                : Zahl(wert.GetNumber());
        }

        return wert.IsError ? string.Empty : wert.ToString(Deutsch).Trim();
    }

    private static string Zahl(double zahl) => Math.Abs(zahl) < 1e15 ? ((decimal)zahl).ToString("0.##########", Deutsch) : zahl.ToString(Deutsch);

    // ---- CSV ----

    private static (string Herkunft, List<Tabellenzeile> Zeilen) Csv(byte[] inhalt)
    {
        var (text, zeichensatz) = Entschluesseln(inhalt);
        if (text.Contains('\0'))
        {
            throw new Tabellenfehler("Das ist keine Tabelle. Bitte eine CSV-Datei oder eine Excel-Arbeitsmappe (.xlsx) wählen.");
        }

        var trennzeichen = Trennzeichen(text);
        return ($"CSV, Trennzeichen {(trennzeichen == '\t' ? "Tabulator" : trennzeichen)}, {zeichensatz}",
            Zerlegen(text, trennzeichen).Select((z, i) => new Tabellenzeile(i + 1, z)).ToList());
    }

    private static (string Text, string Zeichensatz) Entschluesseln(byte[] inhalt)
    {
        switch (inhalt)
        {
            case [0xFF, 0xFE, ..]: return (Encoding.Unicode.GetString(inhalt, 2, inhalt.Length - 2), "UTF-16");
            case [0xFE, 0xFF, ..]: return (Encoding.BigEndianUnicode.GetString(inhalt, 2, inhalt.Length - 2), "UTF-16");
        }

        try
        {
            return (new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(inhalt).TrimStart('\uFEFF'), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            return (CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(inhalt), "Windows-1252");
        }
    }

    /// <summary>Das Zeichen, das in den ersten Zeilen am häufigsten außerhalb von Anführungszeichen steht.</summary>
    private static char Trennzeichen(string text)
    {
        var anfang = text.Split('\n', 11).Take(10).ToList();
        return new[] { ';', '\t', ',' }.MaxBy(c => anfang.Sum(z =>
        {
            var (n, zitat) = (0, false);
            foreach (var x in z)
            {
                zitat ^= x == '"';
                n += !zitat && x == c ? 1 : 0;
            }

            return n;
        }));
    }

    /// <summary>CSV nach RFC 4180: Anführungszeichen, verdoppelte Anführungszeichen, Zeilenumbrüche im Feld.</summary>
    private static IEnumerable<List<string>> Zerlegen(string text, char trennzeichen)
    {
        var (feld, zeile, zitat) = (new StringBuilder(), new List<string>(), false);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (zitat && c == '"' && i + 1 < text.Length && text[i + 1] == '"')
            {
                feld.Append('"');
                i++;
            }
            else if (c == '"' && (zitat || string.IsNullOrWhiteSpace(feld.ToString())))
            {
                zitat = !zitat;
            }
            else if (zitat || (c != trennzeichen && c != '\n'))
            {
                feld.Append(c);
            }
            else
            {
                FeldFertig();
                if (c == '\n')
                {
                    yield return zeile;
                    zeile = [];
                }
            }
        }

        if (feld.Length > 0 || zeile.Count > 0)
        {
            FeldFertig();
            yield return zeile;
        }

        void FeldFertig()
        {
            zeile.Add(feld.ToString().Trim());
            feld.Clear();
        }
    }
}
