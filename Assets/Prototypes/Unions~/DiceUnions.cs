using System;
using System.Threading.Tasks;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Composition;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Vsa.Handlers.Requests;

// Real C# 15 unions in a VSA module. The case types are plain records: they do not derive from the union or from
// a shared base. The module name is the last part of the namespace: DiceUnions.
namespace DiceUnions;

public sealed class DiceUnionsModule : Module {
}

public sealed record Rolled(int Value);

public sealed record Invalid(int Sides);

public sealed record Problem(string Code);

// The result of a roll. The union is a struct, and it can implement IResponse like any other response.
public union DiceRoll(Rolled, Invalid) : IResponse;

// Cases of a value type and of a sealed class.
public union IdOrName(int, string);

// A generic union: a value or a problem, with no Result<T> wrapper type.
public union Outcome<T>(T, Problem);

public sealed record RollDice(int Sides) : IRequest<DiceRoll>;

// C# 12 primary constructor would also work here. The handler gives a union, and the caller gets it from the bus.
sealed class RollDiceHandler : RequestHandler<RollDice, DiceRoll> {
    static readonly Random Random = new();

    public override Task<Result<DiceRoll>> HandleAsync(IEnvelope<RollDice> envelope) {
        var sides = envelope.Message.Sides;
        DiceRoll roll = sides < 1 ? new Invalid(sides) : new Rolled(Next(sides));
        return Task.FromResult<Result<DiceRoll>>(roll);
    }

    static int Next(int sides) {
        lock (Random) {
            return Random.Next(1, sides + 1);
        }
    }
}

public sealed class DiceUnionsApp : App<VsaKernel> {
}

// Starts the module over LocalHost, like the Raw sample.
public sealed class DiceUnionsSample {
    readonly LocalHost host = new();
    DiceUnionsApp? app;

    public void Start() =>
        app = AppBuilder<DiceUnionsApp>.WithHost(host).WithModules(new FixedModules(new DiceUnionsModule())).Run();

    public Task<Result<DiceRoll>> Roll(int sides) => host.SendAsync(new RollDice(sides));

    public void Stop() => app?.Stop();
}

public static class Describe {
    // No discard arm: with -warnaserror:CS8509, a new case that this switch does not handle stops the build.
    public static string Roll(DiceRoll roll) => roll switch {
        Rolled r => $"rolled {r.Value}",
        Invalid i => $"a die needs 1 side or more, not {i.Sides}",
    };

    public static string Key(IdOrName key) => key switch {
        int id => $"id {id}",
        string name => $"name {name}",
    };

    public static string Of<T>(Outcome<T> outcome) => outcome switch {
        Problem p => $"problem {p.Code}",
        T value => $"ok {value}",
    };
}
