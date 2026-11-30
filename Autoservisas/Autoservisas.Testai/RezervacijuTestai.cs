using Autoservisas.Logika;
using Autoservisas.Paslaugos;
using Xunit;
using static Autoservisas.Testai.TestuDuomenys;

namespace Autoservisas.Testai;

// Kiekvienam testui sukuriama nauja DB su pavyzdiniais duomenimis (Auto Ratas, Vilnius:
// 10:00–11:00 ir 13:00–14:30 patvirtintos, 15:00–16:00 atšaukta), o „dabar“ – 2026-12-01 09:00.
public class RezervacijuTestai
{
    private const int ServisasA = 1;          // Auto Ratas, Vilnius: 08:00–17:00, kas 30 min.
    private const int TepaluKeitimasA = 1;    // Variklis → Tepalų keitimas, 60 min.

    private readonly RezervacijuServisas _servisas;

    // Vykdoma prieš KIEKVIENĄ testą: nauja DB ir servisas Auto Ratas.
    public RezervacijuTestai()
    {
        _servisas = new RezervacijuServisas(NaujaBaze(), ServisasA, Dabar);
    }

    // ĮPRASTAS ATVEJIS.
    // Klientas rezervuoja laisvą laiką 11:00. Tikrina, ar sukuriama patvirtinta
    // rezervacija 11:00–12:00 ir ar 11:00 po to nebėra tarp laisvų laikų (t. y. įrašyta į DB).
    [Fact]
    public void IprastasAtvejis_SukuriamaRezervacija11iki12()
    {
        Rezervacija r = _servisas.Rezervuoti("ABC123", TepaluKeitimasA, Laikas(11));

        Assert.Equal(Laikas(11), r.Pradzia);
        Assert.Equal(Laikas(12), r.Pabaiga);
        Assert.Equal("patvirtinta", r.Busena);
        Assert.DoesNotContain(Laikas(11), _servisas.LaisviLaikai(TepaluKeitimasA, Diena));
    }

    // KONFLIKTAS.
    // Klientas bando rezervuoti užimtą 10:30 (persidengia su 10:00–11:00).
    // Tikrina, ar išmetama klaida, ar pasiūlomi 3 artimiausi laisvi laikai (09:00, 11:00, 11:30)
    // ir ar į DB nieko neįrašyta (rezervacijų skaičius nepasikeitė).
    [Fact]
    public void Konfliktas_UzimtasLaikas_SiulomiArtimiausiLaikaiIrNiekoNeirasoma()
    {
        int kiekBuvo = _servisas.GautiRezervacijas().Count;

        var klaida = Assert.Throws<RezervacijosKlaida>(
            () => _servisas.Rezervuoti("KLM456", TepaluKeitimasA, Laikas(10, 30)));

        Assert.Equal(new List<DateTime> { Laikas(9), Laikas(11), Laikas(11, 30) }, klaida.SiulomiLaikai);
        Assert.Equal(kiekBuvo, _servisas.GautiRezervacijas().Count);
    }

    // KLAIDA.
    // Klientas bando rezervuoti 16:30 – darbas netelpa į darbo laiką.
    // Tikrina, ar išmetama klaida su žodžiu „netelpa“ ir ar NĖRA siūlomų laikų
    // (pasiūlymai būna tik tada, kai laikas užimtas).
    [Fact]
    public void Klaida_DarbasNetelpaIDarboLaika()
    {
        var klaida = Assert.Throws<RezervacijosKlaida>(
            () => _servisas.Rezervuoti("KLM456", TepaluKeitimasA, Laikas(16, 30)));

        Assert.Contains("netelpa", klaida.Message);
        Assert.Empty(klaida.SiulomiLaikai);
    }

    // ATŠAUKTA REZERVACIJA.
    // 15:00–16:00 pavyzdiniuose duomenyse yra atšaukta. Tikrina, ar tą laiką galima
    // rezervuoti iš naujo (atšaukta rezervacija laiko neužima).
    [Fact]
    public void AtsauktaRezervacija_NeuzimaLaiko()
    {
        Rezervacija r = _servisas.Rezervuoti("KLM456", TepaluKeitimasA, Laikas(15));

        Assert.Equal(Laikas(16), r.Pabaiga);
    }

    // 5 DARBO DIENOS (meniu „Laisvi laikai“ paspaudus Enter).
    // „Dabar“ – 2026-12-01 (antradienis). Tikrina, ar grąžinamos 5 darbo dienos
    // ir praleidžiamas savaitgalis (12-05 šeštadienis ir 12-06 sekmadienis).
    [Fact]
    public void ArtimiausiosPenkiosDienos_PraleidziamasSavaitgalis()
    {
        var dienos = _servisas.ArtimiausiosDarboDienos(5);

        var tiketasi = new List<DateTime>
        {
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 2), new DateTime(2026, 12, 3),
            new DateTime(2026, 12, 4), new DateTime(2026, 12, 7)
        };
        Assert.Equal(tiketasi, dienos);
    }
}