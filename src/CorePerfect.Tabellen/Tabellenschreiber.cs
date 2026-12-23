using ClosedXML.Excel;

namespace CorePerfect.Tabellen;

/// <summary>Schreibt Tabellen als Excel-Datei; Zahlen und Daten bleiben Zahlen und Daten, Texte werden nie zu Formeln.</summary>
public static class Tabellenschreiber
{
    public static byte[] Excel(string blatt, IReadOnlyList<string> kopf, IReadOnlyList<IReadOnlyList<object?>> zeilen)
    {
        ArgumentNullException.ThrowIfNull(blatt);
        ArgumentNullException.ThrowIfNull(kopf);
        ArgumentNullException.ThrowIfNull(zeilen);
        using var mappe = new XLWorkbook();
        var seite = mappe.AddWorksheet(new string([.. blatt.Where(c => !"[]*?/\\:'".Contains(c, StringComparison.Ordinal)).Take(31)]) is { Length: > 0 } name ? name : "Tabelle");
        for (var s = 0; s < kopf.Count; s++)
        {
            seite.Cell(1, s + 1).SetValue(kopf[s]);
        }

        for (var z = 0; z < zeilen.Count; z++)
        {
            for (var s = 0; s < zeilen[z].Count; s++)
            {
                seite.Cell(z + 2, s + 1).SetValue(Wert(zeilen[z][s]));
            }
        }

        seite.Row(1).Style.Font.Bold = true;
        seite.SheetView.FreezeRows(1);
        seite.Range(1, 1, zeilen.Count + 1, Math.Max(1, kopf.Count)).SetAutoFilter();
        seite.Columns().AdjustToContents(1, Math.Min(zeilen.Count + 1, 200), 6, 60);
        using var strom = new MemoryStream();
        mappe.SaveAs(strom);
        return strom.ToArray();
    }

    private static XLCellValue Wert(object? wert) => wert switch
    {
        null => Blank.Value,
        bool b => b ? "Ja" : "Nein",
        DateOnly d => d.ToDateTime(TimeOnly.MinValue),
        DateTime d => d,
        decimal or double or float or int or long or short or byte => Convert.ToDouble(wert, System.Globalization.CultureInfo.InvariantCulture),
        IEnumerable<string> mehrere => string.Join(", ", mehrere),
        _ => wert.ToString() ?? "",
    };
}
