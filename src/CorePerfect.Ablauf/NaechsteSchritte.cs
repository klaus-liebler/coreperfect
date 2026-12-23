namespace CorePerfect.Ablauf;

/// <summary>Ein angebotener nächster Schritt nach einer Aktion (WK-905).</summary>
public sealed record Folgeschritt(string Text, string Adresse, bool Hauptschritt = false);

/// <summary>Ergebnis einer erfolgreichen Aktion: Meldung und Folgeschritte, einer davon Hauptschritt.</summary>
public sealed record NaechsteSchritte(string Meldung, IReadOnlyList<Folgeschritt> Schritte)
{
    public static NaechsteSchritte Mit(string meldung, params Folgeschritt[] schritte) => new(meldung, schritte);

    public Folgeschritt? Hauptschritt => Schritte.FirstOrDefault(s => s.Hauptschritt) ?? Schritte.FirstOrDefault();
}

/// <summary>Ergebnis einer Aktion mit Wert und Folgeschritten.</summary>
public sealed record Ergebnis<T>(T Wert, NaechsteSchritte Folgeschritte);
