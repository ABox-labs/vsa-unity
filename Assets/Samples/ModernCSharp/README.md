# ModernCSharp sample (C# 14)

A VSA module in C# 14, and tests for C# 10 to 14 features in the Unity Mono runtime. It needs the patched Editor: see [docs/csharp-patch/README.md](../../../docs/csharp-patch/README.md).

| File | Assembly | Contains |
|---|---|---|
| `ModernCSharp.cs` | `ModernCSharp` | The `ModernCSharp` module: `ScoreRolls` request, a handler with a primary constructor, list patterns, collection expressions, an extension property. `ModernCSharpSample` starts it over `LocalHost` |
| `Tests/ModernFeatureTests.cs` | `ModernCSharp.Tests` | 11 feature tests |
| `Tests/ModernSliceTests.cs` | `ModernCSharp.Tests` | The handler through the Umpire bus |
| `csc.rsp`, `Tests/csc.rsp` | | `-langVersion:14`, `-nullable:enable` for these two assemblies only |
| `Polyfills.cs`, `Tests/Polyfills.cs` | | `IsExternalInit`, and the attributes for required members |

The player check also runs the handler in an IL2CPP player (`csharp14-bus`).

## What the tests use

| C# | Feature |
|---|---|
| 10 | File-scoped namespace, record struct |
| 11 | Raw string literal, list patterns, file-local type, required members |
| 12 | Primary constructor, collection expressions |
| 13 | `params ReadOnlySpan<T>` |
| 14 | `field` keyword, extension members, null-conditional assignment |

## Results

All 12 tests pass in the Editor. `csharp14-bus` passes in IL2CPP. See [the results](../../../docs/csharp-patch/README.md#results).

Features that the patch README lists as not supported, because Mono or IL2CPP do not have the runtime support: generic attributes (crash), static abstract interface members, `ref` fields, inline arrays. This sample does not test them.
