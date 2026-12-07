namespace Autoservisas.Logika;

// Miestas
public class Miestas
{
    public int Id { get; set; }
    public string Pavadinimas { get; set; } = "";
}

// Autoservisas
public class Servisas
{
    public int Id { get; set; }
    public int MiestoId { get; set; }
    public string Pavadinimas { get; set; } = "";
    public string Adresas { get; set; } = "";
    public TimeSpan DarboPradzia { get; set; }   // pvz. 08:00
    public TimeSpan DarboPabaiga { get; set; }   // pvz. 17:00
    public int ZingsnisMin { get; set; }          // kas kiek minučių siūlomi laikai, pvz. 30
}

// Darbas, kurį atlieka servisas, pvz. kategorija "Variklis", darbas "Tepalų keitimas", 60 min.
public class DarboTipas
{
    public int Id { get; set; }
    public int ServisoId { get; set; }
    public string Kategorija { get; set; } = "";
    public string Pavadinimas { get; set; } = "";
    public int TrukmeMin { get; set; }
}

// Kliento rezervacija.
public class Rezervacija
{
    public int Id { get; set; }
    public int ServisoId { get; set; }
    public string AutomobilioNr { get; set; } = "";
    public string Darbas { get; set; } = "";
    public DateTime Pradzia { get; set; }
    public DateTime Pabaiga { get; set; }
    public string Busena { get; set; } = "patvirtinta";   // "patvirtinta" arba "atsaukta"

    public int? KlientoId { get; set; }                   // kuris klientas rezervavo (null – įrašė darbuotojas)
}

// Naudotojas, kuris prisijungia prie sistemos
public class Naudotojas
{
    public int Id { get; set; }
    public string Vardas { get; set; } = "";
    public int? ServisoId { get; set; }                // darbuotojo servisas; klientui – null (nepriklauso servisui)
    public string Role { get; set; } = "";             // "klientas" arba "darbuotojas"
}