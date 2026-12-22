# Przygotowanie stanowiska do ćwiczenia "Przychodnia Łapa".
# Działa w Windows PowerShell 5.1 i PowerShell 7.
#   powershell -ExecutionPolicy Bypass -File .\setup.ps1

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

$results = New-Object System.Collections.Generic.List[object]
function Add-Result([string]$Name, [bool]$Ok, [string]$Fix) {
    $results.Add([pscustomobject]@{ Name = $Name; Ok = $Ok; Fix = $Fix })
}

function Test-Command([string]$Name) {
    return [bool](Get-Command $Name -ErrorAction SilentlyContinue)
}

function Refresh-Path {
    $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' +
                [Environment]::GetEnvironmentVariable('Path', 'User')
}

function Install-WithWinget([string]$Id) {
    if (-not (Test-Command 'winget')) { return $false }
    Write-Host "Instaluję $Id przez winget..."
    winget install --id $Id --exact --silent --accept-package-agreements --accept-source-agreements | Out-Host
    Refresh-Path
    return $true
}

function Test-DotNet10 {
    if (-not (Test-Command 'dotnet')) { return $false }
    return [bool](dotnet --list-sdks | Where-Object { $_ -match '^10\.' })
}

# 1. .NET SDK 10
if (-not (Test-DotNet10)) { [void](Install-WithWinget 'Microsoft.DotNet.SDK.10') }
$dotnetOk = Test-DotNet10
Add-Result '.NET SDK 10' $dotnetOk 'Zainstaluj .NET SDK 10 z https://dotnet.microsoft.com/download/dotnet/10.0 i uruchom skrypt ponownie.'

# 2. PowerShell 7 (skrypty skilli)
if (-not (Test-Command 'pwsh')) { [void](Install-WithWinget 'Microsoft.PowerShell') }
Add-Result 'PowerShell 7' (Test-Command 'pwsh') 'Zainstaluj PowerShell 7: winget install Microsoft.PowerShell, potem otwórz nowy terminal.'

# 3-5. Restore, build, testy
$running = Get-Process -Name 'Clinic.Api' -ErrorAction SilentlyContinue
if ($running) {
    Add-Result 'Clinic.Api nie jest uruchomione' $false "Działa Clinic.Api (PID $($running[0].Id)), które blokuje build. Zatrzymaj je w IDE albo: Stop-Process -Id $($running[0].Id)"
    $dotnetOk = $false
}

if ($dotnetOk) {
    dotnet restore Clinic.slnx --nologo -v q | Out-Host
    Add-Result 'dotnet restore' ($LASTEXITCODE -eq 0) 'Sprawdź dostęp do nuget.org (proxy, VPN) i uruchom: dotnet restore Clinic.slnx'

    dotnet build Clinic.slnx --nologo -v q --no-restore | Out-Host
    $buildOk = $LASTEXITCODE -eq 0
    Add-Result 'dotnet build' $buildOk 'Przeczytaj pierwszy błąd kompilacji powyżej. Jeśli plik jest zablokowany, zamknij uruchomione Clinic.Api.'

    if ($buildOk) {
        dotnet test Clinic.slnx --nologo --no-build | Out-Host
        Add-Result 'dotnet test' ($LASTEXITCODE -eq 0) 'Uruchom dotnet test Clinic.slnx i sprawdź pierwszy nieprzechodzący test.'
    }
}

# 6. API odpowiada
$apiOk = $false
if ($dotnetOk -and $buildOk) {
    $listener = Get-NetTCPConnection -LocalPort 5190 -State Listen -ErrorAction SilentlyContinue
    if ($listener) {
        Add-Result 'Port 5190 wolny' $false "Port 5190 zajmuje proces $($listener[0].OwningProcess). Zamknij go (np. uruchomione wcześniej Clinic.Api) i uruchom skrypt ponownie."
    }
    else {
        $api = Start-Process dotnet -ArgumentList 'run', '--project', 'src/Clinic.Api', '--no-build', '--urls', 'http://localhost:5190' -PassThru -WindowStyle Hidden
        try {
            for ($i = 0; $i -lt 30 -and -not $apiOk; $i++) {
                Start-Sleep -Seconds 1
                try {
                    $apiOk = (Invoke-WebRequest 'http://localhost:5190/api/vets' -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200
                }
                catch { }
            }
        }
        finally {
            if (-not $api.HasExited) { Stop-Process -Id $api.Id -Force }
            Get-CimInstance Win32_Process -Filter "ParentProcessId = $($api.Id)" -ErrorAction SilentlyContinue |
                ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
        }
        Add-Result 'API odpowiada na /api/vets' $apiOk 'Uruchom: dotnet run --project src/Clinic.Api i sprawdź komunikat błędu w konsoli.'
    }
}

Write-Host ''
Write-Host 'Lista kontrolna'
foreach ($r in $results) {
    if ($r.Ok) { Write-Host ("  [OK]   " + $r.Name) -ForegroundColor Green }
    else {
        Write-Host ("  [BRAK] " + $r.Name) -ForegroundColor Red
        Write-Host ("         " + $r.Fix)
    }
}

if ($results | Where-Object { -not $_.Ok }) { exit 1 }
Write-Host ''
Write-Host 'Stanowisko gotowe. Kalendarz: dotnet run --project src/Clinic.Api, potem http://localhost:5190'
