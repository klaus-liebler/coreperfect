using System.Security.Cryptography;
using CorePerfect.Personen;

namespace CorePerfect.Personen.Tests;

public class PseudonymTests
{
    [Fact]
    public void Kennung_ist_der_Anfang_des_Hashwerts_der_ganzen_Id()
    {
        var id = Guid.Parse("01890a5d-ac96-774b-bcce-b302099a8057");
        Pseudonym.Kurz(id).ShouldBe(Convert.ToHexStringLower(SHA256.HashData(Convert.FromHexString("01890a5dac96774bbcceb302099a8057")))[..10]);
        Pseudonym.Person(id).ShouldBe("Person " + Pseudonym.Kurz(id));
        id.ToString("N").ShouldNotContain(Pseudonym.Kurz(id));
    }

    [Fact]
    public void Gleichzeitig_angelegte_Ids_sind_unterscheidbar_und_je_Zweck_anders()
    {
        var jetzt = DateTimeOffset.UtcNow;
        var ids = Enumerable.Range(0, 1000).Select(_ => Guid.CreateVersion7(jetzt)).ToList();
        ids.Select(Pseudonym.Kurz).Distinct().Count().ShouldBe(1000);
        Pseudonym.Kurz(ids[0], ids[1]).ShouldNotBe(Pseudonym.Kurz(ids[0], ids[2]));
        Pseudonym.Kurz(ids[0], ids[1]).ShouldNotBe(Pseudonym.Kurz(ids[0]));
    }
}
