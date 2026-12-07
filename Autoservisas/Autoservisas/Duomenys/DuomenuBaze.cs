using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using Autoservisas.Logika;
using Microsoft.Data.Sqlite;

namespace Autoservisas.Duomenys;

// Visas darbas su SQLite duomenų baze.
// SVARBU: kiekviena užklausa apie serviso duomenis turi "WHERE ServisoId = $servisoId",
// todėl vienas servisas negali perskaityti ar pakeisti kito serviso duomenų.
public class DuomenuBaze
{
    private const string DatosFormatas = "yyyy-MM-dd HH:mm";
    private const string ServisoStulpeliai = "Id, MiestoId, Pavadinimas, Adresas, DarboPradzia, DarboPabaiga, ZingsnisMin";
    private const string RezervacijosStulpeliai = "Id, ServisoId, AutomobilioNr, Darbas, Pradzia, Pabaiga, Busena, KlientoId";

    // Darbų sąrašas: kategorija, darbas, trukmė minutėmis ir LYGIS:
    //   1 – pagrindiniai darbai, atliekami visuose servisuose;
    //   2 – papildomi darbai, atliekami Kauno ir Vilniaus servisuose;
    //   3 – sudėtingi darbai, atliekami tik Vilniaus servisuose.
    // Pirmas darbas – tepalų keitimas, todėl serviso Nr. 1 tepalų keitimo Id = 1 (tuo remiasi testai).
    private static readonly (string Kategorija, string Darbas, int TrukmeMin, int Lygis)[] DarbuKatalogas =
    {
        ("Variklis", "Tepalų keitimas", 60, 1),
        ("Variklis", "Variklio diagnostika", 90, 1),
        ("Variklis", "Uždegimo žvakių keitimas", 60, 2),
        ("Variklis", "Aušinimo skysčio keitimas", 60, 2),
        ("Variklis", "Paskirstymo diržo keitimas", 180, 3),

        ("Pavarų dėžė", "Pavarų dėžės alyvos keitimas", 90, 2),
        ("Pavarų dėžė", "Sankabos keitimas", 240, 2),
        ("Pavarų dėžė", "Pavarų dėžės diagnostika", 60, 3),

        ("Techninis aptarnavimas", "Pasiruošimas techninei apžiūrai", 60, 1),
        ("Techninis aptarnavimas", "Filtrų keitimas", 30, 1),
        ("Techninis aptarnavimas", "Kondicionieriaus pildymas", 60, 2),

        ("Elektrika", "Akumuliatoriaus keitimas", 30, 1),
        ("Elektrika", "Elektros sistemos diagnostika", 60, 2),
        ("Elektrika", "Žibintų reguliavimas", 30, 3),

        ("Važiuoklė ir stabdžiai", "Stabdžių kaladėlių keitimas", 60, 1),
        ("Važiuoklė ir stabdžiai", "Stabdžių diskų keitimas", 120, 2),
        ("Važiuoklė ir stabdžiai", "Ratų suvedimas", 60, 3),

        ("Padangos", "Padangų keitimas", 30, 1),
        ("Padangos", "Ratų balansavimas", 30, 2)
    };

    // Kokio lygio darbus atlieka serviso miestas: Vilnius (1) – visus, Kaunas (2) – iki 2 lygio, kiti – tik pagrindinius.
    private static int MiestoLygis(int miestoId)
    {
        if (miestoId == 1)
            return 3;
        if (miestoId == 2)
            return 2;
        return 1;
    }

    private readonly string _prisijungimas;

    public DuomenuBaze(string failas)
    {
        _prisijungimas = $"Data Source={failas}";
    }

    private SqliteConnection Atidaryti()
    {
        var conn = new SqliteConnection(_prisijungimas);
        conn.Open();
        return conn;
    }

    // Sukuria lenteles iš naujo ir įrašo pavyzdinius duomenis.
    public void SukurtiIrUzpildyti(DateTime diena)
    {
        using (var conn = Atidaryti())
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                DROP TABLE IF EXISTS Naudotojai;
                DROP TABLE IF EXISTS Rezervacijos;
                DROP TABLE IF EXISTS DarboTipai;
                DROP TABLE IF EXISTS Kategorijos;
                DROP TABLE IF EXISTS Servisai;
                DROP TABLE IF EXISTS Miestai;

                CREATE TABLE Miestai (
                    Id          INTEGER PRIMARY KEY,
                    Pavadinimas TEXT    NOT NULL
                );

                CREATE TABLE Servisai (
                    Id           INTEGER PRIMARY KEY,
                    MiestoId     INTEGER NOT NULL REFERENCES Miestai(Id),
                    Pavadinimas  TEXT    NOT NULL,
                    Adresas      TEXT    NOT NULL,
                    DarboPradzia TEXT    NOT NULL,
                    DarboPabaiga TEXT    NOT NULL,
                    ZingsnisMin  INTEGER NOT NULL
                );

                CREATE TABLE Kategorijos (
                    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    Pavadinimas TEXT    NOT NULL
                );

                CREATE TABLE DarboTipai (
                    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
                    ServisoId     INTEGER NOT NULL REFERENCES Servisai(Id),
                    KategorijosId INTEGER NOT NULL REFERENCES Kategorijos(Id),
                    Pavadinimas   TEXT    NOT NULL,
                    TrukmeMin     INTEGER NOT NULL
                );

                CREATE TABLE Rezervacijos (
                    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
                    ServisoId     INTEGER NOT NULL REFERENCES Servisai(Id),
                    AutomobilioNr TEXT    NOT NULL,
                    Darbas        TEXT    NOT NULL,
                    Pradzia       TEXT    NOT NULL,
                    Pabaiga       TEXT    NOT NULL,
                    Busena        TEXT    NOT NULL,
                    KlientoId     INTEGER REFERENCES Naudotojai(Id)
                );

                CREATE TABLE Naudotojai (
                    Id               INTEGER PRIMARY KEY AUTOINCREMENT,
                    Vardas           TEXT    NOT NULL UNIQUE,
                    SlaptazodzioHash TEXT    NOT NULL,
                    ServisoId        INTEGER REFERENCES Servisai(Id),
                    Role             TEXT    NOT NULL,
                    Raktas           TEXT
                );

                INSERT INTO Miestai VALUES (1, 'Vilnius');
                INSERT INTO Miestai VALUES (2, 'Kaunas');
                INSERT INTO Miestai VALUES (3, 'Klaipėda');
                INSERT INTO Miestai VALUES (4, 'Šiauliai');
                INSERT INTO Miestai VALUES (5, 'Panevėžys');

                INSERT INTO Servisai VALUES (1, 1, 'Auto Ratas',            'Ukmergės g. 120',   '08:00', '17:00', 30);
                INSERT INTO Servisai VALUES (2, 2, 'Kauno Motorai',         'Savanorių pr. 45',  '09:00', '18:00', 60);
                INSERT INTO Servisai VALUES (3, 1, 'Sostinės Garažas',      'Savanorių pr. 178', '07:30', '16:30', 30);
                INSERT INTO Servisai VALUES (4, 3, 'Jūrmylė Auto',          'Taikos pr. 61',     '08:00', '18:00', 60);
                INSERT INTO Servisai VALUES (5, 4, 'Saulės Servisas',       'Tilžės g. 90',      '08:00', '17:00', 30);
                INSERT INTO Servisai VALUES (6, 5, 'Aukštaitijos Meistrai', 'Klaipėdos g. 33',   '09:00', '17:00', 30);
                INSERT INTO Servisai VALUES (7, 2, 'Nemuno Autocentras',    'Jonavos g. 12',     '08:00', '17:00', 30);
            ";
            cmd.ExecuteNonQuery();

            // Kiekvieno serviso Id ir miestas – pagal miestą parenkami darbai.
            var servisai = new List<(int Id, int MiestoId)>();
            var servisuCmd = conn.CreateCommand();
            servisuCmd.CommandText = "SELECT Id, MiestoId FROM Servisai ORDER BY Id";
            using (var reader = servisuCmd.ExecuteReader())
            {
                while (reader.Read())
                    servisai.Add((reader.GetInt32(0), reader.GetInt32(1)));
            }

            // Kategorijos ir darbai. Viskas vienoje transakcijoje – taip daug greičiau.
            using var transakcija = conn.BeginTransaction();

            // 1) Kategorijos (kiekviena po vieną kartą)
            var kategorijuId = new Dictionary<string, int>();
            foreach (var irasas in DarbuKatalogas)
            {
                if (kategorijuId.ContainsKey(irasas.Kategorija))
                    continue;

                var k = conn.CreateCommand();
                k.Transaction = transakcija;
                k.CommandText = "INSERT INTO Kategorijos (Pavadinimas) VALUES ($pavadinimas); SELECT last_insert_rowid();";
                k.Parameters.AddWithValue("$pavadinimas", irasas.Kategorija);
                kategorijuId[irasas.Kategorija] = Convert.ToInt32(k.ExecuteScalar());
            }

            // 2) Kiekvienam servisui – tik jo miesto lygį atitinkantys darbai
            foreach (var servisas in servisai)
            {
                int lygis = MiestoLygis(servisas.MiestoId);

                foreach (var irasas in DarbuKatalogas)
                {
                    if (irasas.Lygis > lygis)
                        continue;   // šis darbas šiame servise neatliekamas

                    var d = conn.CreateCommand();
                    d.Transaction = transakcija;
                    d.CommandText = "INSERT INTO DarboTipai (ServisoId, KategorijosId, Pavadinimas, TrukmeMin) " +
                                    "VALUES ($servisoId, $kategorijosId, $pavadinimas, $trukme)";
                    d.Parameters.AddWithValue("$servisoId", servisas.Id);
                    d.Parameters.AddWithValue("$kategorijosId", kategorijuId[irasas.Kategorija]);
                    d.Parameters.AddWithValue("$pavadinimas", irasas.Darbas);
                    d.Parameters.AddWithValue("$trukme", irasas.TrukmeMin);
                    d.ExecuteNonQuery();
                }
            }
            // 3) Kiekvienam servisui – darbuotojas
            foreach (var servisas in servisai)
            {
                PridetiNaudotoja(conn, transakcija, $"darbuotojas{servisas.Id}", "darbas123", servisas.Id, "darbuotojas");
            }

            // 4) Klientai (automobilių savininkai) – nepriklauso jokiam servisui, todėl ServisoId = null
            PridetiNaudotoja(conn, transakcija, "klientas1", "klientas123", null, "klientas");
            PridetiNaudotoja(conn, transakcija, "klientas2", "klientas123", null, "klientas");
            transakcija.Commit();
        }

        // Pavyzdinės rezervacijos.
        // klientas1 rezervavo #1, #3 (Auto Ratas) ir #6 (Sostinės Garažas), klientas2 – #4 (Kauno Motorai).
        // #2 ir #5 įrašė serviso darbuotojas (KlientoId = null).
        int klientas1 = GautiNaudotojoId("klientas1");
        int klientas2 = GautiNaudotojoId("klientas2");
        DateTime d1 = diena.Date;
        DateTime d2 = LaikuSkaiciuokle.KitaDarboDiena(d1);
        PridetiRezervacija(new Rezervacija
        {
            ServisoId = 1,
            AutomobilioNr = "ABC123",
            Darbas = "Tepalų keitimas",
            Pradzia = d1.AddHours(10),
            Pabaiga = d1.AddHours(11),
            Busena = "patvirtinta",
            KlientoId = klientas1
        });
        PridetiRezervacija(new Rezervacija
        {
            ServisoId = 1,
            AutomobilioNr = "KLM456",
            Darbas = "Variklio diagnostika",
            Pradzia = d1.AddHours(13),
            Pabaiga = d1.AddHours(14.5),
            Busena = "patvirtinta"
        });
        PridetiRezervacija(new Rezervacija
        {
            ServisoId = 1,
            AutomobilioNr = "ABC123",
            Darbas = "Tepalų keitimas",
            Pradzia = d1.AddHours(15),
            Pabaiga = d1.AddHours(16),
            Busena = "atsaukta",
            KlientoId = klientas1
        });
        PridetiRezervacija(new Rezervacija
        {
            ServisoId = 2,
            AutomobilioNr = "XYZ789",
            Darbas = "Stabdžių diskų keitimas",
            Pradzia = d1.AddHours(9),
            Pabaiga = d1.AddHours(11),
            Busena = "patvirtinta",
            KlientoId = klientas2
        });
        PridetiRezervacija(new Rezervacija
        {
            ServisoId = 1,
            AutomobilioNr = "DEF456",
            Darbas = "Paskirstymo diržo keitimas",
            Pradzia = d2.AddHours(8),
            Pabaiga = d2.AddHours(11),
            Busena = "patvirtinta"
        });
        PridetiRezervacija(new Rezervacija
        {
            ServisoId = 3,
            AutomobilioNr = "LMN321",
            Darbas = "Akumuliatoriaus keitimas",
            Pradzia = d1.AddHours(8),
            Pabaiga = d1.AddHours(8.5),
            Busena = "patvirtinta",
            KlientoId = klientas1
        });
    }

    public List<Miestas> GautiMiestus()
    {
        var miestai = new List<Miestas>();
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Pavadinimas FROM Miestai ORDER BY Id";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            miestai.Add(new Miestas { Id = reader.GetInt32(0), Pavadinimas = reader.GetString(1) });
        return miestai;
    }

    public List<Servisas> GautiServisus(int miestoId)
    {
        var servisai = new List<Servisas>();
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {ServisoStulpeliai} FROM Servisai WHERE MiestoId = $miestoId ORDER BY Pavadinimas";
        cmd.Parameters.AddWithValue("$miestoId", miestoId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            servisai.Add(SkaitytiServisa(reader));
        return servisai;
    }

    public Servisas? GautiServisa(int servisoId)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {ServisoStulpeliai} FROM Servisai WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", servisoId);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? SkaitytiServisa(reader) : null;
    }

    // Tik šio serviso darbai, surikiuoti pagal kategoriją.
    public List<DarboTipas> GautiDarboTipus(int servisoId)
    {
        var tipai = new List<DarboTipas>();
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT d.Id, d.ServisoId, k.Pavadinimas, d.Pavadinimas, d.TrukmeMin " +
                          "FROM DarboTipai d JOIN Kategorijos k ON k.Id = d.KategorijosId " +
                          "WHERE d.ServisoId = $servisoId ORDER BY k.Id, d.Id";
        cmd.Parameters.AddWithValue("$servisoId", servisoId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            tipai.Add(new DarboTipas
            {
                Id = reader.GetInt32(0),
                ServisoId = reader.GetInt32(1),
                Kategorija = reader.GetString(2),
                Pavadinimas = reader.GetString(3),
                TrukmeMin = reader.GetInt32(4)
            });
        }
        return tipai;
    }

    public List<Rezervacija> GautiRezervacijas(int servisoId)
    {
        var rezervacijos = new List<Rezervacija>();
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {RezervacijosStulpeliai} FROM Rezervacijos WHERE ServisoId = $servisoId ORDER BY Pradzia";
        cmd.Parameters.AddWithValue("$servisoId", servisoId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            rezervacijos.Add(SkaitytiRezervacija(reader));
        return rezervacijos;
    }

    // Grąžina null, jei rezervacijos nėra ARBA ji priklauso kitam servisui.
    public Rezervacija? GautiRezervacija(int servisoId, int rezervacijosId)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {RezervacijosStulpeliai} FROM Rezervacijos WHERE Id = $id AND ServisoId = $servisoId";
        cmd.Parameters.AddWithValue("$id", rezervacijosId);
        cmd.Parameters.AddWithValue("$servisoId", servisoId);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? SkaitytiRezervacija(reader) : null;
    }

    // Įrašo naują rezervaciją ir grąžina jos Id.
    public int PridetiRezervacija(Rezervacija r)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Rezervacijos (ServisoId, AutomobilioNr, Darbas, Pradzia, Pabaiga, Busena, KlientoId) " +
                  "VALUES ($servisoId, $nr, $darbas, $pradzia, $pabaiga, $busena, $klientoId); " +
                  "SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$servisoId", r.ServisoId);
        cmd.Parameters.AddWithValue("$nr", r.AutomobilioNr);
        cmd.Parameters.AddWithValue("$darbas", r.Darbas);
        cmd.Parameters.AddWithValue("$pradzia", r.Pradzia.ToString(DatosFormatas, CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$pabaiga", r.Pabaiga.ToString(DatosFormatas, CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$busena", r.Busena);
        // Jei rezervaciją įrašė darbuotojas, kliento nėra – į DB rašoma NULL
        if (r.KlientoId == null)
            cmd.Parameters.AddWithValue("$klientoId", DBNull.Value);
        else
            cmd.Parameters.AddWithValue("$klientoId", r.KlientoId);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // Pakeičia būseną. Grąžina false, jei rezervacija nerasta šiame servise.
    public bool PakeistiBusena(int servisoId, int rezervacijosId, string naujaBusena)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Rezervacijos SET Busena = $busena WHERE Id = $id AND ServisoId = $servisoId";
        cmd.Parameters.AddWithValue("$busena", naujaBusena);
        cmd.Parameters.AddWithValue("$id", rezervacijosId);
        cmd.Parameters.AddWithValue("$servisoId", servisoId);
        return cmd.ExecuteNonQuery() > 0;
    }

    private static Servisas SkaitytiServisa(SqliteDataReader reader)
    {
        return new Servisas
        {
            Id = reader.GetInt32(0),
            MiestoId = reader.GetInt32(1),
            Pavadinimas = reader.GetString(2),
            Adresas = reader.GetString(3),
            DarboPradzia = TimeSpan.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
            DarboPabaiga = TimeSpan.Parse(reader.GetString(5), CultureInfo.InvariantCulture),
            ZingsnisMin = reader.GetInt32(6)
        };
    }

    private static Rezervacija SkaitytiRezervacija(SqliteDataReader reader)
    {
        return new Rezervacija
        {
            Id = reader.GetInt32(0),
            ServisoId = reader.GetInt32(1),
            AutomobilioNr = reader.GetString(2),
            Darbas = reader.GetString(3),
            Pradzia = DateTime.ParseExact(reader.GetString(4), DatosFormatas, CultureInfo.InvariantCulture),
            Pabaiga = DateTime.ParseExact(reader.GetString(5), DatosFormatas, CultureInfo.InvariantCulture),
            Busena = reader.GetString(6),
            KlientoId = reader.IsDBNull(7) ? null : reader.GetInt32(7)
        };
    }

    // ===================== NAUDOTOJAI =====================

    // Slaptažodis DB saugomas ne atviru tekstu, o užkoduotas (SHA-256 maiša).
    public static string Uzkoduoti(string slaptazodis)
    {
        byte[] baitai = SHA256.HashData(Encoding.UTF8.GetBytes(slaptazodis));
        return Convert.ToHexString(baitai);
    }

    private static void PridetiNaudotoja(SqliteConnection conn, SqliteTransaction transakcija,
                                         string vardas, string slaptazodis, int? servisoId, string role)
    {
        var cmd = conn.CreateCommand();
        cmd.Transaction = transakcija;
        cmd.CommandText = "INSERT INTO Naudotojai (Vardas, SlaptazodzioHash, ServisoId, Role) " +
                          "VALUES ($vardas, $hash, $servisoId, $role)";
        cmd.Parameters.AddWithValue("$vardas", vardas);
        cmd.Parameters.AddWithValue("$hash", Uzkoduoti(slaptazodis));
        if (servisoId == null)
            cmd.Parameters.AddWithValue("$servisoId", DBNull.Value);   // klientas
        else
            cmd.Parameters.AddWithValue("$servisoId", servisoId);
        cmd.Parameters.AddWithValue("$role", role);
        cmd.ExecuteNonQuery();
    }

    // Jei vardas ir slaptažodis teisingi – sukuria naują raktą, įrašo į DB ir grąžina jį.
    // Jei neteisingi – grąžina null.
    public string? Prisijungti(string vardas, string slaptazodis)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id FROM Naudotojai WHERE Vardas = $vardas AND SlaptazodzioHash = $hash";
        cmd.Parameters.AddWithValue("$vardas", vardas);
        cmd.Parameters.AddWithValue("$hash", Uzkoduoti(slaptazodis));
        object? id = cmd.ExecuteScalar();
        if (id == null)
            return null;

        string raktas = Guid.NewGuid().ToString();
        var irasyti = conn.CreateCommand();
        irasyti.CommandText = "UPDATE Naudotojai SET Raktas = $raktas WHERE Id = $id";
        irasyti.Parameters.AddWithValue("$raktas", raktas);
        irasyti.Parameters.AddWithValue("$id", id);
        irasyti.ExecuteNonQuery();
        return raktas;
    }

    // Suranda naudotoją pagal raktą. Jei toks raktas nežinomas – null.
    public Naudotojas? GautiNaudotojaPagalRakta(string raktas)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Vardas, ServisoId, Role FROM Naudotojai WHERE Raktas = $raktas";
        cmd.Parameters.AddWithValue("$raktas", raktas);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return null;

        return new Naudotojas
        {
            Id = reader.GetInt32(0),
            Vardas = reader.GetString(1),
            ServisoId = reader.IsDBNull(2) ? null : reader.GetInt32(2),   // klientui – null
            Role = reader.GetString(3)
        };
    }

    // Pakeičia serviso laikų žingsnį. Keičiamas TIK nurodytas servisas.
    public void PakeistiZingsni(int servisoId, int zingsnisMin)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Servisai SET ZingsnisMin = $zingsnis WHERE Id = $servisoId";
        cmd.Parameters.AddWithValue("$zingsnis", zingsnisMin);
        cmd.Parameters.AddWithValue("$servisoId", servisoId);
        cmd.ExecuteNonQuery();
    }


    private int GautiNaudotojoId(string vardas)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id FROM Naudotojai WHERE Vardas = $vardas";
        cmd.Parameters.AddWithValue("$vardas", vardas);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // ===================== KLIENTO REZERVACIJOS =====================
    // Klientas mato TIK savo rezervacijas: "WHERE KlientoId = $klientoId" (visuose servisuose).

    public List<Rezervacija> GautiKlientoRezervacijas(int klientoId)
    {
        var rezervacijos = new List<Rezervacija>();
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {RezervacijosStulpeliai} FROM Rezervacijos WHERE KlientoId = $klientoId ORDER BY Pradzia";
        cmd.Parameters.AddWithValue("$klientoId", klientoId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            rezervacijos.Add(SkaitytiRezervacija(reader));
        return rezervacijos;
    }

    // Grąžina null, jei rezervacijos nėra ARBA ji priklauso kitam klientui.
    public Rezervacija? GautiKlientoRezervacija(int klientoId, int rezervacijosId)
    {
        using var conn = Atidaryti();
        var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {RezervacijosStulpeliai} FROM Rezervacijos WHERE Id = $id AND KlientoId = $klientoId";
        cmd.Parameters.AddWithValue("$id", rezervacijosId);
        cmd.Parameters.AddWithValue("$klientoId", klientoId);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? SkaitytiRezervacija(reader) : null;
    }

    // Naujo kliento registracija. Grąžina false, jei toks vardas jau užimtas.
    public bool RegistruotiKlienta(string vardas, string slaptazodis)
    {
        using var conn = Atidaryti();

        // Ar toks vardas jau yra?
        var patikra = conn.CreateCommand();
        patikra.CommandText = "SELECT COUNT(*) FROM Naudotojai WHERE Vardas = $vardas";
        patikra.Parameters.AddWithValue("$vardas", vardas);
        int kiek = Convert.ToInt32(patikra.ExecuteScalar());
        if (kiek > 0)
            return false;

        // Įrašome naują klientą (ServisoId = NULL, rolė visada „klientas“)
        var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Naudotojai (Vardas, SlaptazodzioHash, ServisoId, Role) " +
                          "VALUES ($vardas, $hash, NULL, 'klientas')";
        cmd.Parameters.AddWithValue("$vardas", vardas);
        cmd.Parameters.AddWithValue("$hash", Uzkoduoti(slaptazodis));
        cmd.ExecuteNonQuery();
        return true;
    }
}