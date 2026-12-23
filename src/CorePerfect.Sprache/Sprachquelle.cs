using System.Reflection;

namespace CorePerfect.Sprache;

/// <summary>
/// Assembly mit eingebetteten PO-Dateien (<c>Sprachen/xx.po</c>). Jeder coreperfect-Baustein und jedes System registriert seine Quellen;
/// kleinerer <see cref="Rang"/> gewinnt bei gleichem Schlüssel (System 0 vor coreperfect 100).
/// </summary>
public sealed record Sprachquelle(Assembly Assembly, int Rang = 0)
{
    public const int RangSystem = 0, RangCorePerfect = 100;
}
