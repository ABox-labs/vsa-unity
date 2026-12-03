# Checks that a new union case breaks the build (DiceUnions sample, C# 15).
# It adds the case Cocked to DiceRoll, but not to the switch in Describe.Roll, and runs a batch compile.
# The check passes if the compile fails with CS8509 for Cocked. The script always puts the file back.
#
#   ./check-missing-case.ps1 [-Unity <path of Unity.exe>]
#
# Close the Editor of this project first. Exit code 0: the build failed as expected.
# This branch: the default Editor is the patched copy that setup-patched-editor.ps1 makes.
param(
    [string]$Unity = "C:\Dev\unity-editors\6000.6.6f1-dotnet11\Editor\Unity.exe"
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$file = Join-Path $root "Assets\Samples\DiceUnions\DiceUnions.cs"
$log = Join-Path $root "Logs\missing-case.log"
$declaration = "public union DiceRoll(Rolled, Invalid) : IResponse;"

$original = [IO.File]::ReadAllText($file)
if (-not $original.Contains($declaration)) { throw "No '$declaration' in $file" }
try {
    $broken = $original.Replace($declaration, "public sealed record Cocked;`npublic union DiceRoll(Rolled, Invalid, Cocked) : IResponse;")
    [IO.File]::WriteAllText($file, $broken)
    & $Unity -batchmode -quit -nographics -projectPath $root -logFile $log | Out-Null
    $code = $LASTEXITCODE
} finally {
    [IO.File]::WriteAllText($file, $original)
}

$errors = Select-String -Path $log -Pattern "error CS" | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique
"Unity exit code: $code"
$errors | ForEach-Object { "  $_" }
if ($code -ne 0 -and ($errors -match "CS8509" -and $errors -match "Cocked")) {
    "Missing-case check: ok (the build stops on the new case)"
    exit 0
}
"Missing-case check: FAIL (expected a failed build with CS8509 for Cocked)"
exit 1
