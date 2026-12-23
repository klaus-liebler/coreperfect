namespace CorePerfect.Oberflaeche.Components;

/// <param name="Wert">Wert des Filters.</param>
/// <param name="Text">Beschriftung.</param>
/// <param name="Anzahl">Einträge mit diesem Wert; leer = nicht nennen. Ohne Einträge lässt er sich nicht wählen.</param>
public sealed record Filterwert<TWert>(TWert Wert, string Text, int? Anzahl = null);
