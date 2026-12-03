# C# 14 and C# 15 in Unity 6000.6 with unity-csharp-patch

This branch (`claude/csharp-unions-unity-2cbfe1`) is a test bench. It is not for merge. It checks three things:

- whether Unity 6000.6 can compile modern C# with a patched Editor,
- whether real C# 15 unions work in Unity, and
- whether the patch changes the compile times, the tests and the player builds.

## Result

| Question | Answer |
|---|---|
| Can the stock Editor compile C# 15 unions? | No. Its compiler is Roslyn 4.10 (C# 12 at most), and Unity uses C# 9 |
| Can a patched Editor compile C# 14 and 15? | Yes. A `csc.rsp` sets the version for each asmdef. One Editor compiles both |
| Do unions work at run time? | Yes, in the Editor, in a Mono player and in an IL2CPP player, also as a response through the Umpire bus |
| Is the patch enough, or is `csc.rsp` enough? | No. Each one alone fails. See [What is needed](#what-is-needed) |
| Does a new union case break the build? | Yes, with `-warnaserror:CS8509` in `csc.rsp`. A `switch` that does not cover the new case stops the compile |
| Does the patch change compile times? | The script compile: no. Full compile 6.5 s (stock) and 6.8 s (SDK 11). Incremental compile 1.17 s (stock) and 0.76 s (SDK 11). The SDK 11 Editor waits 10 s at each batch quit. See the branch `claude/compile-timing` |
| Do the tests still pass? | Yes, 115 of 115 |
| Does a Mono player pass? | Yes, all lines, with stripping `Disabled` |
| Does the IL2CPP player check pass? | All C# 14 and union lines pass. One line fails: an existing Umpire problem, not the patch (see [Problems found](#problems-found)) |

## What is needed

Three items. Each one alone is not enough.

| Item | What it does | Without it |
|---|---|---|
| The patched Editor | Replaces Roslyn 4.10 with Roslyn 5.12 (SDK 11) | Roslyn 4.10 does not know C# 14 or 15: `error CS1617: Invalid option '15' for /langversion` |
| `csc.rsp` in the asmdef folder | Sets `-langVersion:15` for that assembly | Unity tells each compiler to use C# 9, also the new one: `union` is a syntax error (`CS1001: Identifier expected`) |
| `Polyfills.cs` in the asmdef | Declares `IUnion` and `UnionAttribute`, which the Unity class library does not have | The compiler cannot make the union type |

Why the patch does not set the version: Unity writes `-langversion:9.0` in the `.rsp` file of each assembly. The patch changes the compiler, not this line. Unity adds the lines of `csc.rsp` after it, and the last value wins. From `Library/Bee/artifacts/1900b0aEDbg.dag/DiceUnions.rsp`:

```text
308: -langversion:9.0          (from Unity)
319: -langVersion:15           (from csc.rsp)
320: -nullable:enable          (from csc.rsp)
321: -warnaserror:CS8509       (from csc.rsp)
```

`check-needs-both.ps1` shows this. It compiles the project two times: the stock Editor with the `csc.rsp` files, and the patched Editor without them. Both fail ([needs-both.txt](results/needs-both.txt)).

## The samples

| Sample | C# | Editor | Contains |
|---|---|---|---|
| [`Assets/Samples/DiceUnions`](../../Assets/Samples/DiceUnions/README.md) | 15 | .NET 11 copy | Real unions: `union DiceRoll(Rolled, Invalid) : IResponse`, `union IdOrName(int, string)`, `union Outcome<T>(T, Problem)`, a handler that gives a union, 6 tests |
| [`Assets/Samples/ModernCSharp`](../../Assets/Samples/ModernCSharp/README.md) | 14 | .NET 10 or .NET 11 copy | A VSA handler with a primary constructor, and 12 tests of C# 10 to 14 features |
| [`Assets/Samples/DiceGame`](../../Assets/Samples/DiceGame/README.md) | 9 | Any, also stock | A `[Union]` source generator. It makes a closed record hierarchy, not a real union (see below) |

The two samples have different C# versions on purpose: each assembly has its own `csc.rsp`. So one branch can have both.

## Real unions and the `[Union]` generator

| | C# 15 `union` | `[Union]` generator (DiceGame) |
|---|---|---|
| Case types | Types that already exist, with no relation: `union DiceRoll(Rolled, Invalid)`, also `int` and `string` | Nested records that derive from the union record |
| The union type | A struct with `object Value` and one constructor for each case | An abstract record |
| Exhaustive check | The compiler (CS8509), on each `switch` | A generated `Match` method with one function for each case |
| Compiler | C# 15 (patched Editor) | Any C# 9 compiler (stock Editor) |

## The patched Editor

`setup-patched-editor.ps1` makes a copy of the Hub Editor and patches the copy with [unity-csharp-patch](https://github.com/kandreyc/unity-csharp-patch) (built from source at `2388d00`). The Hub Editor does not change.

```powershell
./setup-patched-editor.ps1
```

| Item | Value |
|---|---|
| SDK | .NET 11.0.100 (C# 15, Roslyn 5.12), with the .NET 8.0.34 runtime for the Umpire engine. In `C:\Dev\dotnet11`, with no system install |
| Editor copy | `C:\Dev\unity-editors\6000.6.6f1-dotnet11`, without the Android and Linux modules (9.3 GB) |
| Other copy | `C:\Dev\unity-editors\6000.6.6f1-csharp-patch`: patched with SDK 10.0.404 (C# 14). Only the first runs used it |

The patch replaces four folders of the Editor (`NetCoreRuntime`, `DotNetSdk\sdk\8.0.318\Roslyn\bincore`, `DotNetSdk\host`, `DotNetSdk\shared`). It also changes the IL of `Unity.SourceGenerators.dll`, so that it accepts file-scoped namespaces. It keeps a backup in `Editor\Data\__patch_backup`.

On this branch, `run-tests.ps1`, `player-check.ps1` and `check-missing-case.ps1` use the .NET 11 copy by default. The stock Editor cannot compile this branch.

## Run the checks

1. `./setup-patched-editor.ps1` (once).
2. `./run-tests.ps1`: EditMode and PlayMode tests.
3. `./player-check.ps1`: IL2CPP player, with the `union-*` and `csharp14-*` lines.
4. `./player-check.ps1 -Backend Mono2x -Stripping Disabled`: Mono player with no stripping. IL2CPP cannot turn stripping off.
5. `./check-missing-case.ps1`: adds a union case, expects a failed build, and puts the file back.
6. `./check-needs-both.ps1`: expects a failed build with the patch only and with `csc.rsp` only.
7. `bash docs/csharp-patch/time-compile.sh <Unity.exe> <label>` (Git Bash): one full script compile.

## Results

All files are in [`results/`](results/). Dates: 2026-12-03.

| Check | Result | File |
|---|---|---|
| Tests, .NET 11 copy | EditMode 67 of 67, PlayMode 48 of 48 | [run-tests.txt](results/run-tests.txt), [TestResults-EditMode.xml](results/TestResults-EditMode.xml), [TestResults-PlayMode.xml](results/TestResults-PlayMode.xml) |
| New union case | Build stops: `error CS8509 ... 'DiceUnions.Cocked' is not covered` | [missing-case.txt](results/missing-case.txt) |
| Patch only, `csc.rsp` only | Both builds fail | [needs-both.txt](results/needs-both.txt) |
| Mono player, stripping `Disabled` | All lines pass, also `csharp14-stop` | [player-check-6-mono-disabled-burst-fixed.txt](results/player-check-6-mono-disabled-burst-fixed.txt) |
| Mono player, before the Burst fix | All lines pass, but the build had 5 Burst errors | [player-check-5-mono-disabled.txt](results/player-check-5-mono-disabled.txt), [burst-error.txt](results/burst-error.txt) |
| IL2CPP player, stripping `Minimal`, after the Burst fix | `union-bus`, `union-cases`, `csharp14-bus` pass. `csharp14-stop` fails (known problem) | [player-check-7-il2cpp-minimal.txt](results/player-check-7-il2cpp-minimal.txt) |
| IL2CPP player, run 4 | The same result | [player-check-4-final.txt](results/player-check-4-final.txt) |
| IL2CPP player, earlier runs | Run 1 and 2 did not finish: the stop of the second extra app threw. Run 3 moved each stop to its own line | [run 1](results/player-check-1-unions-then-modern.txt), [run 2](results/player-check-2-modern-then-unions.txt), [run 3](results/player-check-3-final.txt) |
| Compile times, first check | One run of each Editor: not a fair comparison. The branch `claude/compile-timing` has the fair one | [timings.txt](results/timings.txt) |

## Problems found

### 1. IL2CPP: a second extra app fails in Umpire

When a player starts and stops a second app beside the shell app, its stop (and sometimes its second request) throws `SynchronizationLockException: Object is not locked`. The stack goes through `LocalHost.Dispose` and `ServiceProvider.GetService` into the expression interpreter of Microsoft DI.

The branch `claude/il2cpp-second-app-stop` (file `docs/il2cpp-second-app-stop/README.md`) shows the same failure with the **stock** Editor and plain C# 9 code. So the patch is not the cause. The branch is in the worktree `C:\Dev\vsa-unity.wt\il2cpp-second-app-stop`.

### 2. Umpire rule UMP010201 refuses a union response

The Umpire analyzer gives `UMP010201: DiceRoll is the response of RollDice. Make it a record.` A union is a struct, not a record. If Umpire is to accept union responses, the rule must accept unions.

### 3. The SDK 11 patch removes the framework of the Burst compiler

The patch replaces `DotNetSdk\shared` with the frameworks of the .NET 11 folder. That folder has ASP.NET Core 11 only, and the Burst compiler client needs ASP.NET Core 8. The player build still succeeds, but each Burst compile fails ([burst-error.txt](results/burst-error.txt)).

`setup-patched-editor.ps1` (step 5) copies `Microsoft.AspNetCore.App\8.0.21` back from `__patch_backup`. After this fix, the Mono and IL2CPP builds have 0 errors. The SDK 10 copy does not have this problem: its SDK folder has ASP.NET Core 8.0.26.

### 4. The Mono player does not show the IL2CPP stop problem

`csharp14-stop` passes in the Mono player and fails in the IL2CPP player. This agrees with problem 1: the cause is in the IL2CPP build of Microsoft DI.

### 5. Union rules to know

- A missing case is a warning (CS8509) by default. Each `csc.rsp` here makes it an error.
- `default(DiceRoll)` has `Value == null`. It matches no case, and a `switch` on it throws.
- A switch on a generic union gives CS8655 (null not covered), because `T` can be null.
- Unity does not have `IUnion` and `UnionAttribute`. Each union assembly needs `Polyfills.cs`.
- C# 9 code (for example `PlayerCheck.cs`) can use a union only with its constructors: `new DiceRoll(new Invalid(0))`.

## Limits

- **Zero install.** If the package used C# 14 or 15, each consumer would need a patched Editor. This is only safe in this repository.
- **Each Unity version needs the patch again.** The patcher has a fixed path for each Unity version, for example `sdk\8.0.318`.
- **The patcher takes the first `dotnet`.** Windows looks in the folder of the running host first, so `setup-patched-editor.ps1` runs it with the .NET 11 host.
- **The SDK 11 Editor quits 10 s slower** in batch mode. The compile is not slower. The cause is not known.
- **Not tested:** Android and other players, IDE support (the `.csproj` changes of the patch package), and the Unity Editor UI. All runs used batch mode.
