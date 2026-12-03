# DiceUnions sample (C# 15 unions)

This sample checks real C# 15 unions in Unity 6000.6. It needs the Editor copy that is patched with the .NET 11 SDK: see [docs/csharp-patch/README.md](../../../docs/csharp-patch/README.md).

| Assembly | Contains |
|---|---|
| `DiceUnions` | The `DiceUnions` module: `union DiceRoll(Rolled, Invalid) : IResponse`, `union IdOrName(int, string)`, `union Outcome<T>(T, Problem)`, and a request handler that gives a `DiceRoll` |
| `DiceUnions.Tests` | 6 tests. One sends `RollDice` through the Umpire bus over `LocalHost` |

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

## Checks

| Check | How to run | Result |
|---|---|---|
| 6 tests in the Editor | `./run-tests.ps1` | All pass: [TestResults-EditMode.xml](../../../docs/csharp-patch/results/TestResults-EditMode.xml) |
| A new case breaks the build | `./check-missing-case.ps1` | `error CS8509 ... 'DiceUnions.Cocked' is not covered`: [missing-case.txt](../../../docs/csharp-patch/results/missing-case.txt) |
| Unions in an IL2CPP player | `./player-check.ps1` | `union-bus` and `union-cases` pass: [player-check-4-final.txt](../../../docs/csharp-patch/results/player-check-4-final.txt) |
