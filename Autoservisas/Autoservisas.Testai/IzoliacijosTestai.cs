using Autoservisas.Logika;
using Autoservisas.Paslaugos;
using Xunit;
using static Autoservisas.Testai.TestuDuomenys;

namespace Autoservisas.Testai;

// Abu servisai naudoja TĄ PAČIĄ duomenų bazę – tikrinama, kad duomenys atskirti
// Servisas A – Auto Ratas (Id 1), servisas B – Kauno Motorai (Id 2).
public class IzoliacijosTestai
{
    private const int ServisoARezervacija = 1;   // rezervacija Nr. 1 priklauso servisui A
    private readonly RezervacijuServisas _a;
    private readonly RezervacijuServisas _b;

    // Vykdoma prieš KIEKVIENĄ testą: viena nauja DB ir du servisai joje.
    public IzoliacijosTestai()
    {
        var db = NaujaBaze();
        _a = new RezervacijuServisas(db, 1, Dabar);
        _b = new RezervacijuServisas(db, 2, Dabar);
    }

    // NEGALI MATYTI IR KEISTI.
    // Servisas B bando perskaityti ir atšaukti serviso A rezervaciją Nr. 1.
    // Tikrina, ar abiem atvejais gaunama klaida „nerasta“ ir ar A rezervacija liko nepakeista.
    [Fact]
    public void ServisasB_NegaliPerskaitytiNeiAtsauktiServisoARezervacijos()
    {
        Assert.Throws<RezervacijosKlaida>(() => _b.GautiRezervacija(ServisoARezervacija));
        Assert.Throws<RezervacijosKlaida>(() => _b.Atsaukti(ServisoARezervacija));

        Assert.Equal("patvirtinta", _a.GautiRezervacija(ServisoARezervacija).Busena);
    }

    // MATO TIK SAVO.
    // Tikrina, ar servisas B savo sąraše mato tik vieną (savo) rezervaciją
    // ir ar visos jos sąrašo rezervacijos turi ServisoId = 2.
    [Fact]
    public void ServisasB_MatoTikSavoRezervacijas()
    {
        var sarasas = _b.GautiRezervacijas();

        Assert.Single(sarasas);
        Assert.All(sarasas, r => Assert.Equal(2, r.ServisoId));
    }

    // NEGALI NAUDOTI KITO SERVISO DARBO.
    // Darbas Nr. 1 priklauso servisui A. Tikrina, ar servisas B negali su juo rezervuoti
    // (gaunama klaida „Darbas #1 šiame servise nerastas“).
    [Fact]
    public void ServisasB_NegaliNaudotiServisoADarbo()
    {
        Assert.Throws<RezervacijosKlaida>(() => _b.Rezervuoti("XYZ789", 1, Laikas(12)));
    }
}