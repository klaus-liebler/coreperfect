using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using CorePerfect.Oberflaeche.Components;
using CorePerfect.Oberflaeche.Ressourcen;
using CorePerfect.Oberflaeche.Sprache;
using CorePerfect.Ressourcen;

namespace CorePerfect.Oberflaeche.Tests;

public sealed class WochenplanTests
{
    [Fact]
    public async Task Ganzer_Raum_steht_auch_bei_seinem_Teil_und_Konflikte_sind_benannt()
    {
        var (halle, teil) = (Guid.NewGuid(), Guid.NewGuid());
        var tag = new DateTime(2026, 12, 21);
        await using var dienste = new ServiceCollection().AddLogging().AddCorePerfectSprachen().BuildServiceProvider();
        await using var zeichner = new HtmlRenderer(dienste, dienste.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>());
        var html = await zeichner.Dispatcher.InvokeAsync(async () => (await zeichner.RenderComponentAsync<Wochenplan>(ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ab"] = new DateOnly(2026, 12, 21),
            ["Zeilen"] = new List<Planzeile> { new(halle, "Halle"), new(teil, "Drittel", 1) },
            ["Eintraege"] = new List<Belegungseintrag> { new("a", halle, tag.AddHours(17), tag.AddHours(19), "Turnen"), new("b", teil, tag.AddHours(18), tag.AddHours(20), "Judo") },
            ["Baum"] = new Raumbaum(new Dictionary<Guid, Guid?> { [halle] = null, [teil] = halle }),
        }))).ToHtmlString());
        html.Split("Turnen").Length.ShouldBe(3);   // bei der Halle und bei ihrem Drittel
        html.Split("Judo").Length.ShouldBe(2);
        html.ShouldContain("17:00–19:00");
        html.ShouldContain("class=\"eintrag termin konflikt\"");
        html.ShouldNotContain("style=");
    }
}
