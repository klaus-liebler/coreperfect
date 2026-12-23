namespace CorePerfect.Oberflaeche.Components;

/// <param name="Titel">Name des Menüpunkts.</param>
/// <param name="Grund">Warum gesperrt und wer darf, z. B. „nur für Vorstand und Kasse“.</param>
public sealed record GesperrtesZiel(string Titel, string Grund);
