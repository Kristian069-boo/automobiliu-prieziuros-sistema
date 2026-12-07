using Autoservisas.Logika;
using Autoservisas.Paslaugos;
using Xunit;
using static Autoservisas.Testai.TestuDuomenys;

namespace Autoservisas.Testai;

// Kliento nustatymo (laikų žingsnio) testai.
// Servisas A – Auto Ratas (Id 1), servisas C – Sostinės Garažas (Id 3). Abu iš pradžių kas 30 min.
public class NustatymuTestai
{
    private readonly RezervacijuServisas _a;
    private readonly RezervacijuServisas _c;

    public NustatymuTestai()
    {
        var db = NaujaBaze();
        _a = new RezervacijuServisas(db, 1, Dabar);
        _c = new RezervacijuServisas(db, 3, Dabar);
    }

    // NUSTATYMAS VEIKIA.
    // A pakeičia žingsnį į 60 min. Visi A laisvi laikai tampa „pilnomis valandomis“ (minutės = 0).
    [Fact]
    public void ZingsnioPakeitimas_KeiciaLaisvusLaikus()
    {
        _a.PakeistiZingsni(60);

        List<DateTime> laikai = _a.LaisviLaikai(Diena);

        Assert.NotEmpty(laikai);
        Assert.All(laikai, l => Assert.Equal(0, l.Minute));
    }

    // NUSTATYMAS PRIKLAUSO TIK VIENAM KLIENTUI.
    // A pakeičia žingsnį, o C (ta pati DB) vis dar rodo laikus kas 30 min (yra laikų su :30).
    [Fact]
    public void ZingsnioPakeitimas_NepaveikiaKitoServiso()
    {
        _a.PakeistiZingsni(60);

        List<DateTime> laikaiC = _c.LaisviLaikai(Diena);

        Assert.Equal(30, _c.Servisas.ZingsnisMin);
        Assert.Contains(laikaiC, l => l.Minute == 30);
    }

    // NELEISTINA REIKŠMĖ.
    // Žingsnio 20 min nustatyti negalima – gaunama klaida, o žingsnis lieka 30.
    [Fact]
    public void NeleistinasZingsnis_Klaida()
    {
        Assert.Throws<RezervacijosKlaida>(() => _a.PakeistiZingsni(20));
        Assert.Equal(30, _a.Servisas.ZingsnisMin);
    }
}