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
| Do unions work at run time? | Yes, in the Editor (Mono) and in an IL2CPP player, also as a response through the Umpire bus |
| Does a new union case break the build? | Yes, with `-warnaserror:CS8509` in `csc.rsp` |
| Does the patch change compile times? | No. The full script compile takes 6.4 to 7.0 s without the patch and 6.4 to 8.1 s with it, after one cold first run |
| Do the tests still pass? | Yes, 115 of 115 |
| Does the IL2CPP player check pass? | All C# 14 and union lines pass. One line fails: an existing Umpire problem, not the patch (see [Problems found](#problems-found)) |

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
4. `./check-missing-case.ps1`: adds a union case, expects a failed build, and puts the file back.
5. `bash docs/csharp-patch/time-compile.sh <Unity.exe> <label>` (Git Bash): one full script compile.

## Results

All files are in [`results/`](results/). Dates: 2026-12-03.

| Check | Result | File |
|---|---|---|
| Tests, .NET 11 copy | EditMode 67 of 67, PlayMode 48 of 48 | [run-tests.txt](results/run-tests.txt), [TestResults-EditMode.xml](results/TestResults-EditMode.xml), [TestResults-PlayMode.xml](results/TestResults-PlayMode.xml) |
| New union case | Build stops: `error CS8509 ... 'DiceUnions.Cocked' is not covered` | [missing-case.txt](results/missing-case.txt) |
| IL2CPP player, final | `union-bus`, `union-cases`, `csharp14-bus` pass. `csharp14-stop` fails (known problem) | [player-check-4-final.txt](results/player-check-4-final.txt) |
| IL2CPP player, earlier runs | Run 1 and 2 did not finish: the stop of the second extra app threw. Run 3 moved each stop to its own line | [run 1](results/player-check-1-unions-then-modern.txt), [run 2](results/player-check-2-modern-then-unions.txt), [run 3](results/player-check-3-final.txt) |
| Compile times | Stock 6.4 to 7.0 s. Patched 6.4 to 8.1 s, after a first cold run of 13.8 to 15.0 s | [timings.txt](results/timings.txt) |

## Problems found

### 1. IL2CPP: a second extra app fails in Umpire

When a player starts and stops a second app beside the shell app, its stop (and sometimes its second request) throws `SynchronizationLockException: Object is not locked`. The stack goes through `LocalHost.Dispose` and `ServiceProvider.GetService` into the expression interpreter of Microsoft DI.

The branch `claude/il2cpp-second-app-stop` (file `docs/il2cpp-second-app-stop/README.md`) shows the same failure with the **stock** Editor and plain C# 9 code. So the patch is not the cause. The branch is in the worktree `C:\Dev\vsa-unity.wt\il2cpp-second-app-stop`.

### 2. Umpire rule UMP010201 refuses a union response

The Umpire analyzer gives `UMP010201: DiceRoll is the response of RollDice. Make it a record.` A union is a struct, not a record. If Umpire is to accept union responses, the rule must accept unions.

### 3. Union rules to know

- A missing case is a warning (CS8509) by default. Each `csc.rsp` here makes it an error.
- `default(DiceRoll)` has `Value == null`. It matches no case, and a `switch` on it throws.
- A switch on a generic union gives CS8655 (null not covered), because `T` can be null.
- Unity does not have `IUnion` and `UnionAttribute`. Each union assembly needs `Polyfills.cs`.
- C# 9 code (for example `PlayerCheck.cs`) can use a union only with its constructors: `new DiceRoll(new Invalid(0))`.

## Limits

- **Zero install.** If the package used C# 14 or 15, each consumer would need a patched Editor. This is only safe in this repository.
- **Each Unity version needs the patch again.** The patcher has a fixed path for each Unity version, for example `sdk\8.0.318`.
- **The patcher takes the first `dotnet`.** Windows looks in the folder of the running host first, so `setup-patched-editor.ps1` runs it with the .NET 11 host.
- **Not tested:** Android and other players, a Mono player, IDE support (the `.csproj` changes of the patch package), and the Unity Editor UI. All runs used batch mode.
