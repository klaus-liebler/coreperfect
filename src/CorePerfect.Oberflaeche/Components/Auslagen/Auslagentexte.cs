using CorePerfect.Auslagen;
using CorePerfect.Oberflaeche.Sprache;
using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche.Components.Auslagen;

/// <summary>Auslagen in der Sprache der Oberfläche.</summary>
public static class Auslagentexte
{
    public static string Text(Texte T, Auslagenstand stand)
    {
        ArgumentNullException.ThrowIfNull(T);
        return stand switch
        {
            Auslagenstand.Freigegeben => T["freigegeben"],
            Auslagenstand.InErstattung => T["wird überwiesen"],
            Auslagenstand.Erstattet => T["erstattet"],
            Auslagenstand.Zurueckgegeben => T["zurückgegeben"],
            Auslagenstand.Zurueckgezogen => T["zurückgezogen"],
            Auslagenstand.Gespendet => T["gespendet"],
            _ => T["wartet auf Freigabe"],
        };
    }

    public static string Betrag(long cent) => $"{cent / 100m:N2} €";
}
