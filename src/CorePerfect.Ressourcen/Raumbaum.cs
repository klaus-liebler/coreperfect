namespace CorePerfect.Ressourcen;

/// <summary>
/// Räume mit ihren Teilen (Halle und Hallendrittel, Gebäude und Raum). Wer das Ganze belegt, belegt auch die Teile und umgekehrt; zwei Teile
/// desselben Ganzen stören sich nicht.
/// </summary>
/// <param name="Eltern">Raum → Raum, zu dem er gehört (leer = eigenständig). Kreise in den Daten sind unschädlich.</param>
public sealed record Raumbaum(IReadOnlyDictionary<Guid, Guid?> Eltern)
{
    /// <summary>Der Raum selbst, dann das Ganze, zu dem er gehört, bis nach oben.</summary>
    public IEnumerable<Guid> Aufwaerts(Guid raum)
    {
        var gesehen = new HashSet<Guid>();
        for (Guid? e = raum; e is { } id && gesehen.Add(id); e = Eltern.GetValueOrDefault(id))
        {
            yield return id;
        }
    }

    /// <summary>Gehört <paramref name="kind"/> zu <paramref name="oben"/> oder ist es selbst?</summary>
    public bool Gehoert(Guid kind, Guid oben) => Aufwaerts(kind).Contains(oben);

    /// <summary>Belegen sich zwei Räume gegenseitig?</summary>
    public bool Ueberschneidet(Guid a, Guid b) => Gehoert(a, b) || Gehoert(b, a);

    /// <summary>Entstünde ein Kreis, wenn <paramref name="raum"/> Teil von <paramref name="neuesGanzes"/> würde?</summary>
    public bool WaereKreis(Guid raum, Guid neuesGanzes) => Gehoert(neuesGanzes, raum);
}
