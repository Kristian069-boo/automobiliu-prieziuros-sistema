namespace Autoservisas.Logika;

public static class LaikuSkaiciuokle
{
    // Du laikai persidengia, jei pirmas prasideda anksčiau, nei baigiasi antras,
    // ir antras prasideda anksčiau, nei baigiasi pirmas.
    // Pvz. 10:00–11:00 ir 11:00–12:00 NEpersidengia (tik liečiasi).
    public static bool Persidengia(DateTime pradzia1, DateTime pabaiga1, DateTime pradzia2, DateTime pabaiga2)
    {
        return pradzia1 < pabaiga2 && pradzia2 < pabaiga1;
    }

    // Servisai dirba pirmadieniais–penktadieniais.
    public static bool ArDarboDiena(DateTime diena)
    {
        return diena.DayOfWeek != DayOfWeek.Saturday && diena.DayOfWeek != DayOfWeek.Sunday;
    }

    // Kita darbo diena po nurodytos dienos (praleidžia savaitgalį).
    public static DateTime KitaDarboDiena(DateTime diena)
    {
        DateTime kita = diena.Date.AddDays(1);
        while (!ArDarboDiena(kita))
            kita = kita.AddDays(1);
        return kita;
    }

    // Ar laikas persidengia su kokia nors PATVIRTINTA rezervacija.
    // Atšauktos rezervacijos laiko neužima.
    public static bool ArUzimta(DateTime pradzia, DateTime pabaiga, List<Rezervacija> rezervacijos)
    {
        foreach (var r in rezervacijos)
        {
            if (r.Busena == "patvirtinta" && Persidengia(pradzia, pabaiga, r.Pradzia, r.Pabaiga))
                return true;
        }
        return false;
    }

    // Patikrina vieną laiką pagal visas taisykles.
    // Grąžina klaidos tekstą arba null, jei laikas tinka.
    public static string? PatikrintiLaika(DateTime pradzia, int trukmeMin, Servisas servisas,
                                          List<Rezervacija> rezervacijos, DateTime dabar)
    {
        DateTime pabaiga = pradzia.AddMinutes(trukmeMin);
        DateTime darboPradzia = pradzia.Date + servisas.DarboPradzia;
        DateTime darboPabaiga = pradzia.Date + servisas.DarboPabaiga;

        // 1 taisyklė: laikas turi būti ateityje
        if (pradzia <= dabar)
            return "Šis laikas jau praėjo.";

        // 2 taisyklė: savaitgalį servisas nedirba
        if (!ArDarboDiena(pradzia))
            return "Savaitgalį servisas nedirba.";

        // 3 taisyklė: visas darbas turi tilpti į darbo laiką
        if (pradzia < darboPradzia || pabaiga > darboPabaiga)
            return $"Darbas netelpa į darbo laiką {darboPradzia:HH:mm}–{darboPabaiga:HH:mm} (baigtųsi {pabaiga:HH:mm}).";

        // 4 taisyklė: pradžia turi atitikti žingsnį (pvz., kas 30 min. nuo 08:00)
        int minutesNuoPradzios = (int)(pradzia - darboPradzia).TotalMinutes;
        if (minutesNuoPradzios % servisas.ZingsnisMin != 0)
            return $"Galima rinktis tik kas {servisas.ZingsnisMin} min. nuo {darboPradzia:HH:mm}.";

        // 5 taisyklė: laikas negali būti užimtas
        if (ArUzimta(pradzia, pabaiga, rezervacijos))
            return "Šis laikas jau užimtas.";

        return null;
    }

    // Visi laisvi laikai tą dieną: einame nuo darbo pradžios kas žingsnį
    // ir paliekame tik tuos laikus, kurie tenkina visas taisykles.
    public static List<DateTime> RastiLaisvusLaikus(DateTime diena, int trukmeMin, Servisas servisas,
                                                    List<Rezervacija> rezervacijos, DateTime dabar)
    {
        var laisvi = new List<DateTime>();
        DateTime laikas = diena.Date + servisas.DarboPradzia;
        DateTime darboPabaiga = diena.Date + servisas.DarboPabaiga;

        while (laikas < darboPabaiga)
        {
            if (PatikrintiLaika(laikas, trukmeMin, servisas, rezervacijos, dabar) == null)
                laisvi.Add(laikas);

            laikas = laikas.AddMinutes(servisas.ZingsnisMin);
        }
        return laisvi;
    }

    // 3 laisvi laikai, artimiausi norimam laikui (naudojama, kai norimas laikas užimtas).
    public static List<DateTime> ArtimiausiLaisviLaikai(DateTime norimas, int trukmeMin, Servisas servisas,
                                                        List<Rezervacija> rezervacijos, DateTime dabar)
    {
        var laisvi = RastiLaisvusLaikus(norimas, trukmeMin, servisas, rezervacijos, dabar);

        return laisvi
            .OrderBy(l => Math.Abs((l - norimas).TotalMinutes))  // pagal atstumą iki norimo laiko
            .ThenBy(l => l)                                       // jei atstumas vienodas – ankstesnis
            .Take(3)
            .OrderBy(l => l)                                      // atvaizduojame iš eilės
            .ToList();
    }
}
