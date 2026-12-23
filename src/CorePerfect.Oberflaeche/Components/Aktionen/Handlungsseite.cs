using Microsoft.AspNetCore.Components;
using CorePerfect.Ablauf;

namespace CorePerfect.Oberflaeche.Components.Aktionen;

/// <summary>Seite, die lädt, Aktionen ausführt und danach neu lädt. Sie zeigt <see cref="Fehler"/> mit <c>FehlerHinweis</c> und <see cref="Schritte"/> mit <c>NaechsteSchritteAnzeige</c>.</summary>
public abstract class Handlungsseite : ComponentBase
{
    protected FachlicherFehler? Fehler { get; private set; }

    protected NaechsteSchritte? Schritte { get; private set; }

    protected abstract Task LadenAsync();

    protected override Task OnParametersSetAsync() => AusfuehrenAsync(null);

    /// <summary>Führt die Aktion aus und lädt neu; <c>false</c> bei einem fachlichen Fehler.</summary>
    protected async Task<bool> AusfuehrenAsync(Func<Task<NaechsteSchritte>>? aktion)
    {
        (Fehler, Schritte) = (null, null);
        StateHasChanged();   // auch dieselbe Meldung noch einmal ist im Dialog neu
        try
        {
            Schritte = aktion is null ? null : await aktion();
            await LadenAsync();
        }
        catch (FachlicherFehler f)
        {
            Fehler = f;
        }

        StateHasChanged();   // Unterbausteine rufen das als Parameter auf
        return Fehler is null;
    }
}
