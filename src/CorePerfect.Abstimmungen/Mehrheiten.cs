using System.ComponentModel;

namespace CorePerfect.Abstimmungen;

/// <summary>Nötige Mehrheit bei Ja und Nein. Enthaltungen zählen nicht mit (⚑ prüfen: § 32 Abs. 1 BGB, Satzung, Geschäftsordnung).</summary>
public enum Mehrheit
{
    [Description("mehr Ja als Nein")]
    Einfach,
    [Description("zwei Drittel")]
    ZweiDrittel,
    [Description("drei Viertel")]
    DreiViertel,
    [Description("einstimmig")]
    Einstimmig,
}

/// <summary>Ist ein Beschluss gefasst?</summary>
public static class Mehrheitsregel
{
    public static bool Erreicht(Mehrheit mehrheit, int ja, int nein) => ja > 0 && mehrheit switch
    {
        Mehrheit.Einfach => ja > nein,
        Mehrheit.ZweiDrittel => 3L * ja >= 2L * ((long)ja + nein),
        Mehrheit.DreiViertel => 4L * ja >= 3L * ((long)ja + nein),
        Mehrheit.Einstimmig => nein == 0,
        _ => throw new ArgumentOutOfRangeException(nameof(mehrheit)),
    };
}
