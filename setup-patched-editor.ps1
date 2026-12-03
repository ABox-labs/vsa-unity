# Makes a copy of the Unity Editor whose compiler is the Roslyn of the .NET 11 SDK (C# 15), with unity-csharp-patch.
# The Hub Editor does not change: the patch changes the copy only. Each step that is already done is skipped.
#
#   ./setup-patched-editor.ps1 [-Source <Hub Editor folder>] [-Target <copy folder>] [-Dotnet <SDK folder>]
#
# After it: ./run-tests.ps1 and ./player-check.ps1 use the copy by default (this branch only).
param(
    [string]$Source = "C:\Program Files\Unity\Hub\Editor\6000.6.6f1",
    [string]$Target = "C:\Dev\unity-editors\6000.6.6f1-dotnet11",
    [string]$Dotnet = "C:\Dev\dotnet11",
    [string]$Sdk = "11.0.100",
    [string]$PatchCommit = "2388d00b64832ac1c0794b2ef4d473a1ff07bfeb"
)
$ErrorActionPreference = "Stop"
$work = Join-Path $env:TEMP "unity-csharp-patch-setup"
New-Item -ItemType Directory -Force $work | Out-Null

# 1. The .NET 11 SDK, and the .NET 8 runtime for the Umpire engine (net8.0), in one folder. No system install.
if (-not (Test-Path (Join-Path $Dotnet "sdk\$Sdk"))) {
    $install = Join-Path $work "dotnet-install.ps1"
    Invoke-WebRequest https://dot.net/v1/dotnet-install.ps1 -OutFile $install
    & $install -Version $Sdk -InstallDir $Dotnet -NoPath
    & $install -Channel 8.0 -Runtime dotnet -InstallDir $Dotnet -NoPath
}

# 2. A copy of the Editor, without the Android and Linux modules.
$editor = Join-Path $Target "Editor"
if (-not (Test-Path (Join-Path $editor "Unity.exe"))) {
    $from = Join-Path $Source "Editor"
    robocopy $from $editor /E /MT:16 /NFL /NDL /NJH /NJS /NP /R:1 /W:1 `
        /XD (Join-Path $from "Data\PlaybackEngines\AndroidPlayer") (Join-Path $from "Data\PlaybackEngines\LinuxStandaloneSupport") | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed ($LASTEXITCODE)" }
}

# 3. The patcher, built from source at a known commit.
$repo = Join-Path $work "unity-csharp-patch"
$patcher = Join-Path $work "patcher\UnityEditorPatch.dll"
if (-not (Test-Path $patcher)) {
    if (-not (Test-Path $repo)) { git clone -q https://github.com/kandreyc/unity-csharp-patch.git $repo }
    git -C $repo checkout -q $PatchCommit
    dotnet build (Join-Path $repo "UnityEditorPatch") -c Release -o (Join-Path $work "patcher") -nologo `
        --source https://api.nuget.org/v3/index.json | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "patcher build failed ($LASTEXITCODE)" }
}

# 4. The patch. The patcher takes the SDKs of the first 'dotnet' that it finds, and Windows looks in the folder of the
# running host first. So the host must be the .NET 11 one. The patcher targets net10.0: roll it forward to 11.
if (-not (Test-Path (Join-Path $editor "Data\__patch_backup"))) {
    $env:DOTNET_ROLL_FORWARD = "Major"
    & (Join-Path $Dotnet "dotnet.exe") $patcher apply --editor $Target
    if ($LASTEXITCODE -ne 0) { throw "patch failed ($LASTEXITCODE)" }
}

# 5. The patch replaces DotNetSdk\shared with the frameworks of the .NET 11 folder, which has no ASP.NET Core 8.
# The Burst compiler client (Tools\Burst\Client\bcl.dll) needs ASP.NET Core 8: without it, each player build logs
# "Unexpected error in Burst compilation". Put the ASP.NET Core 8 of the Editor back from the patch backup.
$aspNet = Join-Path $editor "Data\DotNetSdk\shared\Microsoft.AspNetCore.App"
if (-not (Get-ChildItem $aspNet -Directory -Filter "8.*" -ErrorAction SilentlyContinue)) {
    $saved = Get-ChildItem (Join-Path $editor "Data\__patch_backup\DotNetSdk\shared\Microsoft.AspNetCore.App") -Directory -Filter "8.*" |
        Select-Object -First 1
    Copy-Item -Recurse $saved.FullName (Join-Path $aspNet $saved.Name)
}

$roslyn = Get-Item (Join-Path $editor "Data\DotNetSdk\sdk\8.0.318\Roslyn\bincore\Microsoft.CodeAnalysis.CSharp.dll")
"Patched Editor: $editor\Unity.exe (Roslyn $($roslyn.VersionInfo.ProductVersion))"
