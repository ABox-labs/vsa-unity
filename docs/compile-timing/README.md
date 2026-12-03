# Compile times: stock Editor, SDK 10 patch, SDK 11 patch

This branch (`claude/compile-timing`) measures the compile time of three Unity 6000.6.6f1 Editors on the same C# 9 code. It is not for merge.

## Result

| Compile | Stock | SDK 10 (C# 14) | SDK 11 (C# 15) |
|---|---|---|---|
| Full script compile (Tundra), median | 6.49 s | 6.53 s | 6.79 s |
| Incremental script compile (Tundra), median | 1.17 s | 1.17 s | **0.76 s** |
| Full, wall time, median | 23.8 s | 19.4 s | 22.5 s |
| Incremental, wall time, median | 15.8 s | 11.5 s | 20.6 s |

- **The script compile does not become slower.** A full compile takes the same time on the three Editors. An incremental compile is 35% faster with SDK 11.
- **The wall time differs, but not because of the compile.** The differences come from the Editor start and quit (see [Wall time](#wall-time)).

## The Editors

| Label | Editor | Compiler |
|---|---|---|
| `stock` | `C:\Program Files\Unity\Hub\Editor\6000.6.6f1` | Roslyn 4.10, .NET 8.0.21 runtime |
| `sdk10-cs14` | `C:\Dev\unity-editors\6000.6.6f1-csharp-patch` | unity-csharp-patch with SDK 10.0.404 |
| `sdk11-cs15` | `C:\Dev\unity-editors\6000.6.6f1-dotnet11` | unity-csharp-patch with SDK 11.0.100 (Roslyn 5.12) |

The two copies do not have the Android and Linux modules. The stock Editor has them.

## The method

`time-compiles.ps1` does these steps for each Editor:

1. One warm-up full compile (not counted).
2. Five full compiles: it deletes `Library/Bee` and `Library/ScriptAssemblies`, then starts a batch compile.
3. Five incremental compiles: it adds one empty line to `RollHandler.cs` (DiceGame), then starts a batch compile. 7 items compile.

| Value | Source |
|---|---|
| Tundra | The `Tundra build success (N seconds)` line of the Editor log: the script compile only |
| Wall | From the start of `Unity.exe -batchmode -quit` to its exit |

```powershell
./docs/compile-timing/time-compiles.ps1 -Runs 5
```

## Wall time

One more run of each Editor with `-timestamps` shows where the wall time goes. Each Editor ran two incremental compiles. The table uses the second run, because the first run after an Editor change makes the build graph again (`dotnet` 7 s, compile 11.5 s).

| Step | Stock | SDK 10 | SDK 11 |
|---|---|---|---|
| Wall time | 14.8 s | 11.0 s | 20.4 s |
| Licensing check at the start | 2.3 s | none | none |
| `Killing ADB server` at the quit (Android module) | 2.1 s | none | none |
| Wait after `Pipeline Server stopped` at the quit | 0.2 s | 0.2 s | **10.1 s** |

- The stock Editor is about 4 s slower than SDK 10 because of the Android module and the licensing check. These are not compile steps.
- The SDK 11 Editor waits 10 s at each quit. This wait occurs after the compile, the asset refresh and the Umpire check. The cause is not known. It looks like a 10 s time-out of a process that the Editor stops, for example the compiler server.
- In a normal Editor session, a quit occurs once. So the 10 s wait does not change the compile loop.

## Run 1 and run 2

Run 1 waited with `& $unity ... | Out-Null`. That wait can also wait for child processes that keep the output pipe open. So run 2 waits for the `Unity.exe` process only. Both runs give the same results, so the pipe did not change the times.

| Compile | Run 1 (pipe) | Run 2 (process) |
|---|---|---|
| Stock, full / incremental, Tundra | 6.81 / 1.19 s | 6.49 / 1.17 s |
| SDK 10, full / incremental, Tundra | 6.81 / 1.13 s | 6.53 / 1.17 s |
| SDK 11, full / incremental, Tundra | 6.98 / 0.81 s | 6.79 / 0.76 s |
| Stock, full / incremental, wall | 24.4 / 15.7 s | 23.8 / 15.8 s |
| SDK 10, full / incremental, wall | 19.9 / 11.2 s | 19.4 / 11.5 s |
| SDK 11, full / incremental, wall | 22.7 / 21.1 s | 22.5 / 20.6 s |

## Files

| File | Contains |
|---|---|
| [`time-compiles.ps1`](time-compiles.ps1) | The timing script |
| [`results/runs.csv`](results/runs.csv), [`results/summary.txt`](results/summary.txt) | Run 2: each compile, and the medians |
| [`results/runs-1-piped.csv`](results/runs-1-piped.csv), [`results/summary-1-piped.txt`](results/summary-1-piped.txt) | Run 1 |
| [`results/stamped/`](results/stamped/) | The `-timestamps` logs: two incremental runs for each Editor |

Date: 2026-12-03. Computer: the Windows 11 development computer of this project. All runs used batch mode.
