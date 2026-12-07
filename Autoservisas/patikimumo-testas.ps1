# =====================================================================
#  PATIKIMUMO TESTAS (Autoservisas API)
#  Paleidimas aplanke, kur yra docker-compose.yml:
#     docker compose up --build -d
#     powershell -ExecutionPolicy Bypass -File patikimumo-testas.ps1
#  Rezultatai issaugomi faile patikimumo-rezultatai.txt
# =====================================================================

$adresas = "http://localhost:8080"
Start-Transcript -Path "patikimumo-rezultatai.txt" | Out-Null

# Ar serveris atsako?
function Ar-Veikia {
    try {
        Invoke-RestMethod "$adresas/sveikata" -TimeoutSec 2 | Out-Null
        return $true
    } catch {
        return $false
    }
}

# Laukia, kol serveris vel atsakys. Grazina sekundes nuo $nuo (-1, jei ilgiau nei 60 s).
function Laukti-Kol-Veiks($nuo) {
    while (-not (Ar-Veikia)) {
        if (((Get-Date) - $nuo).TotalSeconds -gt 60) { return -1 }
        Start-Sleep -Milliseconds 250
    }
    return [math]::Round(((Get-Date) - $nuo).TotalSeconds, 1)
}

# Laukia, kol serveris nustos atsakyti (daugiausia 15 s)
function Laukti-Kol-Sustos {
    $pradzia = Get-Date
    while (Ar-Veikia) {
        if (((Get-Date) - $pradzia).TotalSeconds -gt 15) { return }
        Start-Sleep -Milliseconds 100
    }
}

function Prisijungti {
    $kunas = '{"vardas":"darbuotojas1","slaptazodis":"darbas123"}'
    $ats = Invoke-RestMethod "$adresas/prisijungti" -Method Post -Body $kunas -ContentType "application/json"
    return $ats.raktas
}

# Kiek rezervaciju mato prisijunges naudotojas (-1, jei klaida)
function Rezervaciju-Skaicius($raktas) {
    try {
        $sarasas = Invoke-RestMethod "$adresas/rezervacijos" -Headers @{ Raktas = $raktas }
        return @($sarasas).Count
    } catch {
        return -1
    }
}

# Issiuncia uzklausa ir grazina HTTP busenos koda (200, 400, 401, ...)
function Busenos-Kodas($metodas, $kelias, $raktas, $kunas) {
    $antrastes = @{}
    if ($raktas) { $antrastes.Raktas = $raktas }
    try {
        if ($kunas) {
            Invoke-WebRequest "$adresas$kelias" -Method $metodas -Headers $antrastes -Body $kunas -ContentType "application/json" -UseBasicParsing | Out-Null
        } else {
            Invoke-WebRequest "$adresas$kelias" -Method $metodas -Headers $antrastes -UseBasicParsing | Out-Null
        }
        return 200
    } catch {
        return [int]$_.Exception.Response.StatusCode
    }
}

Write-Host "Testo data: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"

# ---------- PASIRUOSIMAS ----------
Write-Host ""
Write-Host "===== PASIRUOSIMAS ====="
if ((Laukti-Kol-Veiks (Get-Date)) -lt 0) {
    Write-Host "Serveris neveikia. Paleisk: docker compose up --build -d"
    Stop-Transcript | Out-Null
    exit
}
$raktas = Prisijungti
$pradzioje = Rezervaciju-Skaicius $raktas
Write-Host "Prisijungta kaip darbuotojas1. Rezervaciju servise: $pradzioje"

# ---------- 1 SCENARIJUS ----------
Write-Host ""
Write-Host "===== 1 SCENARIJUS: serverio perkrovimas ====="
$nuo = Get-Date
docker compose restart api 2>&1 | Out-Null
$laikas1 = Laukti-Kol-Veiks $nuo
$po1 = Rezervaciju-Skaicius $raktas
Write-Host "Vel veikia po:              $laikas1 s"
Write-Host "Rezervaciju pries / po:     $pradzioje / $po1"
Write-Host "Senas raktas veikia:        $($po1 -ge 0)"
$ok1 = ($laikas1 -ge 0) -and ($po1 -eq $pradzioje)

# ---------- 2 SCENARIJUS ----------
Write-Host ""
Write-Host "===== 2 SCENARIJUS: programa netiketai sustoja ====="
$nuo = Get-Date
docker compose exec -T api sh -c "kill 1" 2>&1 | Out-Null
Laukti-Kol-Sustos
Write-Host "Programa sustojo, laukiama automatinio paleidimo..."
$laikas2 = Laukti-Kol-Veiks $nuo
$po2 = Rezervaciju-Skaicius $raktas
Write-Host "Pati atsistate po:          $laikas2 s"
Write-Host "Rezervaciju pries / po:     $pradzioje / $po2"
$ok2 = ($laikas2 -ge 0) -and ($laikas2 -le 30) -and ($po2 -eq $pradzioje)

# ---------- 3 SCENARIJUS ----------
Write-Host ""
Write-Host "===== 3 SCENARIJUS: blogos uzklausos ====="
$kodai = [ordered]@{}
$kodai["Be rakto: GET /rezervacijos"]           = Busenos-Kodas "GET"  "/rezervacijos" $null $null
$kodai["Blogas slaptazodis: POST /prisijungti"] = Busenos-Kodas "POST" "/prisijungti" $null '{"vardas":"darbuotojas1","slaptazodis":"blogas"}'
$kodai["Nera rezervacijos: atsaukti #99999"]    = Busenos-Kodas "POST" "/rezervacijos/99999/atsaukti" $raktas $null
$kodai["Neleistinas zingsnis: 20 min"]          = Busenos-Kodas "PUT"  "/servisas/zingsnis?zingsnisMin=20" $raktas $null
$kodai["Sugadintas JSON: POST /rezervacijos"]   = Busenos-Kodas "POST" "/rezervacijos" $raktas '{ cia ne json'
$kodai["Bloga data: GET /laisvi-laikai"]        = Busenos-Kodas "GET"  "/laisvi-laikai?data=blogas" $raktas $null

foreach ($k in $kodai.Keys) {
    Write-Host ("{0,-42} -> {1}" -f $k, $kodai[$k])
}
$netinkami = @($kodai.Values | Where-Object { $_ -lt 400 -or $_ -ge 500 }).Count
$veikiaPo = Ar-Veikia
Write-Host "Netinkamu atsakymu (ne 4xx): $netinkami"
Write-Host "Serveris veikia po testo:    $veikiaPo"
$ok3 = ($netinkami -eq 0) -and $veikiaPo

# ---------- SUVESTINE ----------
function Rez($ok) { if ($ok) { "PAVYKO" } else { "NEPAVYKO" } }
Write-Host ""
Write-Host "===== SUVESTINE ====="
Write-Host "1. Perkrovimas, duomenys islieka:     $(Rez $ok1)  ($laikas1 s)"
Write-Host "2. Automatinis atsistatymas <= 30 s:  $(Rez $ok2)  ($laikas2 s)"
Write-Host "3. Blogos uzklausos -> 4xx, be 500:    $(Rez $ok3)"

Stop-Transcript | Out-Null