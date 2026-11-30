using Autoservisas.Duomenys;
using Autoservisas.Logika;

namespace Autoservisas.Paslaugos;

// Rezervacijų veiksmai VIENO serviso vardu.
public class RezervacijuServisas
{
    private readonly DuomenuBaze _db;
    private readonly DateTime? _fiksuotasLaikas;   // testams; programoje – null (naudojamas tikras laikas)

    public Servisas Servisas { get; }

    public RezervacijuServisas(DuomenuBaze db, int servisoId, DateTime? fiksuotasLaikas = null)
    {
        _db = db;
        _fiksuotasLaikas = fiksuotasLaikas;
        Servisas = db.GautiServisa(servisoId)
                   ?? throw new RezervacijosKlaida($"Servisas #{servisoId} nerastas.");
    }

    private DateTime Dabar => _fiksuotasLaikas ?? DateTime.Now;

    public List<DarboTipas> GautiDarbus() => _db.GautiDarboTipus(Servisas.Id);

    // Darbų kategorijos (pvz. Variklis, Elektrika) ta tvarka, kuria jos yra DB.
    public List<string> GautiKategorijas()
    {
        return GautiDarbus().Select(d => d.Kategorija).Distinct().ToList();
    }

    public List<DarboTipas> GautiDarbus(string kategorija)
    {
        return GautiDarbus().Where(d => d.Kategorija == kategorija).ToList();
    }

    public List<Rezervacija> GautiRezervacijas() => _db.GautiRezervacijas(Servisas.Id);

    public Rezervacija GautiRezervacija(int rezervacijosId)
    {
        return _db.GautiRezervacija(Servisas.Id, rezervacijosId)
               ?? throw new RezervacijosKlaida($"Rezervacija #{rezervacijosId} šiame servise nerasta.");
    }

    // Laisvi pradžios laikai konkrečiam darbui vieną dieną (naudojama rezervuojant).
    public List<DateTime> LaisviLaikai(int darboTipoId, DateTime diena)
    {
        DarboTipas darbas = RastiDarba(darboTipoId);
        return LaikuSkaiciuokle.RastiLaisvusLaikus(diena, darbas.TrukmeMin, Servisas, GautiRezervacijas(), Dabar);
    }

    // Kada servisas laisvas tą dieną, nepriklausomai nuo darbo:
    // visi laisvi laikai kas žingsnį (pvz. 08:00, 08:30, 09:00 ...).
    public List<DateTime> LaisviLaikai(DateTime diena)
    {
        return LaikuSkaiciuokle.RastiLaisvusLaikus(diena, Servisas.ZingsnisMin, Servisas, GautiRezervacijas(), Dabar);
    }

    // Kelios artimiausios darbo dienos, pradedant nuo šiandien (savaitgaliai praleidžiami).
    public List<DateTime> ArtimiausiosDarboDienos(int kiek)
    {
        var dienos = new List<DateTime>();
        DateTime diena = Dabar.Date;
        if (!LaikuSkaiciuokle.ArDarboDiena(diena))
            diena = LaikuSkaiciuokle.KitaDarboDiena(diena);

        while (dienos.Count < kiek)
        {
            dienos.Add(diena);
            diena = LaikuSkaiciuokle.KitaDarboDiena(diena);
        }
        return dienos;
    }

    public Rezervacija Rezervuoti(string automobilioNr, int darboTipoId, DateTime pradzia)
    {
        if (string.IsNullOrWhiteSpace(automobilioNr))
            throw new RezervacijosKlaida("Nenurodytas automobilio numeris.");

        DarboTipas darbas = RastiDarba(darboTipoId);
        List<Rezervacija> rezervacijos = GautiRezervacijas();
        DateTime pabaiga = pradzia.AddMinutes(darbas.TrukmeMin);

        // Dar kartą patikriname laiką tomis pačiomis taisyklėmis, kaip ir laisvų laikų sąraše
        string? klaida = LaikuSkaiciuokle.PatikrintiLaika(pradzia, darbas.TrukmeMin, Servisas, rezervacijos, Dabar);
        if (klaida != null)
        {
            // Konfliktas: laikas užimtas – pasiūlome artimiausius laisvus laikus
            if (LaikuSkaiciuokle.ArUzimta(pradzia, pabaiga, rezervacijos))
            {
                var siulomi = LaikuSkaiciuokle.ArtimiausiLaisviLaikai(pradzia, darbas.TrukmeMin, Servisas, rezervacijos, Dabar);
                throw new RezervacijosKlaida(klaida, siulomi);
            }
            throw new RezervacijosKlaida(klaida);
        }

        var nauja = new Rezervacija
        {
            ServisoId = Servisas.Id,
            AutomobilioNr = automobilioNr.Trim().ToUpper(),
            Darbas = darbas.Pavadinimas,
            Pradzia = pradzia,
            Pabaiga = pabaiga,
            Busena = "patvirtinta"
        };
        nauja.Id = _db.PridetiRezervacija(nauja);
        return nauja;
    }

    public void Atsaukti(int rezervacijosId)
    {
        Rezervacija r = GautiRezervacija(rezervacijosId);   // jei kito serviso – klaida "nerasta"
        if (r.Busena == "atsaukta")
            throw new RezervacijosKlaida($"Rezervacija #{rezervacijosId} jau atšaukta.");
        _db.PakeistiBusena(Servisas.Id, rezervacijosId, "atsaukta");
    }

    // Darbo tipas ieškomas tik tarp ŠIO serviso darbų
    private DarboTipas RastiDarba(int darboTipoId)
    {
        foreach (var d in GautiDarbus())
        {
            if (d.Id == darboTipoId)
                return d;
        }
        throw new RezervacijosKlaida($"Darbas #{darboTipoId} šiame servise nerastas.");
    }
}
