using Autoservisas.Duomenys;
using Autoservisas.Logika;
using Autoservisas.Paslaugos;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Swagger – naršyklės puslapis API išbandyti
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Kad lietuviškos raidės atsakymuose būtų rodomos normaliai, o ne kodais
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

// Konfigūracija: DB failas imamas iš aplinkos kintamojo DB_FAILAS
string dbFailas = builder.Configuration["DB_FAILAS"] ?? "autoservisas.db";
var db = new DuomenuBaze(dbFailas);
if (!File.Exists(dbFailas))
    db.SukurtiIrUzpildyti(LaikuSkaiciuokle.KitaDarboDiena(DateTime.Today));

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();

// Rolės:
//   klientas    – automobilio savininkas: renkasi servisą, rezervuoja, mato ir atšaukia TIK SAVO rezervacijas;
//   darbuotojas – priklauso vienam servisui: mato ir atšaukia visas SAVO SERVISO rezervacijas, keičia serviso žingsnį.

// ========== 1. VIEŠI VEIKSMAI (prisijungti nereikia) ==========

app.MapGet("/miestai", () => db.GautiMiestus());

app.MapGet("/miestai/{miestoId}/servisai", (int miestoId) => db.GautiServisus(miestoId));

app.MapGet("/servisai/{servisoId}", (int servisoId) =>
{
    Servisas? servisas = db.GautiServisa(servisoId);
    if (servisas == null)
        return Results.NotFound(new { klaida = $"Servisas #{servisoId} nerastas." });
    return Results.Ok(servisas);
});

// Kaip II etapo meniu „Atliekami darbai“: darbai sugrupuoti pagal kategoriją
app.MapGet("/servisai/{servisoId}/darbai", (int servisoId) =>
{
    try
    {
        var servisas = new RezervacijuServisas(db, servisoId);
        // Kategorija → jos darbai, pvz. "Variklis": [Tepalų keitimas, Variklio diagnostika, ...]
        var grupes = new Dictionary<string, List<DarboTipas>>();
        foreach (string kategorija in servisas.GautiKategorijas())
            grupes[kategorija] = servisas.GautiDarbus(kategorija);

        return Results.Ok(grupes);
    }
    catch (RezervacijosKlaida k)
    {
        return Klaida(k);
    }
});

// Kaip II etapo meniu „Laisvi laikai“: nurodžius datą – tos dienos laikai,
// nenurodžius – 5 artimiausios darbo dienos.
app.MapGet("/servisai/{servisoId}/laisvi-laikai", (int servisoId, DateTime? data) =>
{
    try
    {
        var servisas = new RezervacijuServisas(db, servisoId);

        List<DateTime> dienos;
        if (data != null)
            dienos = new List<DateTime> { data.Value.Date };
        else
            dienos = servisas.ArtimiausiosDarboDienos(5);

        // Diena → jos laisvi laikai, pvz. "2026-12-08": ["08:00", "08:30", ...]
        var atsakymas = new Dictionary<string, List<string>>();
        foreach (DateTime diena in dienos)
            atsakymas[diena.ToString("yyyy-MM-dd")] = LaikuTekstai(servisas.LaisviLaikai(diena));

        return Results.Ok(atsakymas);
    }
    catch (RezervacijosKlaida k)
    {
        return Klaida(k);
    }
});

// ========== 2. PRISIJUNGIMAS ==========

app.MapPost("/prisijungti", (PrisijungimoDuomenys duomenys) =>
{
    string? raktas = db.Prisijungti(duomenys.Vardas, duomenys.Slaptazodis);
    if (raktas == null)
        return Results.Json(new { klaida = "Neteisingas vardas arba slaptažodis." }, statusCode: 401);

    Naudotojas naudotojas = db.GautiNaudotojaPagalRakta(raktas)!;
    return Results.Ok(new { raktas, naudotojas.Vardas, naudotojas.ServisoId, naudotojas.Role });
});

// Naujo kliento paskyra. Darbuotojo per čia sukurti negalima – rolė visada „klientas“.
app.MapPost("/registruotis", (PrisijungimoDuomenys duomenys) =>
{
    if (string.IsNullOrWhiteSpace(duomenys.Vardas) || string.IsNullOrWhiteSpace(duomenys.Slaptazodis)
        || duomenys.Slaptazodis.Length < 6)
        return Results.BadRequest(new { klaida = "Įrašyk vardą ir bent 6 simbolių slaptažodį." });

    if (!db.RegistruotiKlienta(duomenys.Vardas, duomenys.Slaptazodis))
        return Results.BadRequest(new { klaida = "Toks vardas jau užimtas." });

    return Results.Ok(new { pranesimas = "Paskyra sukurta. Dabar prisijunk per /prisijungti." });
});

// ========== 3. KLIENTO VEIKSMAI (rolė „klientas“) ==========
// Klientas pats pasirenka servisą (kaip I etapo scenarijuje), bet mato tik SAVO rezervacijas.

app.MapPost("/servisai/{servisoId}/rezervacijos", ([FromHeader(Name = "Raktas")] string? raktas, int servisoId, NaujaRezervacija nauja) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    if (!Teises.YraKlientas(naudotojas))
        return Draudziama("Šį veiksmą gali atlikti tik klientas.");

    try
    {
        var servisas = new RezervacijuServisas(db, servisoId);
        Rezervacija r = servisas.Rezervuoti(nauja.AutomobilioNr, nauja.DarboTipoId, nauja.Pradzia, naudotojas.Id);
        return Results.Ok(r);
    }
    catch (RezervacijosKlaida k)
    {
        return Klaida(k);
    }
});

app.MapGet("/mano-rezervacijos", ([FromHeader(Name = "Raktas")] string? raktas) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    if (!Teises.YraKlientas(naudotojas))
        return Draudziama("Šį veiksmą gali atlikti tik klientas.");

    var kliento = new KlientoRezervacijos(db, naudotojas.Id);
    return Results.Ok(kliento.GautiRezervacijas());
});

app.MapPost("/mano-rezervacijos/{id}/atsaukti", ([FromHeader(Name = "Raktas")] string? raktas, int id) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    if (!Teises.YraKlientas(naudotojas))
        return Draudziama("Šį veiksmą gali atlikti tik klientas.");

    try
    {
        var kliento = new KlientoRezervacijos(db, naudotojas.Id);
        kliento.Atsaukti(id);
        return Results.Ok(new { pranesimas = $"Rezervacija #{id} atšaukta." });
    }
    catch (RezervacijosKlaida k)
    {
        return Klaida(k);
    }
});

// ========== 4. SERVISO DARBUOTOJO VEIKSMAI (rolė „darbuotojas“) ==========
// Servisas imamas IŠ PRISIJUNGUSIO NAUDOTOJO, o ne iš užklausos – todėl kito serviso duomenų pasiekti negalima.

app.MapGet("/servisas", ([FromHeader(Name = "Raktas")] string? raktas) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    RezervacijuServisas? servisas = DarbuotojoServisas(naudotojas);
    if (servisas == null)
        return Draudziama("Šį veiksmą gali atlikti tik serviso darbuotojas.");

    return Results.Ok(servisas.Servisas);
});

app.MapGet("/darbai", ([FromHeader(Name = "Raktas")] string? raktas) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    RezervacijuServisas? servisas = DarbuotojoServisas(naudotojas);
    if (servisas == null)
        return Draudziama("Šį veiksmą gali atlikti tik serviso darbuotojas.");

    return Results.Ok(servisas.GautiDarbus());
});

app.MapGet("/laisvi-laikai", ([FromHeader(Name = "Raktas")] string? raktas, DateTime data) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    RezervacijuServisas? servisas = DarbuotojoServisas(naudotojas);
    if (servisas == null)
        return Draudziama("Šį veiksmą gali atlikti tik serviso darbuotojas.");

    return Results.Ok(LaikuTekstai(servisas.LaisviLaikai(data)));
});

app.MapGet("/rezervacijos", ([FromHeader(Name = "Raktas")] string? raktas) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    RezervacijuServisas? servisas = DarbuotojoServisas(naudotojas);
    if (servisas == null)
        return Draudziama("Šį veiksmą gali atlikti tik serviso darbuotojas.");

    return Results.Ok(servisas.GautiRezervacijas());
});

// Darbuotojas įrašo rezervaciją už klientą, kuris paskambino telefonu (KlientoId = null)
app.MapPost("/rezervacijos", ([FromHeader(Name = "Raktas")] string? raktas, NaujaRezervacija nauja) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    RezervacijuServisas? servisas = DarbuotojoServisas(naudotojas);
    if (servisas == null)
        return Draudziama("Šį veiksmą gali atlikti tik serviso darbuotojas.");

    try
    {
        Rezervacija r = servisas.Rezervuoti(nauja.AutomobilioNr, nauja.DarboTipoId, nauja.Pradzia);
        return Results.Ok(r);
    }
    catch (RezervacijosKlaida k)
    {
        return Klaida(k);
    }
});

app.MapPost("/rezervacijos/{id}/atsaukti", ([FromHeader(Name = "Raktas")] string? raktas, int id) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    RezervacijuServisas? servisas = DarbuotojoServisas(naudotojas);
    if (servisas == null)
        return Draudziama("Šį veiksmą gali atlikti tik serviso darbuotojas.");

    try
    {
        servisas.Atsaukti(id);
        return Results.Ok(new { pranesimas = $"Rezervacija #{id} atšaukta." });
    }
    catch (RezervacijosKlaida k)
    {
        return Klaida(k);
    }
});

// Serviso nustatymas: kas kiek minučių klientams siūlomi laikai (15, 30 arba 60).
// Klientas jo keisti negali – gaus 403.
app.MapPut("/servisas/zingsnis", ([FromHeader(Name = "Raktas")] string? raktas, int zingsnisMin) =>
{
    Naudotojas? naudotojas = KasPrisijunges(raktas);
    if (naudotojas == null)
        return Neprisijunges();
    RezervacijuServisas? servisas = DarbuotojoServisas(naudotojas);
    if (servisas == null)
        return Draudziama("Šį veiksmą gali atlikti tik serviso darbuotojas.");

    try
    {
        servisas.PakeistiZingsni(zingsnisMin);
        return Results.Ok(new { pranesimas = $"Servise „{servisas.Servisas.Pavadinimas}“ laikai dabar rodomi kas {zingsnisMin} min." });
    }
    catch (RezervacijosKlaida k)
    {
        return Klaida(k);
    }
});

// ========== 5. SVEIKATOS PATIKRINIMAS ==========
// Atsako „veikia“, jei serveris gyvas. Naudojama patikimumo teste.
app.MapGet("/sveikata", () => Results.Ok(new { busena = "veikia" }));

app.Run();

// ========== PAGALBINĖS FUNKCIJOS ==========

// Pagal raktą suranda prisijungusį naudotoją. Jei rakto nėra arba jis neteisingas – null.
Naudotojas? KasPrisijunges(string? raktas)
{
    if (string.IsNullOrWhiteSpace(raktas))
        return null;
    return db.GautiNaudotojaPagalRakta(raktas);
}

// Prisijungusio darbuotojo servisas.
// Jei naudotojas yra klientas (jis nepriklauso servisui) – null.
RezervacijuServisas? DarbuotojoServisas(Naudotojas naudotojas)
{
    if (!Teises.YraDarbuotojas(naudotojas) || naudotojas.ServisoId == null)
        return null;
    return new RezervacijuServisas(db, naudotojas.ServisoId.Value);
}

IResult Neprisijunges()
{
    return Results.Json(new { klaida = "Reikia prisijungti: įrašyk raktą į laukelį Raktas." }, statusCode: 401);
}

// 403 – naudotojas žinomas, bet jo rolei šis veiksmas draudžiamas
IResult Draudziama(string pranesimas)
{
    return Results.Json(new { klaida = pranesimas }, statusCode: 403);
}

// RezervacijosKlaida → atsakymas 400 su klaidos tekstu ir siūlomais laikais
IResult Klaida(RezervacijosKlaida k)
{
    var siulomi = new List<string>();
    foreach (DateTime laikas in k.SiulomiLaikai)
        siulomi.Add(laikas.ToString("yyyy-MM-dd HH:mm"));

    return Results.BadRequest(new { klaida = k.Message, siulomiLaikai = siulomi });
}

// Laikų sąrašą paverčia tekstais, pvz. 08:00, 08:30
List<string> LaikuTekstai(List<DateTime> laikai)
{
    var tekstai = new List<string>();
    foreach (DateTime laikas in laikai)
        tekstai.Add(laikas.ToString("HH:mm"));
    return tekstai;
}

// Ką klientas siunčia užklausos turinyje (JSON)
record PrisijungimoDuomenys(string Vardas, string Slaptazodis);
record NaujaRezervacija(string AutomobilioNr, int DarboTipoId, DateTime Pradzia);