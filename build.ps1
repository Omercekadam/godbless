# godbless derleme betigi: arayuz (lint, test, build) + C# (test, publish).
# Herhangi bir adim basarisiz olursa betik durur ve sifirdan farkli kodla cikar.
# Kullanim: ./build.ps1        (cikti: publish\godbless.exe + publish\wwwroot)
param([string]$Output = 'publish')

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

function Step([string]$name, [scriptblock]$run) {
    Write-Host ""
    Write-Host "==> $name" -ForegroundColor Cyan
    & $run
    if ($LASTEXITCODE -ne 0) {
        Write-Host "BASARISIZ: $name (cikis kodu $LASTEXITCODE)" -ForegroundColor Red
        exit $LASTEXITCODE
    }
}

Step 'Arayuz bagimliliklari (npm ci)' { npm --prefix ui ci }
Step 'Arayuz lint' { npm --prefix ui run lint }
Step 'Arayuz testleri' { npm --prefix ui run test }
Step 'Arayuz derlemesi' { npm --prefix ui run build }
Step 'C# testleri' { dotnet test godbless.sln --nologo }
Step 'Yayin (Release, win-x64)' { dotnet publish src/Godbless -c Release -r win-x64 --self-contained false -o $Output --nologo }
# Claude Code'un baslattigi yardimci program; panel bunu sabit bir klasore kopyalar.
Step 'Claude yardimci programi' { dotnet publish src/Godbless.Mcp -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o "$Output\claude" --nologo }

foreach ($f in "$Output\godbless.exe", "$Output\wwwroot\index.html", "$Output\claude\godbless-mcp.exe") {
    if (-not (Test-Path -LiteralPath $f)) {
        Write-Host "BASARISIZ: $f yok" -ForegroundColor Red
        exit 1
    }
}

Write-Host ""
Write-Host "Tamam: $Output\godbless.exe hazir." -ForegroundColor Green
