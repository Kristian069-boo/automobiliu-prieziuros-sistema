# Autoservisų rezervacijų sistema (SaaS)

Viena sistema keliems autoservisams. **Klientas** pasirenka miestą, servisą ir darbą, mato laisvus laikus, pats
rezervuoja ir mato tik savo rezervacijas. **Darbuotojas** mato ir tvarko tik savo serviso rezervacijas ir keičia
serviso nustatymą (laikų žingsnį). Sistema neleidžia rezervuoti užimto ar netinkamo laiko ir pasiūlo artimiausius
laisvus laikus.

C# (.NET 8), ASP.NET Core API, SQLite, xUnit, Docker.

**Architektūros dokumentas:** [`docs/Architekturos-dokumentas.docx`](docs/Architekturos-dokumentas.docx)

## Paleidimas

Reikia: **Docker Desktop** (Windows – su WSL 2).

Aplanke `Autoservisas/`:

```
docker compose up --build -d
```

Atidaryti **http://localhost:8080/swagger**.

- Švarūs pavyzdiniai duomenys: `docker compose down -v`, tada vėl `docker compose up --build -d`.
- Konfigūracija – aplinkos kintamieji `DB_FAILAS`, `TZ`, `PRIEVADAS` (`docker-compose.yml`, pavyzdys `.env.example`).
- Be Docker: Visual Studio atidaryti `Autoservisas/Autoservisas.sln`, startiniu pažymėti `Autoservisas.Api`, **Ctrl+F5**.

## Naudotojai

| Vardas | Slaptažodis | Rolė |
|---|---|---|
| `klientas1`, `klientas2` | `klientas123` | klientas |
| `darbuotojas1` … `darbuotojas7` | `darbas123` | darbuotojas (skaičius – serviso Id) |

Naują klientą galima sukurti per `POST /registruotis`. Prisijungus (`POST /prisijungti`) gautą **raktą** reikia
įrašyti į Swagger laukelį **Raktas**.

## API

| Veiksmas | Kas gali | Aprašas |
|---|---|---|
| `GET /miestai`, `GET /miestai/{id}/servisai` | visi | miestai ir jų servisai |
| `GET /servisai/{id}`, `GET /servisai/{id}/darbai` | visi | serviso informacija, darbai pagal kategorijas |
| `GET /servisai/{id}/laisvi-laikai?data=` | visi | laisvi laikai (be datos – 5 darbo dienos) |
| `POST /prisijungti`, `POST /registruotis` | visi | prisijungimas, naujo kliento paskyra |
| `POST /servisai/{id}/rezervacijos` | klientas | rezervuoti |
| `GET /mano-rezervacijos`, `POST /mano-rezervacijos/{id}/atsaukti` | klientas | tik savo rezervacijos |
| `GET /rezervacijos`, `POST /rezervacijos/{id}/atsaukti` | darbuotojas | tik savo serviso rezervacijos |
| `PUT /servisas/zingsnis?zingsnisMin=15` | darbuotojas | serviso nustatymas (15, 30, 60 min.) |
| `GET /sveikata` | visi | ar serveris veikia |

Atsakymai: 200 – pavyko, 400 – taisyklės pažeidimas, 401 – nėra rakto, 403 – rolei draudžiama.

## Demonstracija

1. `GET /miestai/1/servisai` → `GET /servisai/1/darbai` → `GET /servisai/1/laisvi-laikai`.
2. Prisijungti `klientas1`, `POST /servisai/1/rezervacijos` su `{"automobilioNr":"TST111","darboTipoId":1,"pradzia":"<pirma diena>T10:30:00"}`
   → **400** „Šis laikas jau užimtas.“ + 09:00, 11:00, 11:30. Su 11:00 → **200**.
3. `klientas1`: `POST /mano-rezervacijos/4/atsaukti` → „nerasta“ (svetima); `GET /rezervacijos` → **403**.
4. `darbuotojas2`: `POST /rezervacijos/1/atsaukti` → „šiame servise nerasta“ (kito serviso).
5. `darbuotojas1`: `PUT /servisas/zingsnis` = 15 → Auto Ratas kas 15 min., Sostinės Garažas (`/servisai/3/...`) – kas 30.

## Testai

Aplanke `Autoservisas/`: `dotnet test` (arba Visual Studio **Test → Run All Tests**) – **22 testai**:
taisyklės ir laisvi laikai, rezervacijos (įprastas atvejis, konfliktas, klaida), servisų izoliacija, prisijungimas ir
stateless, kliento nustatymas, kliento rezervacijos ir rolės.

## Patikimumo bandymas

```
docker compose up --build -d
powershell -ExecutionPolicy Bypass -File patikimumo-testas.ps1
```

Tikrina: perkrovimą (duomenys išlieka), programos nulūžimą (atsistato pati per ≤ 30 s), blogas užklausas (tik 4xx).
Rezultatai – `patikimumo-rezultatai.txt` (2026-12-07: 1,4 s; 1,5 s; 0 klaidų 500 – visi PAVYKO).

## Struktūra

```
Autoservisas/
  Autoservisas/          logika: LaikuSkaiciuokle (taisyklės), DuomenuBaze (SQLite), RezervacijuServisas, KlientoRezervacijos, Teises
  Autoservisas.Api/      REST API (Program.cs)
  Autoservisas.Testai/   22 xUnit testai
  Dockerfile, docker-compose.yml, .env.example, .dockerignore
  patikimumo-testas.ps1, patikimumo-rezultatai.txt
docs/
  Architekturos-dokumentas.docx
```

II etapo konsolės programa: `dotnet run --project Autoservisas/Autoservisas` (iš repozitorijos šaknies).
II etapo aprašymas (meniu, pavyzdiniai duomenys, taisyklės): [`README-II-etapas.md`](README-II-etapas.md).
