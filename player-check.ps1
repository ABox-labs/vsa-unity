# The player check: a smoke test of the Basic sample in a built Windows player (dev machine).
# It builds the player (IL2CPP by default, managed stripping Minimal), runs it, and reads the CHECK lines of the
# player log. See Assets/Checks/PlayerCheck/README.md.
# For a fast linker check, -Backend Mono2x builds a Mono player: the Unity linker also runs for Mono.
#
#   ./player-check.ps1 [-Unity <path of Unity.exe>] [-Stripping Disabled|Minimal|Low] [-Backend IL2CPP|Mono2x]
#
# Exit code 0: the build succeeded, the player wrote "CHECK done ok" and no FAIL line, and the app stopped.
# This branch: the default Editor is the patched copy that setup-patched-editor.ps1 makes.
param(
    [string]$Unity = "C:\Dev\unity-editors\6000.6.6f1-dotnet11\Editor\Unity.exe",
    [ValidateSet("Disabled", "Minimal", "Low")]  # Disabled: Mono only. IL2CPP cannot turn stripping off
    [string]$Stripping = "Minimal",
    [ValidateSet("IL2CPP", "Mono2x")]
    [string]$Backend = "IL2CPP"
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$out = Join-Path $root "PlayerCheck"
$player = Join-Path $out "Player"
if (Test-Path $player) { Remove-Item -Recurse -Force $player }
New-Item -ItemType Directory -Force $out | Out-Null

$build = Join-Path $out "build.log"
& $Unity -batchmode -nographics -projectPath $root -executeMethod PlayerCheckBuild.Build -checkOutput $player -checkStripping $Stripping -checkBackend $Backend -logFile $build | Out-Null
$built = $LASTEXITCODE
Select-String -Path $build -Pattern "^CHECK " | ForEach-Object { $_.Line }
if ($built -ne 0) {
    Write-Error "The player build failed (exit code $built). See $build."
}

$log = Join-Path $out "player.log"
$run = Start-Process -FilePath (Join-Path $player "PlayerCheck.exe") -ArgumentList "-batchmode", "-nographics", "-logFile", "`"$log`"", "--Probe:Value=42", "--Probe:Order=process" -PassThru
# The player quits by itself. If it does not stop in 2 minutes, the check fails.
if (-not $run.WaitForExit(120000)) {
    Stop-Process -Id $run.Id -Force
    Write-Error "The player did not stop in 2 minutes. See $log."
}
$lines = @(Select-String -Path $log -Pattern "^CHECK " | ForEach-Object { $_.Line })
# The quit destroys the shell, and BasicShell.OnStop logs this line.
$stopped = [bool](Select-String -Path $log -Pattern "^Basic: the app stopped" -Quiet)
$lines += "CHECK stopped=" + $(if ($stopped) { "yes" } else { "no FAIL expected=yes" })
$lines
if ($run.ExitCode -ne 0 -or -not ($lines -contains "CHECK done ok") -or ($lines -match " FAIL ")) {
    Write-Error "The player check failed (player exit code $($run.ExitCode)). See $log."
}
"Player check: ok"
