using Autoservisas.Duomenys;
using Autoservisas.Logika;
using Xunit;
using static Autoservisas.Testai.TestuDuomenys;

namespace Autoservisas.Testai;

// Prisijungimo ir rolių testai
public class PrisijungimoTestai
{
    private readonly DuomenuBaze _db = NaujaBaze();

    private Naudotojas Prisijungti(string vardas, string slaptazodis)
    {
        string raktas = _db.Prisijungti(vardas, slaptazodis)!;
        return _db.GautiNaudotojaPagalRakta(raktas)!;
    }

    // TEISINGAS PRISIJUNGIMAS.
    // darbuotojas1 su teisingu slaptažodžiu gauna raktą, o pagal raktą randamas
    // naudotojas, priklausantis servisui Nr. 1, su role „darbuotojas“.
    [Fact]
    public void TeisingasPrisijungimas_GrazinaRakta()
    {
        string? raktas = _db.Prisijungti("darbuotojas1", "darbas123");

        Assert.NotNull(raktas);
        Naudotojas? naudotojas = _db.GautiNaudotojaPagalRakta(raktas!);
        Assert.NotNull(naudotojas);
        Assert.Equal(1, naudotojas!.ServisoId);
        Assert.Equal("darbuotojas", naudotojas.Role);
    }

    // NETEISINGAS SLAPTAŽODIS.
    // Su blogu slaptažodžiu rakto negaunama.
    [Fact]
    public void NeteisingasSlaptazodis_RaktoNera()
    {
        Assert.Null(_db.Prisijungti("darbuotojas1", "blogas"));
    }

    // STATELESS.
    // Raktas gautas per vieną DuomenuBaze objektą, o tikrinamas per KITĄ (lyg serveris būtų perkrautas).
    // Veikia, nes raktas saugomas duomenų bazėje, o ne programos atmintyje.
    [Fact]
    public void RaktasVeikiaIrPoServerioPerkrovimo()
    {
        string failas = Path.Combine(Path.GetTempPath(), $"autoservisas_test_{Guid.NewGuid()}.db");
        var pirmasServeris = new DuomenuBaze(failas);
        pirmasServeris.SukurtiIrUzpildyti(Diena);

        string raktas = pirmasServeris.Prisijungti("darbuotojas2", "darbas123")!;

        var antrasServeris = new DuomenuBaze(failas);
        Naudotojas? naudotojas = antrasServeris.GautiNaudotojaPagalRakta(raktas);
        Assert.NotNull(naudotojas);
        Assert.Equal(2, naudotojas!.ServisoId);
    }
}