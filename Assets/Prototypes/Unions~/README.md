# C# 15 unions prototype

This folder checks real C# 15 unions in Unity 6000.6. It needs an Editor that is patched with the .NET 11 SDK.

| Assembly | Contains |
|---|---|
| `DiceUnions` | The `DiceUnions` module: `union DiceRoll(Rolled, Invalid) : IResponse`, `union IdOrName(int, string)`, `union Outcome<T>(T, Problem)`, and a request handler that gives a `DiceRoll` |
| `DiceUnions.Tests` | 6 EditMode tests. One sends `RollDice` through the Umpire bus over `LocalHost` |

Each `csc.rsp` sets `-langVersion:15`, `-nullable:enable` and `-warnaserror:CS8509`. With CS8509 as an error, a union case that a `switch` does not handle stops the build.

## How unions work

The case types are plain types that already exist. They do not derive from the union or from a shared base:

```csharp
public sealed record Rolled(int Value);
public sealed record Invalid(int Sides);
public union DiceRoll(Rolled, Invalid) : IResponse;

DiceRoll roll = new Rolled(4);          // a case converts to the union
var text = roll switch {                // no discard arm
    Rolled r => $"rolled {r.Value}",
    Invalid i => $"invalid {i.Sides}",
};
```

The compiler makes the union a struct with:

- one constructor for each case,
- an `object Value` property,
- the `IUnion` interface and `[Union]` attribute from `System.Runtime.CompilerServices`.

The Unity class library does not have `IUnion` and `UnionAttribute`, so `Polyfills.cs` declares them.

Rules from the tests:

- A missing case gives CS8509. By default this is a warning, so `csc.rsp` makes it an error.
- `default(DiceRoll)` has `Value == null`. It matches no case, and a `switch` on it throws.
- A switch on a generic union `Outcome<T>` gives CS8655 (null not covered), because `T` can be null.
- C# 9 code can use a union only with its constructors, for example `new DiceRoll(new Invalid(0))`. The conversion from a case is a C# 15 feature.

## The patched Editor

| Item | Value |
|---|---|
| SDK | .NET 11.0.100 (C# 15), with the .NET 8.0.34 runtime for the Umpire engine, in `C:\Dev\dotnet11` (no system install) |
| Editor | A copy of `6000.6.6f1` at `C:\Dev\unity-editors\6000.6.6f1-dotnet11`, without the Android and Linux modules |
| Patch | [unity-csharp-patch](https://github.com/kandreyc/unity-csharp-patch), built from source at `2388d00` |

To make the copy again:

1. Install the SDK and the runtime to a folder with `dotnet-install.ps1 -Version 11.0.100 -InstallDir C:\Dev\dotnet11`, then `-Channel 8.0 -Runtime dotnet` with the same folder.
2. Copy `C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor` to `C:\Dev\unity-editors\6000.6.6f1-dotnet11\Editor`.
3. Set `DOTNET_ROLL_FORWARD=Major`.
4. Run the patcher with the .NET 11 host: `C:\Dev\dotnet11\dotnet.exe UnityEditorPatch.dll apply --editor "C:/Dev/unity-editors/6000.6.6f1-dotnet11"`.

The patcher takes the SDK of the `dotnet` that it finds first. Windows looks in the folder of the running host before `PATH`. So the host must be `C:\Dev\dotnet11\dotnet.exe`.

The folder is off (`Unions~`), so the stock Editor compiles the project. To run the tests:

1. Rename `Unions~` to `Unions`.
2. Run the tests with the patched Editor:

```powershell
./run-tests.ps1 -Unity "C:\Dev\unity-editors\6000.6.6f1-dotnet11\Editor\Unity.exe"
```

3. Rename the folder back to `Unions~`, and delete the `.meta` files that Unity wrote.

## Results (2026-12-03)

| Check | Result |
|---|---|
| Full script compile (Tundra) | 13.8 s cold, then 6.4 to 7.0 s. The stock Editor takes 6.8 to 7.0 s |
| `run-tests.ps1` | 103 of 103 pass, with the 6 union tests |
| Union through the Umpire bus | Pass in EditMode and in an IL2CPP player |
| A new case `Cocked` with no switch change | The build stops: `error CS8509 ... the pattern 'DiceUnions.Cocked' is not covered` |
| IL2CPP player check, with a temporary union check | `union-bus` and `union-cases` pass. The `modules` line fails only because the shell scan also finds `DiceUnions` |
