# Automobilių priežiūros ir autoserviso rezervacijų sistema

Konsolės programa autoservisų vizitams rezervuoti. Naudotojas pasirenka miestą ir autoservisą, peržiūri,
kada servisas laisvas, rezervuoja vizitą konkrečiam darbui, peržiūri ir atšaukia rezervacijas.

**Pagrindinis modulis – laisvų laikų skaičiavimas ir rezervacijos.** Sistema pagal serviso darbo laiką,
pradžios laikų žingsnį, darbo trukmę ir esamas rezervacijas rodo tik laisvus laikus, tikrina rezervacijos
taisykles, aptinka konfliktus (užimtam laikui pasiūlo artimiausius laisvus) ir atskiria skirtingų
autoservisų duomenis.

## Reikalingi įrankiai

| Įrankis | Versija | Pastaba |
|---|---|---|
| .NET SDK | **8.0** arba naujesnis | https://dotnet.microsoft.com/download |
| Visual Studio 2022 | nebūtina | patogu paleisti ir testuoti |
| SQLite | – | atskirai diegti nereikia: naudojamas NuGet paketas `Microsoft.Data.Sqlite` 8.0.x, jis atsisiunčiamas automatiškai |

Konfigūracijos, API raktų ar slaptažodžių nereikia.

## Paleidimas

Iš repozitorijos šaknies:

```
dotnet run --project Autoservisas/Autoservisas
```

Arba Visual Studio: atidaryti `Autoservisas/Autoservisas.sln` ir spausti **Run**.

**Duomenų bazė.** Duomenys saugomi SQLite faile `autoservisas.db`:

- paleidžiant per Visual Studio – aplanke `Autoservisas/Autoservisas/bin/Debug/net8.0/`;
- paleidžiant `dotnet run` – aplanke, iš kurio paleista komanda.

Pirmą kartą paleidus failas sukuriamas su pavyzdiniais duomenimis. Vėliau rezervacijos išlieka ir uždarius
programą. Pagrindiniame meniu punktas **[6] Atkurti pavyzdinius duomenis** grąžina pradinę būseną.
Pavyzdinės rezervacijos įrašomos artimiausiai darbo dienai po tos dienos, kai duomenys sukurti.

## Testai

```
dotnet test Autoservisas
```

Arba Visual Studio: **Test → Run All**.

12 testų (xUnit):

| Failas | Testų | Ką tikrina |
|---|---|---|
| `LaikuSkaiciuokleTestai.cs` | 4 | ribinis atvejis (tikslus laisvų laikų sąrašas), laisvi laikai kas 30 min., 16:30 netelpa į darbo laiką, persidengimo formulė |
| `RezervacijuTestai.cs` | 5 | įprastas atvejis, konfliktas (užimtas laikas + pasiūlymai, niekas neįrašoma), klaida (netelpa), atšaukta rezervacija laiko neužima, 5 darbo dienos be savaitgalio |
| `IzoliacijosTestai.cs` | 3 | servisas B negali perskaityti ir atšaukti serviso A rezervacijos, mato tik savo rezervacijas, negali naudoti serviso A darbo |

## Pavyzdiniai duomenys

### Miestai ir servisai

Visi servisai dirba pirmadieniais–penktadieniais.

| Miestas | Servisas | Adresas | Darbo laikas | Žingsnis | Darbų |
|---|---|---|---|---|---|
| Vilnius | Auto Ratas | Ukmergės g. 120 | 08:00–17:00 | 30 min. | 19 |
| Vilnius | Sostinės Garažas | Savanorių pr. 178 | 07:30–16:30 | 30 min. | 19 |
| Kaunas | Kauno Motorai | Savanorių pr. 45 | 09:00–18:00 | 60 min. | 15 |
| Kaunas | Nemuno Autocentras | Jonavos g. 12 | 08:00–17:00 | 30 min. | 15 |
| Klaipėda | Jūrmylė Auto | Taikos pr. 61 | 08:00–18:00 | 60 min. | 7 |
| Šiauliai | Saulės Servisas | Tilžės g. 90 | 08:00–17:00 | 30 min. | 7 |
| Panevėžys | Aukštaitijos Meistrai | Klaipėdos g. 33 | 09:00–17:00 | 30 min. | 7 |

### Darbai

Kiekvienas darbas turi lygį. Servisas atlieka darbus pagal savo miestą: **Vilniaus** servisai – visus
(1–3 lygis), **Kauno** – 1–2 lygio, **kitų miestų** – tik pagrindinius (1 lygis). Skliaustuose – trukmė minutėmis.

| Kategorija | 1 lygis – visi servisai | 2 lygis – Kaunas ir Vilnius | 3 lygis – tik Vilnius |
|---|---|---|---|
| Variklis | Tepalų keitimas (60), Variklio diagnostika (90) | Uždegimo žvakių keitimas (60), Aušinimo skysčio keitimas (60) | Paskirstymo diržo keitimas (180) |
| Pavarų dėžė | – | Pavarų dėžės alyvos keitimas (90), Sankabos keitimas (240) | Pavarų dėžės diagnostika (60) |
| Techninis aptarnavimas | Pasiruošimas techninei apžiūrai (60), Filtrų keitimas (30) | Kondicionieriaus pildymas (60) | – |
| Elektrika | Akumuliatoriaus keitimas (30) | Elektros sistemos diagnostika (60) | Žibintų reguliavimas (30) |
| Važiuoklė ir stabdžiai | Stabdžių kaladėlių keitimas (60) | Stabdžių diskų keitimas (120) | Ratų suvedimas (60) |
| Padangos | Padangų keitimas (30) | Ratų balansavimas (30) | – |

### Rezervacijos

| Nr. | Servisas | Diena | Laikas | Automobilis | Darbas | Būsena |
|---|---|---|---|---|---|---|
| 1 | Auto Ratas | demo diena | 10:00–11:00 | ABC123 | Tepalų keitimas | patvirtinta |
| 2 | Auto Ratas | demo diena | 13:00–14:30 | KLM456 | Variklio diagnostika | patvirtinta |
| 3 | Auto Ratas | demo diena | 15:00–16:00 | ABC123 | Tepalų keitimas | atšaukta |
| 4 | Kauno Motorai | demo diena | 09:00–11:00 | XYZ789 | Stabdžių diskų keitimas | patvirtinta |
| 5 | Auto Ratas | kita darbo diena | 08:00–11:00 | DEF456 | Paskirstymo diržo keitimas | patvirtinta |
| 6 | Sostinės Garažas | demo diena | 08:00–08:30 | LMN321 | Akumuliatoriaus keitimas | patvirtinta |

## Meniu

```
Pagrindinis meniu:  [1] Vilnius  [2] Kaunas  [3] Klaipėda  [4] Šiauliai  [5] Panevėžys
                    [6] Atkurti pavyzdinius duomenis   [0] Išeiti
Miesto servisai:    [1] [n] servisai   [0] Atgal
Serviso meniu:      [1] Laisvi laikai
                    [2] Rezervuoti vizitą
                    [3] Rezervacijų sąrašas
                    [4] Atšaukti rezervaciją
                    [5] Atliekami darbai
                    [0] Atgal (pakeisti servisą)
```

- **Laisvi laikai** – įvedama data arba spaudžiamas Enter (5 artimiausios darbo dienos); rodomi visi laikai kas
  serviso žingsnį, kai servisas laisvas.
- **Rezervuoti vizitą** – automobilio numeris → darbų kategorija → darbas → data (jei tą dieną laisvų laikų nėra,
  prašoma kitos datos) → parodomi laisvi pradžios laikai tam darbui → laikas (jei užimtas ar netinka – parodoma
  klaida ir pasiūlymai, galima įvesti kitą laiką; `0` – atšaukti).
- **Atliekami darbai** – visi serviso darbai, sugrupuoti pagal kategorijas, su trukmėmis.

## Demonstravimo žingsniai

Prieš pradedant pagrindiniame meniu pasirinkti `6` (Atkurti pavyzdinius duomenis).

| # | Veiksmas meniu | Laukiamas rezultatas |
|---|---|---|
| 1 | `1` Vilnius → `1` Auto Ratas → `1` Laisvi laikai → Enter | Laisvi laikai kas 30 min. 5 artimiausioms darbo dienoms. Demo dienai: 08:00 08:30 09:00 09:30 11:00 11:30 12:00 12:30 14:30 15:00 15:30 16:00 16:30 |
| 2 | `2` Rezervuoti → `ABC123` → `1` Variklis → `1` Tepalų keitimas → Enter (demo diena) → `11:00` | Parodomi laisvi pradžios laikai (08:00 08:30 09:00 11:00 11:30 12:00 14:30 15:00 15:30 16:00); „OK: Rezervacija sukurta! Rezervacijos Nr. 7“, 11:00–12:00 |
| 3 | `2` Rezervuoti → `KLM456` → `1` → `1` → Enter → `10:30` | KLAIDA: Šis laikas jau užimtas. Siūlomi laisvi laikai: 08:30, 09:00, 12:00. Programa leidžia įvesti kitą laiką |
| 4 | (tęsiant) `16:30` | KLAIDA: Darbas netelpa į darbo laiką 08:00–17:00 (baigtųsi 17:30). Tada `0` – atšaukti |
| 5 | `2` Rezervuoti → `KLM456` → `1` → `1` → artimiausio šeštadienio data (YYYY-MM-DD) | „savaitgalis – servisas nedirba“, „Šią dieną laisvų laikų nėra – įveskite kitą datą.“; tada `0` |
| 6 | `0` → `0` → `2` Kaunas → `1` Kauno Motorai → `3` Rezervacijų sąrašas | Matoma tik Nr. 4 – kito serviso rezervacijų nėra |
| 7 | `4` Atšaukti → `1` | KLAIDA: Rezervacija #1 šiame servise nerasta (ji priklauso Auto Ratui) |
| 8 | `5` Atliekami darbai; palyginti su `3` Klaipėda → `1` Jūrmylė Auto → `5` | Kauno Motorai – 15 darbų pagal kategorijas; Jūrmylė Auto – 7 pagrindiniai |
| 9 | Uždaryti programą, paleisti iš naujo → `1` → `1` → `3` | Rezervacija Nr. 7 išlikusi – duomenys saugomi DB |

## Projekto struktūra

```
Autoservisas/
  Autoservisas.sln
  Autoservisas/                    programa (konsolės aplikacija)
    Program.cs                     meniu: įvestis ir rezultatų rodymas
    Logika/
      Modeliai.cs                  Miestas, Servisas, DarboTipas, Rezervacija
      RezervacijosKlaida.cs        klaida, kai rezervuoti negalima (su siūlomais laikais)
      LaikuSkaiciuokle.cs          PAGRINDINIS MODULIS: taisyklės ir laisvų laikų skaičiavimas
    Duomenys/
      DuomenuBaze.cs               SQLite: lentelės, pavyzdiniai duomenys, užklausos
    Paslaugos/
      RezervacijuServisas.cs       vieno serviso veiksmai: laisvi laikai, rezervavimas, atšaukimas
  Autoservisas.Testai/             xUnit testai
    TestuDuomenys.cs
    LaikuSkaiciuokleTestai.cs
    RezervacijuTestai.cs
    IzoliacijosTestai.cs
```

Sluoksniai:

```
Program.cs  →  RezervacijuServisas  →  LaikuSkaiciuokle  (taisyklės, be DB ir sąsajos)
                                    →  DuomenuBaze       (SQLite)
```

`Program.cs` neturi verslo taisyklių, `LaikuSkaiciuokle` nežino apie duomenų bazę ir konsolę, todėl logika
atskirta nuo sąsajos ir duomenų saugojimo.

## Rezervacijos taisyklės

Tikrinamos funkcijoje `LaikuSkaiciuokle.PatikrintiLaika` (ta pati funkcija naudojama ir laisvų laikų sąrašui,
ir rezervacijai, todėl jie niekada neprieštarauja):

1. pradžia turi būti ateityje;
2. servisas nedirba savaitgalį;
3. visas darbas turi tilpti į serviso darbo laiką;
4. pradžia turi atitikti serviso žingsnį (pvz. kas 30 min. nuo 08:00);
5. laikas negali persidengti su patvirtinta rezervacija (atšaukta laiko neužima; rezervacijos, kurios tik
   liečiasi, pvz. 09:00–10:00 ir 10:00–11:00, nepersidengia).

Jei laikas užimtas – rezervacija nesukuriama ir pasiūlomi 3 artimiausi laisvi laikai tą dieną.

## Klientų (servisų) duomenų atskyrimas

Klientas – autoservisas.

- Lentelės `DarboTipai` ir `Rezervacijos` turi stulpelį `ServisoId`; kiekvienas servisas turi savo darbų sąrašą.
- `RezervacijuServisas` kuriamas vienam servisui ir visur perduoda jo `Id`.
- Kiekviena DB užklausa apie serviso duomenis filtruoja `WHERE ... ServisoId = $servisoId`
  (pvz. `UPDATE Rezervacijos SET Busena = ... WHERE Id = $id AND ServisoId = $servisoId`), todėl kito serviso
  rezervacija grąžinama kaip „nerasta“ ir negali būti pakeista, o kito serviso darbas negali būti panaudotas.
- SQL užklausose naudojami parametrai (`$servisoId`), o ne teksto sujungimas.
- Tai patikrina 3 testai `IzoliacijosTestai.cs`.

