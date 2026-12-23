using CorePerfect.Oberflaeche.Sprache;
using CorePerfect.Planung;
using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche.Components.Planung;

/// <summary>Jahresplan in der Sprache der Oberfläche.</summary>
public static class Plantexte
{
    public static string Text(Texte T, Planlage lage)
    {
        ArgumentNullException.ThrowIfNull(T);
        return lage switch
        {
            Planlage.ImPlan => T["im Plan"],
            Planlage.Knapp => T["knapp"],
            Planlage.UeberPlan => T["über Plan"],
            Planlage.Erreicht => T["erreicht"],
            Planlage.FehltNoch => T["fehlt noch"],
            Planlage.UnterPlan => T["unter Plan"],
            _ => T["ohne Plan"],
        };
    }

    public static string Text(Texte T, Geldseite seite)
    {
        ArgumentNullException.ThrowIfNull(T);
        return seite == Geldseite.Einnahme ? T["Einnahmen"] : T["Ausgaben"];
    }

    public static string Betrag(long? cent) => cent is { } c ? $"{c / 100m:N2} €" : "–";
}
