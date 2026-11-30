using System.Globalization;
using System.Text;
using Autoservisas.Duomenys;
using Autoservisas.Logika;
using Autoservisas.Paslaugos;

Console.OutputEncoding = Encoding.UTF8;

string[] savaitesDienos = { "Sekmadienis", "Pirmadienis", "Antradienis", "Trečiadienis", "Ketvirtadienis", "Penktadienis", "Šeštadienis" };

// Numatyta rezervacijos data – artimiausia darbo diena po šiandienos.
DateTime kitaDarboDiena = LaikuSkaiciuokle.KitaDarboDiena(DateTime.Today);

// Duomenų bazė saugoma faile. Pavyzdiniai duomenys įrašomi tik tada, kai failo dar nėra,
// todėl uždarius programą rezervacijos išlieka.
const string DbFailas = "autoservisas.db";
bool naujaBaze = !File.Exists(DbFailas);
var db = new DuomenuBaze(DbFailas);
if (naujaBaze)
    db.SukurtiIrUzpildyti(kitaDarboDiena);

// ===================== PAGRINDINIS MENIU: MIESTAS =====================

while (true)
{
    Console.WriteLine();
    Antraste("AUTOSERVISŲ REZERVACIJŲ SISTEMA");
    Poskyris("Pasirinkite miestą:");

    var miestai = db.GautiMiestus();
    for (int i = 0; i < miestai.Count; i++)
        MeniuPunktas(i + 1, miestai[i].Pavadinimas);
    int atkurtiNr = miestai.Count + 1;
    MeniuPunktas(atkurtiNr, "Atkurti pavyzdinius duomenis", "ištrina visas naujas rezervacijas");
    MeniuPunktas(0, "Išeiti");

    int pasirinkimas = SkaitytiPasirinkima(atkurtiNr);
    if (pasirinkimas == 0)
        break;

    if (pasirinkimas == atkurtiNr)
    {
        db.SukurtiIrUzpildyti(kitaDarboDiena);
        Sekme("Pavyzdiniai duomenys atkurti.");
        continue;
    }

    PasirinktiServisa(miestai[pasirinkimas - 1]);
}

Info("Viso gero!");

// ===================== SERVISO PASIRINKIMAS =====================

void PasirinktiServisa(Miestas miestas)
{
    while (true)
    {
        Console.WriteLine();
        Antraste($"SERVISAI – {miestas.Pavadinimas.ToUpper()}");

        var servisai = db.GautiServisus(miestas.Id);
        for (int i = 0; i < servisai.Count; i++)
        {
            var s = servisai[i];
            MeniuPunktas(i + 1, s.Pavadinimas, $"{s.Adresas}, pirm.–penkt. {Laikas(s.DarboPradzia)}–{Laikas(s.DarboPabaiga)}");
        }
        MeniuPunktas(0, "Atgal");

        int pasirinkimas = SkaitytiPasirinkima(servisai.Count);
        if (pasirinkimas == 0)
            return;

        ServisoMeniu(new RezervacijuServisas(db, servisai[pasirinkimas - 1].Id));
    }
}

// ===================== SERVISO MENIU =====================

void ServisoMeniu(RezervacijuServisas servisas)
{
    while (true)
    {
        Console.WriteLine();
        Antraste(servisas.Servisas.Pavadinimas.ToUpper());
        Info($"{servisas.Servisas.Adresas} | Darbo laikas: pirm.–penkt. " +
             $"{Laikas(servisas.Servisas.DarboPradzia)}–{Laikas(servisas.Servisas.DarboPabaiga)}");
        Console.WriteLine();
        MeniuPunktas(1, "Laisvi laikai");
        MeniuPunktas(2, "Rezervuoti vizitą");
        MeniuPunktas(3, "Rezervacijų sąrašas");
        MeniuPunktas(4, "Atšaukti rezervaciją");
        MeniuPunktas(5, "Atliekami darbai");
        MeniuPunktas(0, "Atgal (pakeisti servisą)");

        int pasirinkimas = SkaitytiPasirinkima(5);
        if (pasirinkimas == 0)
            return;

        try
        {
            switch (pasirinkimas)
            {
                case 1: RodytiLaisvusLaikus(servisas); break;
                case 2: RezervuotiVizita(servisas); break;
                case 3: RodytiRezervacijas(servisas); break;
                case 4: AtsauktiRezervacija(servisas); break;
                case 5: RodytiDarbus(servisas); break;
            }
        }
        catch (RezervacijosKlaida k)
        {
            Klaida(k.Message);
        }

        Pauze();
    }
}

// ===================== VEIKSMAI =====================

// Kada servisas laisvas: vienai datai arba artimiausioms 5 darbo dienoms.
void RodytiLaisvusLaikus(RezervacijuServisas servisas)
{
    Console.WriteLine();
    Console.Write("  Data (YYYY-MM-DD) arba Enter – artimiausios 5 darbo dienos: ");
    string tekstas = Console.ReadLine() ?? "";

    Poskyris("Kada servisas laisvas:");

    if (string.IsNullOrWhiteSpace(tekstas))
    {
        foreach (DateTime diena in servisas.ArtimiausiosDarboDienos(5))
            SpausdintiDienosLaikus(diena, servisas.LaisviLaikai(diena));
    }
    else
    {
        if (!BandytiSkaitytiData(tekstas, out DateTime diena))
        {
            Klaida("Neteisinga data. Pavyzdys: 2026-12-03");
            return;
        }
        SpausdintiDienosLaikus(diena, servisas.LaisviLaikai(diena));
    }
}

void RezervuotiVizita(RezervacijuServisas servisas)
{
    // 1. Automobilio numeris
    string numeris = "";
    while (numeris == "")
    {
        Console.Write("\n  Automobilio valstybinis numeris: ");
        numeris = (Console.ReadLine() ?? "").Trim();
        if (numeris == "")
            Klaida("Įveskite automobilio numerį.");
    }

    // 2. Darbas
    DarboTipas? darbas = PasirinktiDarba(servisas);
    if (darbas == null)
        return;

    // 3. Data: klausiame tol, kol pasirenkama diena, kurią yra laisvų laikų
    DateTime diena;
    while (true)
    {
        Console.Write($"\n  Data (YYYY-MM-DD, Enter = {kitaDarboDiena:yyyy-MM-dd}, 0 – atšaukti): ");
        string datosTekstas = (Console.ReadLine() ?? "").Trim();

        if (datosTekstas == "0")
            return;

        if (datosTekstas == "")
        {
            diena = kitaDarboDiena;
        }
        else if (!BandytiSkaitytiData(datosTekstas, out diena))
        {
            Klaida("Neteisinga data. Pavyzdys: 2026-12-03");
            continue;
        }

        List<DateTime> laisvi = servisas.LaisviLaikai(darbas.Id, diena);
        Poskyris($"Laisvi pradžios laikai: {darbas.Pavadinimas} ({darbas.TrukmeMin} min.)");
        SpausdintiDienosLaikus(diena, laisvi);

        if (laisvi.Count > 0)
            break;

        Info("Šią dieną laisvų laikų nėra – įveskite kitą datą.");
    }

    // 4. Laikas: jei užimtas ar netinka, galima įvesti kitą
    while (true)
    {
        Console.Write("\n  Pasirinkite laiką (HH:mm) arba 0 – atšaukti: ");
        string laikoTekstas = (Console.ReadLine() ?? "").Trim();

        if (laikoTekstas == "0")
            return;

        if (!TimeSpan.TryParseExact(laikoTekstas, new[] { @"hh\:mm", @"h\:mm" }, CultureInfo.InvariantCulture, out TimeSpan laikas))
        {
            Klaida("Neteisingas laiko formatas. Pavyzdys: 10:30");
            continue;
        }

        try
        {
            Rezervacija r = servisas.Rezervuoti(numeris, darbas.Id, diena.Date + laikas);
            Sekme($"Rezervacija sukurta! Rezervacijos Nr. {r.Id}");
            SpausdintiRezervacijuLentele(new List<Rezervacija> { r });
            return;
        }
        catch (RezervacijosKlaida k)
        {
            Klaida(k.Message);
            if (k.SiulomiLaikai.Count > 0)
                Info("Siūlomi laisvi laikai: " + string.Join(", ", k.SiulomiLaikai.Select(l => l.ToString("HH:mm"))));
            // ciklas tęsiasi – galima įvesti kitą laiką
        }
    }
}

void RodytiRezervacijas(RezervacijuServisas servisas)
{
    Poskyris("Serviso rezervacijos:");
    SpausdintiRezervacijuLentele(servisas.GautiRezervacijas());
}

void AtsauktiRezervacija(RezervacijuServisas servisas)
{
    RodytiRezervacijas(servisas);
    Console.WriteLine();
    int nr = SkaitytiSkaiciu("  Įveskite atšaukiamos rezervacijos Nr.: ");
    servisas.Atsaukti(nr);
    Sekme($"Rezervacija Nr. {nr} atšaukta.");
}

// Visi serviso atliekami darbai, sugrupuoti pagal kategoriją:
// Variklis ir jo darbai, Pavarų dėžė ir jos darbai ir t. t.
void RodytiDarbus(RezervacijuServisas servisas)
{
    Poskyris($"{servisas.Servisas.Pavadinimas} atlieka šiuos darbus:");

    foreach (string kategorija in servisas.GautiKategorijas())
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  " + kategorija.ToUpper());
        Console.ResetColor();

        foreach (DarboTipas darbas in servisas.GautiDarbus(kategorija))
        {
            Console.Write($"    • {darbas.Pavadinimas,-36}");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"{darbas.TrukmeMin} min.");
            Console.ResetColor();
        }
    }
}

// Pirma pasirenkama kategorija (pvz. Variklis), tada konkretus darbas.
DarboTipas? PasirinktiDarba(RezervacijuServisas servisas)
{
    var kategorijos = servisas.GautiKategorijas();
    Poskyris("Pasirinkite darbų kategoriją:");
    for (int i = 0; i < kategorijos.Count; i++)
        MeniuPunktas(i + 1, kategorijos[i]);
    MeniuPunktas(0, "Atgal");

    int k = SkaitytiPasirinkima(kategorijos.Count);
    if (k == 0)
        return null;

    var darbai = servisas.GautiDarbus(kategorijos[k - 1]);
    Poskyris($"{kategorijos[k - 1]} – pasirinkite darbą:");
    for (int i = 0; i < darbai.Count; i++)
        MeniuPunktas(i + 1, darbai[i].Pavadinimas, $"{darbai[i].TrukmeMin} min.");
    MeniuPunktas(0, "Atgal");

    int d = SkaitytiPasirinkima(darbai.Count);
    return d == 0 ? null : darbai[d - 1];
}

// ===================== SPAUSDINIMAS =====================

void SpausdintiDiena(DateTime diena)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.Write($"  {diena:yyyy-MM-dd} {SavaitesDiena(diena),-15}");
    Console.ResetColor();
}

void SpausdintiNieko(DateTime diena)
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine(LaikuSkaiciuokle.ArDarboDiena(diena) ? "laisvų laikų nėra" : "savaitgalis – servisas nedirba");
    Console.ResetColor();
}

// Pvz.: 2026-12-03 Ketvirtadienis  08:00  08:30  09:00 ...
void SpausdintiDienosLaikus(DateTime diena, List<DateTime> laikai)
{
    SpausdintiDiena(diena);
    if (laikai.Count == 0)
    {
        SpausdintiNieko(diena);
        return;
    }

    // Po 9 laikus eilutėje, kad tilptų ekrane
    Console.ForegroundColor = ConsoleColor.Green;
    bool pirmaEilute = true;
    foreach (var eilute in laikai.Chunk(9))
    {
        if (!pirmaEilute)
            Console.Write(new string(' ', 28));
        Console.WriteLine(string.Join("  ", eilute.Select(l => l.ToString("HH:mm"))));
        pirmaEilute = false;
    }
    Console.ResetColor();
}

void SpausdintiRezervacijuLentele(List<Rezervacija> rezervacijos)
{
    if (rezervacijos.Count == 0)
    {
        Info("Rezervacijų nėra.");
        return;
    }

    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine($"  {"Nr.",-5}{"Data",-12}{"Laikas",-14}{"Automobilis",-13}{"Darbas",-34}Būsena");
    Console.WriteLine("  " + new string('─', 88));
    Console.ResetColor();

    foreach (var r in rezervacijos)
    {
        Console.Write($"  {r.Id,-5}{r.Pradzia:yyyy-MM-dd}  {r.Pradzia:HH:mm}–{r.Pabaiga:HH:mm}   {r.AutomobilioNr,-13}{r.Darbas,-34}");
        Console.ForegroundColor = r.Busena == "patvirtinta" ? ConsoleColor.Green : ConsoleColor.DarkGray;
        Console.WriteLine(r.Busena);
        Console.ResetColor();
    }
}

// ===================== MENIU IŠVAIZDA =====================

void Antraste(string tekstas)
{
    string linija = new string('═', tekstas.Length + 4);
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("╔" + linija + "╗");
    Console.WriteLine("║  " + tekstas + "  ║");
    Console.WriteLine("╚" + linija + "╝");
    Console.ResetColor();
}

void Poskyris(string tekstas)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine("  " + tekstas);
    Console.ResetColor();
}

void MeniuPunktas(int nr, string tekstas, string papildomai = "")
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.Write($"  [{nr}] ");
    Console.ResetColor();
    Console.Write(tekstas);
    if (papildomai != "")
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write("  – " + papildomai);
        Console.ResetColor();
    }
    Console.WriteLine();
}

void Sekme(string tekstas)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\n  OK: " + tekstas);
    Console.ResetColor();
}

void Klaida(string tekstas)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("\n  KLAIDA: " + tekstas);
    Console.ResetColor();
}

void Info(string tekstas)
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("  " + tekstas);
    Console.ResetColor();
}

void Pauze()
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.Write("\n  Spauskite Enter, kad tęstumėte...");
    Console.ResetColor();
    Console.ReadLine();
}

// ===================== ĮVESTIS =====================

int SkaitytiPasirinkima(int didziausias)
{
    while (true)
    {
        Console.Write("\n  Pasirinkimas: ");
        if (int.TryParse(Console.ReadLine(), out int p) && p >= 0 && p <= didziausias)
            return p;
        Klaida($"Įveskite skaičių nuo 0 iki {didziausias}.");
    }
}

int SkaitytiSkaiciu(string klausimas)
{
    while (true)
    {
        Console.Write(klausimas);
        if (int.TryParse(Console.ReadLine(), out int skaicius))
            return skaicius;
        Klaida("Įveskite skaičių.");
    }
}

bool BandytiSkaitytiData(string tekstas, out DateTime data)
{
    return DateTime.TryParseExact(tekstas.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out data);
}

string SavaitesDiena(DateTime diena) => savaitesDienos[(int)diena.DayOfWeek];

string Laikas(TimeSpan t) => t.ToString(@"hh\:mm");