using Autoservisas.Duomenys;
using Autoservisas.Logika;

namespace Autoservisas.Paslaugos;

// Vieno KLIENTO (automobilio savininko) rezervacijos visuose servisuose.
// Klientas mato ir atšaukia tik tas rezervacijas, kurias sukūrė pats.
public class KlientoRezervacijos
{
    private readonly DuomenuBaze _db;
    private readonly int _klientoId;

    public KlientoRezervacijos(DuomenuBaze db, int klientoId)
    {
        _db = db;
        _klientoId = klientoId;
    }

    public List<Rezervacija> GautiRezervacijas()
    {
        return _db.GautiKlientoRezervacijas(_klientoId);
    }

    public void Atsaukti(int rezervacijosId)
    {
        // Ieškoma tik tarp ŠIO kliento rezervacijų – svetima rezervacija bus "nerasta"
        Rezervacija r = _db.GautiKlientoRezervacija(_klientoId, rezervacijosId)
                        ?? throw new RezervacijosKlaida($"Rezervacija #{rezervacijosId} tarp jūsų rezervacijų nerasta.");

        // Atšaukiama per to serviso RezervacijuServisas (ten patikrinama, ar dar neatšaukta)
        var servisas = new RezervacijuServisas(_db, r.ServisoId);
        servisas.Atsaukti(rezervacijosId);
    }
}