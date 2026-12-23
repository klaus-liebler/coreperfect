using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;
using CorePerfect.Oberflaeche.Botschutz;

namespace CorePerfect.Oberflaeche.Tests;

public class RechenaufgabenTests
{
    private sealed class Uhr(DateTimeOffset jetzt) : TimeProvider
    {
        public DateTimeOffset Jetzt { get; set; } = jetzt;

        public override DateTimeOffset GetUtcNow() => Jetzt;
    }

    [Fact]
    public void Rechenaufgabe_braucht_Mindestzeit_gilt_einmal_und_wird_nach_fachlichem_Fehler_wieder_frei()
    {
        var uhr = new Uhr(new DateTimeOffset(2026, 12, 19, 18, 0, 0, TimeSpan.Zero));
        var aufgaben = new Rechenaufgaben(new EphemeralDataProtectionProvider(), new MemoryCache(new MemoryCacheOptions()), uhr);
        var aufgabe = aufgaben.Stellen();
        var loesung = Rechenaufgabe.Loesen(aufgabe);

        aufgaben.Pruefen(aufgabe, loesung)?.Code.ShouldBe("ZU_SCHNELL");
        uhr.Jetzt = uhr.Jetzt.AddSeconds(5);
        aufgaben.Pruefen(aufgabe, "x")?.Code.ShouldBe("PRUEFUNG");
        aufgaben.Pruefen(aufgabe, loesung).ShouldBeNull();
        aufgaben.Pruefen(aufgabe, loesung)?.Code.ShouldBe("DOPPELT");
        aufgaben.Freigeben(aufgabe);
        aufgaben.Pruefen(aufgabe, loesung).ShouldBeNull();
        aufgaben.Pruefen("gefälscht", loesung)?.Code.ShouldBe("PRUEFUNG");
        uhr.Jetzt = uhr.Jetzt.AddMinutes(31);
        aufgaben.Freigeben(aufgabe);
        aufgaben.Pruefen(aufgabe, loesung)?.Code.ShouldBe("PRUEFUNG");
    }
}
