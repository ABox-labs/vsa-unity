# Modern C# prototype

This folder checks C# 10 to 14 in Unity 6000.6 with a patched Editor. It has one EditMode test assembly, `ModernCSharp.Tests`. Its `csc.rsp` sets `-langVersion:14` and `-nullable:enable` for this assembly only.

The stock Editor cannot compile this folder: its compiler is Roslyn 4.10 (C# 12 at most), and `-langVersion:14` is not a known value.

## The patched Editor

| Item | Value |
|---|---|
| Patch | [unity-csharp-patch](https://github.com/kandreyc/unity-csharp-patch), built from source at `2388d00` |
| Editor | A copy of `6000.6.6f1` at `C:\Dev\unity-editors\6000.6.6f1-csharp-patch`, without the Android and Linux modules |
| SDK in the copy | `10.0.404` (Roslyn 5, C# 14). The patch takes the newest SDK on the computer |

The patch changes the Editor install, so all projects that use that Editor get the new compiler. Thus the patch is on a copy, not on the Hub Editor.

To make the copy again:

1. Copy `C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor` to `C:\Dev\unity-editors\6000.6.6f1-csharp-patch\Editor`.
2. Build `UnityEditorPatch` from the patch repository with `dotnet build -c Release`.
3. Run `dotnet UnityEditorPatch.dll apply --editor "C:/Dev/unity-editors/6000.6.6f1-csharp-patch"`.

The folder is off (`ModernCSharp~`), so the stock Editor compiles the project. To run the tests with the copy:

1. Rename `ModernCSharp~` to `ModernCSharp`.
2. Run the tests with the patched Editor:

```powershell
./run-tests.ps1 -Unity "C:\Dev\unity-editors\6000.6.6f1-csharp-patch\Editor\Unity.exe"
```

3. Rename the folder back to `ModernCSharp~`, and delete the `.meta` files that Unity wrote.

## Results (2026-12-03)

| Check | Stock Editor | Patched copy |
|---|---|---|
| Full script compile (Tundra) | 6.8 to 7.0 s | 15.0 s cold, then 7.0 to 8.1 s |
| Batch compile, wall time | 24.6 to 24.8 s | 20.6 to 21.8 s after the first run |
| `run-tests.ps1` | 97 of 97 pass | 108 of 108 pass (with the 11 tests of this folder) |
| Umpire engine after each compile | Same warnings | Same warnings |
| IL2CPP player check | Not run in this test | Pass (79 s, build and run) |

## What the tests use

| C# | Feature |
|---|---|
| 10 | File-scoped namespace, record struct |
| 11 | Raw string literal, list patterns, file-local type, required members (with `Polyfills.cs`) |
| 12 | Primary constructor, collection expressions |
| 13 | `params ReadOnlySpan<T>` |
| 14 | `field` keyword, extension members, null-conditional assignment |
