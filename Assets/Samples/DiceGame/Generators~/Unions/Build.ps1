# Builds the [Union] generator with the dotnet of the Unity Editor and copies the DLL to App/Analyzers/.
# Usage: ./Build.ps1 [-Editor <path of the Unity Editor folder>]
param(
    [string]$Editor = "C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor"
)
$ErrorActionPreference = "Stop"

$dotnet = Join-Path $Editor "Data\DotNetSdk\dotnet.exe"
$out = Join-Path $PSScriptRoot "bin"
$target = Join-Path $PSScriptRoot "..\..\App\Analyzers"

# nuget.org only: the repo nuget.config also has a source that needs a token.
& $dotnet build (Join-Path $PSScriptRoot "Unions.csproj") -c Release -o $out `
    --source https://api.nuget.org/v3/index.json -nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed ($LASTEXITCODE)" }

New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $out "DiceGame.Unions.dll") $target -Force
Write-Host "Copied DiceGame.Unions.dll to $((Resolve-Path $target).Path)"
