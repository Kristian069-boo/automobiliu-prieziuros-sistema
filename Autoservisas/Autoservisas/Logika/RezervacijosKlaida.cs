using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Autoservisas.Logika;

// Klaida, kai rezervuoti negalima.
// Jei laikas užimtas, kartu grąžinami siūlomi kiti laisvi laikai.
public class RezervacijosKlaida : Exception
{
    public List<DateTime> SiulomiLaikai { get; }

    public RezervacijosKlaida(string pranesimas, List<DateTime>? siulomiLaikai = null)
        : base(pranesimas)
    {
        SiulomiLaikai = siulomiLaikai ?? new List<DateTime>();
    }
}