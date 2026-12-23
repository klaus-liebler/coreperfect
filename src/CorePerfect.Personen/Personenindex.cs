using System.Globalization;

namespace CorePerfect.Personen;

/// <summary>Zwei Einträge, die dieselbe Person sein könnten.</summary>
public sealed record Dublettenpaar<T>(T A, T B, Vergleichsergebnis Ergebnis);

/// <summary>
/// Findet mögliche Dubletten, ohne jede Person mit jeder zu vergleichen: nur bei gleichem Geburtstag, gleichem Nachnamen oder vertauschten Namen.
/// Für den Vergleich beim Aufnehmen und Importieren (<see cref="Bester"/>) und für die Liste aller Paare (<see cref="Paare"/>).
/// </summary>
public sealed class Personenindex<T> where T : notnull
{
    private readonly Dictionary<string, List<(Personenangaben Angaben, T Wert)>> faecher = [];

    public void Aufnehmen(Personenangaben angaben, T wert)
    {
        ArgumentNullException.ThrowIfNull(angaben);
        foreach (var s in Ablage(angaben))
        {
            (faecher.TryGetValue(s, out var fach) ? fach : faecher[s] = []).Add((angaben, wert));
        }
    }

    /// <summary>Der erste sichere Treffer, sonst der erste mögliche.</summary>
    public (T Wert, Vergleichsergebnis Ergebnis)? Bester(Personenangaben angaben)
    {
        (T, Vergleichsergebnis)? moeglich = null;
        foreach (var treffer in Treffer(angaben))
        {
            if (treffer.Ergebnis.Stand == Uebereinstimmung.Sicher)
            {
                return treffer;
            }

            moeglich ??= treffer;
        }

        return moeglich;
    }

    /// <summary>Alle Einträge, die dieselbe Person sein könnten, jeder einmal.</summary>
    public IEnumerable<(T Wert, Vergleichsergebnis Ergebnis)> Treffer(Personenangaben angaben)
    {
        ArgumentNullException.ThrowIfNull(angaben);
        var gesehen = new HashSet<T>();
        foreach (var (andere, wert) in Ablage(angaben).Append(Name(angaben.Vorname)).Distinct().SelectMany(s => faecher.GetValueOrDefault(s) ?? []))
        {
            if (gesehen.Add(wert) && Personenvergleich.Vergleichen(angaben, andere) is { Stand: not Uebereinstimmung.Keine } e)
            {
                yield return (wert, e);
            }
        }
    }

    /// <summary>Alle Paare möglicher Dubletten, sichere zuerst, ohne die als verschiedene Personen festgehaltenen.</summary>
    /// <param name="verschieden">Wurde schon entschieden, dass es zwei Personen sind? Wird je Paar in beiden Richtungen gefragt.</param>
    public static IReadOnlyList<Dublettenpaar<T>> Paare(IEnumerable<(T Wert, Personenangaben Angaben)> personen, Func<T, T, bool>? verschieden = null)
    {
        ArgumentNullException.ThrowIfNull(personen);
        var index = new Personenindex<T>();
        var paare = new List<Dublettenpaar<T>>();
        foreach (var (wert, angaben) in personen)
        {
            paare.AddRange(index.Treffer(angaben).Where(t => verschieden is null || !(verschieden(t.Wert, wert) || verschieden(wert, t.Wert)))
                .Select(t => new Dublettenpaar<T>(t.Wert, wert, t.Ergebnis)));
            index.Aufnehmen(angaben, wert);
        }

        return [.. paare.OrderByDescending(p => p.Ergebnis.Stand)];
    }

    private static string[] Ablage(Personenangaben a) =>
        a.Geburtsdatum is { } g ? [g.ToString("O", CultureInfo.InvariantCulture), Name(a.Nachname)] : [Name(a.Nachname)];

    private static string Name(string name) => $"n:{Personenvergleich.Schluessel(name)}";
}
