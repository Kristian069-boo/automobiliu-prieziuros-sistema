using Autoservisas.Duomenys;
using Autoservisas.Logika;
using Autoservisas.Paslaugos;
using Xunit;
using static Autoservisas.Testai.TestuDuomenys;

namespace Autoservisas.Testai;

// Kliento (automobilio savininko) testai.
// Pavyzdiniuose duomenyse klientas1 turi rezervacijas #1, #3 (Auto Ratas) ir #6 (Sostinės Garažas),
// klientas2 – rezervaciją #4 (Kauno Motorai).
public class KlientoTestai
{
    private readonly DuomenuBaze _db = NaujaBaze();

    private Naudotojas Prisijungti(string vardas, string slaptazodis)
    {
        string raktas = _db.Prisijungti(vardas, slaptazodis)!;
        return _db.GautiNaudotojaPagalRakta(raktas)!;
    }

    // KLIENTAS MATO TIK SAVO REZERVACIJAS.
    // klientas1 mato 3 savo rezervacijas (dviejuose servisuose), bet nemato #2, #4, #5.
    [Fact]
    public void Klientas_MatoTikSavoRezervacijas()
    {
        Naudotojas klientas = Prisijungti("klientas1", "klientas123");

        List<Rezervacija> mano = new KlientoRezervacijos(_db, klientas.Id).GautiRezervacijas();

        Assert.Equal(3, mano.Count);
        Assert.All(mano, r => Assert.Equal(klientas.Id, r.KlientoId));
        Assert.DoesNotContain(mano, r => r.Id == 4);   // klientas2 rezervacija
    }

    // KLIENTAS PATS REZERVUOJA.
    // klientas2 rezervuoja Auto Rate 11:00 – rezervacija priskiriama jam,
    // ją mato klientas2, bet nemato klientas1.
    [Fact]
    public void KlientoRezervacija_PriskiriamaTikJam()
    {
        Naudotojas klientas1 = Prisijungti("klientas1", "klientas123");
        Naudotojas klientas2 = Prisijungti("klientas2", "klientas123");
        var autoRatas = new RezervacijuServisas(_db, 1, Dabar);

        Rezervacija nauja = autoRatas.Rezervuoti("TST111", 1, Laikas(11, 0), klientas2.Id);

        Assert.Contains(new KlientoRezervacijos(_db, klientas2.Id).GautiRezervacijas(), r => r.Id == nauja.Id);
        Assert.DoesNotContain(new KlientoRezervacijos(_db, klientas1.Id).GautiRezervacijas(), r => r.Id == nauja.Id);
    }

    // KLIENTAS NEGALI ATŠAUKTI SVETIMOS REZERVACIJOS.
    // klientas2 bando atšaukti klientas1 rezervaciją #1 – klaida, o #1 lieka patvirtinta.
    [Fact]
    public void Klientas_NegaliAtsauktiSvetimos()
    {
        Naudotojas klientas2 = Prisijungti("klientas2", "klientas123");

        Assert.Throws<RezervacijosKlaida>(() => new KlientoRezervacijos(_db, klientas2.Id).Atsaukti(1));

        Rezervacija r1 = new RezervacijuServisas(_db, 1, Dabar).GautiRezervacija(1);
        Assert.Equal("patvirtinta", r1.Busena);
    }

    // ROLĖS.
    // Klientas yra klientas, bet ne darbuotojas; darbuotojas – atvirkščiai.
    [Fact]
    public void Roles_KlientasIrDarbuotojasTuriSkirtingasTeises()
    {
        Naudotojas klientas = Prisijungti("klientas1", "klientas123");
        Naudotojas darbuotojas = Prisijungti("darbuotojas1", "darbas123");

        Assert.True(Teises.YraKlientas(klientas));
        Assert.False(Teises.YraDarbuotojas(klientas));

        Assert.False(Teises.YraKlientas(darbuotojas));
        Assert.True(Teises.YraDarbuotojas(darbuotojas));
    }
}