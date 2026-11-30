using Autoservisas.Duomenys;

namespace Autoservisas.Testai;

public static class TestuDuomenys
{
    public static readonly DateTime Diena = new DateTime(2026, 12, 3);        // ketvirtadienis
    public static readonly DateTime Dabar = new DateTime(2026, 12, 1, 9, 0, 0);

    // Kiekvienas testas gauna savo naują DB failą, kad testai vienas kitam netrukdytų.
    public static DuomenuBaze NaujaBaze()
    {
        string failas = Path.Combine(Path.GetTempPath(), $"autoservisas_test_{Guid.NewGuid()}.db");
        var db = new DuomenuBaze(failas);
        db.SukurtiIrUzpildyti(Diena);
        return db;
    }

    // Laikas demo dieną, pvz. Laikas(10, 30) = 2026-12-03 10:30
    public static DateTime Laikas(int valanda, int minute = 0)
    {
        return Diena.AddHours(valanda).AddMinutes(minute);
    }
}
