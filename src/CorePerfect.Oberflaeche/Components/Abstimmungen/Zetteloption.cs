namespace CorePerfect.Oberflaeche.Components.Abstimmungen;

/// <param name="Allein">Schließt alle anderen aus, z. B. „Enthaltung“ neben mehreren Namen.</param>
public sealed record Zetteloption(Guid Id, string Text, bool Allein = false);
