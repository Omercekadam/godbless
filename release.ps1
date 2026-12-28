# godbless yayin betigi: kurulum dosyasi (Setup.exe) ve guncelleme paketi uretir.
# Kullanim: ./release.ps1            yalnizca uretir (cikti: releases\yayin)
#           ./release.ps1 -Publish   ayrica GitHub'da surum acar; herkese aciktir, kurulu paneller bunu indirir
# Surum numarasi tek yerden gelir: src\Godbless\Godbless.csproj, <Version>.
param([switch]$Publish)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

$repo = 'https://github.com/Omercekadam/godbless'
$app = 'releases\uygulama'
$out = 'releases\yayin'
$version = ([xml](Get-Content -LiteralPath 'src\Godbless\Godbless.csproj' -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if ($version -notmatch '^\d+\.\d+\.\d+$') { Write-Host "BASARISIZ: surum okunamadi ($version)" -ForegroundColor Red; exit 1 }

# Panelde "Neler geliyor?" ve GitHub surum sayfasi bu bolumu gosterir; yazilmadan surum cikmaz.
$news = [regex]::Match([IO.File]::ReadAllText("$PSScriptRoot\YENILIKLER.md"), "(?ms)^## $([regex]::Escape($version))\b.*?(?=^## |\z)").Value.Trim()
if ($news -notmatch '(?m)^- ') { Write-Host "BASARISIZ: YENILIKLER.md icinde $version bolumu yok" -ForegroundColor Red; exit 1 }

function Step([string]$name, [scriptblock]$run) {
    Write-Host ""
    Write-Host "==> $name" -ForegroundColor Cyan
    & $run
    if ($LASTEXITCODE -ne 0) {
        Write-Host "BASARISIZ: $name (cikis kodu $LASTEXITCODE)" -ForegroundColor Red
        exit $LASTEXITCODE
    }
}

if ($Publish) {
    if (git status --porcelain) { Write-Host 'BASARISIZ: kaydedilmemis degisiklik var; yayin commit edilmis koddan yapilir.' -ForegroundColor Red; exit 1 }
    git fetch --quiet origin main
    if ((git rev-parse HEAD) -ne (git rev-parse origin/main)) { Write-Host 'BASARISIZ: bu commit GitHub main dalinda degil; once push edin.' -ForegroundColor Red; exit 1 }
}

foreach ($d in $app, $out) { if (Test-Path -LiteralPath $d) { Remove-Item -LiteralPath $d -Recurse -Force } }

Step 'Derleme ve testler' { powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Output $app }
Step 'Yayin araci (vpk)' { dotnet tool restore }

# Onceki surum, fark paketi icin. Ilk kurulumlu yayinda yoktur; o zaman yalnizca tam paket uretilir.
Write-Host ""
Write-Host "==> Onceki surum" -ForegroundColor Cyan
dotnet vpk download github --repoUrl $repo -o $out
if ($LASTEXITCODE -ne 0) { Write-Host 'Onceki paket alinamadi; fark paketi uretilmeyecek.' -ForegroundColor Yellow }

$notes = 'releases\yenilikler.md'
[IO.File]::WriteAllText("$PSScriptRoot\$notes", $news)
Step "Paket $version" {
    dotnet vpk pack --runtime win-x64 --packId GodblessPanel --packTitle godbless --packAuthors Omercekadam --packVersion $version `
        --packDir $app --mainExe godbless.exe --icon src\Godbless\Assets\godbless.ico `
        --framework 'net10.0-x64-desktop,webview2' --aumid godbless.panel --noPortable --releaseNotes $notes -o $out
}

if ($Publish) {
    # Anahtar dosyaya ya da ekrana yazilmaz; yalnizca bu adimda ortam degiskeninde durur.
    $env:VPK_TOKEN = gh auth token
    try {
        Step "GitHub surumu v$version" {
            dotnet vpk upload github --repoUrl $repo --publish --tag "v$version" --releaseName "godbless $version" -o $out
        }
    }
    finally { Remove-Item Env:VPK_TOKEN -ErrorAction SilentlyContinue }
}

Write-Host ""
Write-Host "Tamam: $out" -ForegroundColor Green
