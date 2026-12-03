# Checks that C# 15 needs both the patched Editor and csc.rsp: neither one is enough alone.
#   A: the stock Editor, with the csc.rsp files (-langVersion:15). Expected: the build fails.
#   B: the patched Editor, with the csc.rsp files of the C# 14/15 samples moved away. Unity then asks for C# 9.
#      Expected: the build fails on the C# 14/15 syntax.
# The script always puts the csc.rsp files back. Close the Editor of this project first.
#
#   ./check-needs-both.ps1 [-Stock <Unity.exe>] [-Patched <Unity.exe>]
#
# Exit code 0: both builds failed as expected.
param(
    [string]$Stock = "C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe",
    [string]$Patched = "C:\Dev\unity-editors\6000.6.6f1-dotnet11\Editor\Unity.exe"
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$rsps = Get-ChildItem (Join-Path $root "Assets\Samples") -Recurse -Filter csc.rsp | ForEach-Object FullName

function Invoke-Compile([string]$name, [string]$unity) {
    $log = Join-Path $root "Logs\needs-both-$name.log"
    & $unity -batchmode -quit -nographics -projectPath $root -logFile $log | Out-Null
    $code = $LASTEXITCODE
    $errors = Select-String -Path $log -Pattern "error CS[0-9]+" | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique
    "== $name : Unity exit code $code, $(@($errors).Count) distinct error lines"
    $errors | Select-Object -First 8 | ForEach-Object { "  $_" }
    $script:failed += [int]($code -ne 0)
}

$script:failed = 0
"csc.rsp files: $(@($rsps).Count)"
Invoke-Compile "A-stock-with-cscrsp" $Stock

$saved = @{}
try {
    # Unity deletes the .meta file of a removed csc.rsp, so keep both and put both back (the same GUID).
    foreach ($file in $rsps + ($rsps | ForEach-Object { "$_.meta" })) {
        $saved[$file] = [IO.File]::ReadAllBytes($file)
        Remove-Item $file
    }
    Invoke-Compile "B-patched-without-cscrsp" $Patched
} finally {
    foreach ($file in $saved.Keys) { [IO.File]::WriteAllBytes($file, $saved[$file]) }
}

if ($script:failed -eq 2) { "Needs-both check: ok (each setup alone fails)"; exit 0 }
"Needs-both check: FAIL (a setup compiled alone)"
exit 1
