# Compares the script compile time of several Unity Editors on the same code.
# For each Editor: 1 warm-up full compile (not counted), then N full compiles, then N incremental compiles.
#   Full:        delete Library/Bee and Library/ScriptAssemblies, then a batch compile.
#   Incremental: add one empty line to one source file, then a batch compile.
# The time is the "Tundra build success (N seconds)" line of the Editor log: the script compile only.
# The wall time also has the Editor start, the asset check and the quit.
#
#   ./docs/compile-timing/time-compiles.ps1 [-Runs 5]
#
# Close each Editor of this project first. Writes results/runs.csv and results/summary.txt.
param(
    [int]$Runs = 5,
    [string]$EditFile = "Assets\Samples\DiceGame\App\Features\Counter\Slices\Roll\RollHandler.cs"
)
$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$results = Join-Path $PSScriptRoot "results"
New-Item -ItemType Directory -Force $results | Out-Null

$editors = [ordered]@{
    "stock"      = "C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe"
    "sdk10-cs14" = "C:\Dev\unity-editors\6000.6.6f1-csharp-patch\Editor\Unity.exe"
    "sdk11-cs15" = "C:\Dev\unity-editors\6000.6.6f1-dotnet11\Editor\Unity.exe"
}

$edit = Join-Path $root $EditFile
$original = [IO.File]::ReadAllText($edit)
$rows = New-Object System.Collections.Generic.List[object]

function Invoke-Compile([string]$label, [string]$unity, [string]$kind, [int]$run) {
    if ($kind -ne "incremental") {
        Remove-Item -Recurse -Force (Join-Path $root "Library\Bee"), (Join-Path $root "Library\ScriptAssemblies") -ErrorAction SilentlyContinue
    }
    $log = Join-Path $root "Logs\timing-$label-$kind-$run.log"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    # Wait for the Unity process only, not for child processes that keep an output pipe open.
    # Run 1 used "| Out-Null" and gave the same wall times (see README.md).
    $process = Start-Process -FilePath $unity -ArgumentList @("-batchmode", "-quit", "-nographics", "-projectPath", "`"$root`"", "-logFile", "`"$log`"") -PassThru -WindowStyle Hidden
    $process.WaitForExit()
    $code = $process.ExitCode
    $watch.Stop()
    $text = [IO.File]::ReadAllText($log)
    $tundra = [regex]::Match($text, "Tundra build success \(([0-9.]+) seconds\), ([0-9]+) items updated")
    [pscustomobject]@{
        editor = $label; kind = $kind; run = $run; exit = $code
        tundra = if ($tundra.Success) { [double]$tundra.Groups[1].Value } else { $null }
        items = if ($tundra.Success) { [int]$tundra.Groups[2].Value } else { $null }
        wall = [math]::Round($watch.Elapsed.TotalSeconds, 1)
    }
}

try {
    foreach ($label in $editors.Keys) {
        $unity = $editors[$label]
        $rows.Add((Invoke-Compile $label $unity "warmup" 0))
        for ($i = 1; $i -le $Runs; $i++) { $rows.Add((Invoke-Compile $label $unity "full" $i)) }
        for ($i = 1; $i -le $Runs; $i++) {
            [IO.File]::AppendAllText($edit, "`n")
            $rows.Add((Invoke-Compile $label $unity "incremental" $i))
        }
        [IO.File]::WriteAllText($edit, $original)
        $rows | Where-Object editor -eq $label | Format-Table -AutoSize | Out-String | Write-Host
    }
} finally {
    [IO.File]::WriteAllText($edit, $original)
}

$rows | Export-Csv (Join-Path $results "runs.csv") -NoTypeInformation

function Get-Median([double[]]$values) {
    $sorted = $values | Sort-Object
    $n = $sorted.Count
    if ($n % 2) { $sorted[[int][math]::Floor($n / 2)] } else { ($sorted[$n / 2 - 1] + $sorted[$n / 2]) / 2 }
}
$summary = foreach ($label in $editors.Keys) {
    foreach ($kind in "full", "incremental") {
        $set = $rows | Where-Object { $_.editor -eq $label -and $_.kind -eq $kind -and $_.tundra -ne $null }
        $t = [double[]]($set | ForEach-Object tundra)
        $w = [double[]]($set | ForEach-Object wall)
        [pscustomobject]@{
            editor = $label; kind = $kind; runs = $t.Count
            tundra_median = [math]::Round((Get-Median $t), 2)
            tundra_min = ($t | Measure-Object -Minimum).Minimum
            tundra_max = ($t | Measure-Object -Maximum).Maximum
            wall_median = [math]::Round((Get-Median $w), 1)
            items = ($set | Select-Object -First 1).items
        }
    }
}
$summary | Format-Table -AutoSize | Out-String | Tee-Object (Join-Path $results "summary.txt")
