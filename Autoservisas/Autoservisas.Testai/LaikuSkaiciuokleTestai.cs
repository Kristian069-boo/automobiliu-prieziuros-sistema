using Autoservisas.Logika;
using Xunit;
using static Autoservisas.Testai.TestuDuomenys;

namespace Autoservisas.Testai;

// servisas dirba 08:00–17:00, žingsnis 30 min.;
// rezervacijos: 10:00–11:00 (patvirtinta), 13:00–14:30 (patvirtinta), 15:00–16:00 (atšaukta).
public class LaikuSkaiciuokleTestai
{
    private readonly Servisas _servisas = new Servisas
    {
        Id = 1,
        Pavadinimas = "Servisas A",
        DarboPradzia = new TimeSpan(8, 0, 0),
        DarboPabaiga = new TimeSpan(17, 0, 0),
        ZingsnisMin = 30
    };

    private readonly List<Rezervacija> _rezervacijos = new List<Rezervacija>
    {
        new Rezervacija { Pradzia = Laikas(10), Pabaiga = Laikas(11), Busena = "patvirtinta" },
        new Rezervacija { Pradzia = Laikas(13), Pabaiga = Laikas(14, 30), Busena = "patvirtinta" },
        new Rezervacija { Pradzia = Laikas(15), Pabaiga = Laikas(16), Busena = "atsaukta" }
    };

    // RIBINIS ATVEJIS
    // Tikrina, ar 60 min. darbui sistema grąžina TIKSLIAI tuos 10 laisvų laikų,
    // 15:00 rodomas (rezervacija atšaukta), 16:00 – paskutinis, 16:30 nerodomas.
    [Fact]
    public void RibinisAtvejis_GrazinaTiksluLaisvuLaikuSarasa()
    {
        var laisvi = LaikuSkaiciuokle.RastiLaisvusLaikus(Diena, 60, _servisas, _rezervacijos, Dabar);

        var tiketasi = new List<DateTime>
        {
            Laikas(8), Laikas(8, 30), Laikas(9), Laikas(11), Laikas(11, 30),
            Laikas(12), Laikas(14, 30), Laikas(15), Laikas(15, 30), Laikas(16)
        };
        Assert.Equal(tiketasi, laisvi);
    }

    // MENIU „LAISVI LAIKAI“.
    // Tikrina, ar laisvi laikai be darbo (kas 30 min.) skaičiuojami teisingai:
    // užimti 10:00–11:00 ir 13:00–14:30 nerodomi, o atšaukta 15:00–16:00 laiko neužima.
    [Fact]
    public void LaisviLaikaiBeDarbo_KasZingsniIrAtsauktaRezervacijaNeuzimaLaiko()
    {
        var laisvi = LaikuSkaiciuokle.RastiLaisvusLaikus(Diena, _servisas.ZingsnisMin, _servisas, _rezervacijos, Dabar);

        var tiketasi = new List<DateTime>
        {
            Laikas(8), Laikas(8, 30), Laikas(9), Laikas(9, 30),
            Laikas(11), Laikas(11, 30), Laikas(12), Laikas(12, 30),
            Laikas(14, 30), Laikas(15), Laikas(15, 30), Laikas(16), Laikas(16, 30)
        };
        Assert.Equal(tiketasi, laisvi);
    }

    // KLAIDOS ATVEJIS (darbo laiko taisyklė).
    // Tikrina, ar 16:30 atmetamas: 60 min. darbas baigtųsi 17:30, o servisas dirba iki 17:00.
    [Fact]
    public void Laikas1630_Netinka_NesDarbasBaigtusi1730()
    {
        string? klaida = LaikuSkaiciuokle.PatikrintiLaika(Laikas(16, 30), 60, _servisas, _rezervacijos, Dabar);

        Assert.NotNull(klaida);
        Assert.Contains("17:30", klaida);
    }

    // PERSIDENGIMO FORMULĖ.
    // Tikrina, ar laikai, kurie tik liečiasi (10–11 ir 11–12), NEpersidengia,
    // o laikai, kurie susikerta (10–11 ir 10:30–11:30), persidengia.
    [Fact]
    public void Persidengia_KaiLaikaiTikLieciasi_GrazinaFalse()
    {
        Assert.False(LaikuSkaiciuokle.Persidengia(Laikas(10), Laikas(11), Laikas(11), Laikas(12)));
        Assert.True(LaikuSkaiciuokle.Persidengia(Laikas(10), Laikas(11), Laikas(10, 30), Laikas(11, 30)));
    }
}