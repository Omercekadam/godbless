# godbless performans olcumu (plan Gorev 18 Adim 3).
# godbless.exe ve onun alt surecleri (WebView2: msedgewebview2) icin belirli araliklarla
# toplam CPU (tum mantiksal cekirdeklere gore yuzde) ve ozel bellek (MB) ornekler;
# sonunda ortalama / medyan / en yuksek degerleri yazar.
#
# Kullanim:
#   ./tools/olcum.ps1 -Label normal               (10 dk, 10 sn aralik)
#   ./tools/olcum.ps1 -Label oyun -Minutes 10
#   ./tools/olcum.ps1 -Label deneme -Minutes 1 -IntervalSec 5
# Hicbir dosyaya yazmaz; son satirdaki tablo satiri docs/olcumler.md'ye elle eklenir.

param(
    [string]$Label = 'olcum',
    [double]$Minutes = 10,
    [int]$IntervalSec = 10
)

$ErrorActionPreference = 'Stop'

function Get-Kind($proc) {
    # Surec turu: godbless, browser, renderer, gpu-process, utility (NetworkService) ...
    if ($proc.Name -eq 'godbless.exe') { return 'godbless' }
    $line = [string]$proc.CommandLine
    if ($line -notmatch '--type=([\w-]+)') { return 'browser' }
    $kind = $Matches[1]
    if ($line -match '--utility-sub-type=([\w.]+)') { $kind += ' (' + $Matches[1].Split('.')[-1] + ')' }
    return $kind
}

$script:kinds = @{}

function Get-Tree {
    # godbless kok surec(ler)i ve tum alt surecleri (CIM ParentProcessId ile).
    $all = Get-CimInstance Win32_Process -Property ProcessId, ParentProcessId, Name, CommandLine
    $roots = @($all | Where-Object { $_.Name -eq 'godbless.exe' } | ForEach-Object { [int]$_.ProcessId })
    if ($roots.Count -eq 0) { return @() }
    foreach ($p in $all) { if (-not $script:kinds.ContainsKey([int]$p.ProcessId)) { $script:kinds[[int]$p.ProcessId] = Get-Kind $p } }
    $children = @{}
    foreach ($p in $all) {
        $parent = [int]$p.ParentProcessId
        if (-not $children.ContainsKey($parent)) { $children[$parent] = New-Object System.Collections.Generic.List[int] }
        $children[$parent].Add([int]$p.ProcessId)
    }
    $result = New-Object System.Collections.Generic.List[int]
    $queue = New-Object System.Collections.Generic.Queue[int]
    foreach ($r in $roots) { $queue.Enqueue($r) }
    while ($queue.Count -gt 0) {
        $id = $queue.Dequeue()
        if ($result.Contains($id)) { continue }
        $result.Add($id)
        if ($children.ContainsKey($id)) { foreach ($c in $children[$id]) { $queue.Enqueue($c) } }
    }
    return $result.ToArray()
}

function Get-Snapshot {
    # pid -> (cpu ms, ozel bellek bayt). Arada kapanan surec sessizce atlanir.
    $snap = @{}
    foreach ($id in (Get-Tree)) {
        try {
            $p = [System.Diagnostics.Process]::GetProcessById($id)
            $snap[$id] = [pscustomobject]@{ Cpu = $p.TotalProcessorTime.TotalMilliseconds; Mem = $p.PrivateMemorySize64 }
        } catch { }
    }
    return $snap
}

function Get-Stats([double[]]$values) {
    $sorted = $values | Sort-Object
    $n = $sorted.Count
    $median = if ($n % 2 -eq 1) { $sorted[($n - 1) / 2] } else { ($sorted[$n / 2 - 1] + $sorted[$n / 2]) / 2 }
    return [pscustomobject]@{
        Avg    = ($values | Measure-Object -Average).Average
        Median = $median
        Max    = ($values | Measure-Object -Maximum).Maximum
    }
}

$cores = [Environment]::ProcessorCount
$samples = [math]::Max(1, [int][math]::Floor($Minutes * 60 / $IntervalSec))

$prev = Get-Snapshot
if ($prev.Count -eq 0) { Write-Host 'godbless.exe calismiyor.' -ForegroundColor Red; exit 1 }
$prevTime = [Diagnostics.Stopwatch]::StartNew()
$started = Get-Date

Write-Host ("{0}: {1} ornek x {2} sn, {3} mantiksal cekirdek" -f $Label, $samples, $IntervalSec, $cores)
$cpuList = New-Object System.Collections.Generic.List[double]
$memList = New-Object System.Collections.Generic.List[double]

for ($i = 1; $i -le $samples; $i++) {
    Start-Sleep -Seconds $IntervalSec
    $now = Get-Snapshot
    $elapsedMs = $prevTime.Elapsed.TotalMilliseconds
    $prevTime.Restart()
    if ($now.Count -eq 0) { Write-Host 'godbless.exe kapandi; olcum durdu.' -ForegroundColor Red; break }

    $cpuMs = 0.0
    $memBytes = 0.0
    $topId = 0
    $topMs = -1.0
    foreach ($id in $now.Keys) {
        $before = if ($prev.ContainsKey($id)) { $prev[$id].Cpu } else { 0 }
        $delta = [math]::Max(0, $now[$id].Cpu - $before)
        if ($delta -gt $topMs) { $topMs = $delta; $topId = $id }
        $cpuMs += $delta
        $memBytes += $now[$id].Mem
    }
    $cpu = 100.0 * $cpuMs / ($elapsedMs * $cores)
    $mem = $memBytes / 1MB
    $cpuList.Add($cpu)
    $memList.Add($mem)
    # Sicramada en cok CPU yiyen sureci de yaz (tani icin).
    $note = if ($cpu -ge 1) { '  en cok: {0} %{1:N2}' -f $script:kinds[$topId], (100.0 * $topMs / ($elapsedMs * $cores)) } else { '' }
    Write-Host ("[{0,3}/{1}] surec {2,2}  CPU %{3,6:N2}  bellek {4,6:N0} MB{5}" -f $i, $samples, $now.Count, $cpu, $mem, $note)
    $prev = $now
}

# Olcum sirasinda performans modu degistiyse sonuc o etiketi temsil etmez.
$logPath = Join-Path $env:APPDATA 'godbless\logs\godbless.log'
if (Test-Path -LiteralPath $logPath) {
    $from = $started.ToString('yyyy-MM-dd HH:mm:ss')
    $changes = Get-Content -LiteralPath $logPath -Encoding UTF8 | Where-Object { $_ -match 'Performans modu:' -and $_.Substring(0, 19) -ge $from }
    foreach ($c in $changes) { Write-Host "UYARI: olcum sirasinda mod degisti: $c" -ForegroundColor Yellow }
}

if ($cpuList.Count -eq 0) { exit 1 }
$c = Get-Stats $cpuList.ToArray()
$m = Get-Stats $memList.ToArray()

Write-Host ''
Write-Host ("CPU %   ort {0:N2}  medyan {1:N2}  en yuksek {2:N2}" -f $c.Avg, $c.Median, $c.Max)
Write-Host ("Bellek  ort {0:N0}  medyan {1:N0}  en yuksek {2:N0} MB" -f $m.Avg, $m.Median, $m.Max)
Write-Host ''
Write-Host 'docs/olcumler.md tablo satiri:'
Write-Host ("| {0} | {1} | {2} dk | {3:N2} / {4:N2} / {5:N2} | {6:N0} / {7:N0} / {8:N0} |" -f `
        (Get-Date -Format 'yyyy-MM-dd HH:mm'), $Label, [math]::Round($cpuList.Count * $IntervalSec / 60, 1), `
        $c.Avg, $c.Median, $c.Max, $m.Avg, $m.Median, $m.Max)
