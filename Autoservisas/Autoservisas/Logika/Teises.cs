namespace Autoservisas.Logika;

// Kas ką gali daryti sistemoje
public static class Teises
{
    // Klientas – automobilio savininkas: renkasi servisą, rezervuoja, mato ir atšaukia tik SAVO rezervacijas
    public static bool YraKlientas(Naudotojas naudotojas)
    {
        return naudotojas.Role == "klientas";
    }

    // Darbuotojas – priklauso vienam servisui: mato visas SAVO SERVISO rezervacijas ir keičia serviso nustatymą
    public static bool YraDarbuotojas(Naudotojas naudotojas)
    {
        return naudotojas.Role == "darbuotojas";
    }
}