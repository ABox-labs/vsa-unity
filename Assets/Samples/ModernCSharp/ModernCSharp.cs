using System;
using System.Linq;
using System.Threading.Tasks;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Composition;
using Umpire.Vsa.Contracts.Events;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Vsa.Handlers.Requests;

// A VSA slice in C# 14 (csc.rsp: -langVersion:14). The module name is the last part of the namespace: ModernCSharp.
namespace ModernCSharp;

public sealed class ModernCSharpModule : Module {
}

public sealed record ScoreRolls(int[] Rolls) : IRequest<RollScore>;

public sealed record RollScore(int Total, string Shape) : IResponse;

public sealed record RollsScored(int Total) : IntegrationEvent;

// C# 12: primary constructor. The bus comes from the container, with no field and no constructor body.
sealed class ScoreRollsHandler(IBus bus) : RequestHandler<ScoreRolls, RollScore> {
    public override async Task<Result<RollScore>> HandleAsync(IEnvelope<ScoreRolls> envelope) {
        int[] rolls = [.. envelope.Message.Rolls];      // C# 12: collection expression with spread
        var score = new RollScore(rolls.Total, Shape(rolls));
        await bus.Publish(new RollsScored(score.Total), envelope.Cancellation);
        return score;
    }

    // C# 11: list patterns
    static string Shape(int[] rolls) => rolls switch {
        [] => "none",
        [var one] => $"single {one}",
        [var first, .., var last] when first == last => "same ends",
        [_, _, ..] => "many",
    };
}

// C# 14: extension members. Total reads like a property of int[].
static class RollExtensions {
    extension(int[] rolls) {
        public int Total => rolls.Sum();
    }
}

public sealed class ModernCSharpApp : App<VsaKernel> {
}

// Starts the module over LocalHost, like the Raw sample.
public sealed class ModernCSharpSample {
    readonly LocalHost host = new();
    ModernCSharpApp? app;

    public void Start() =>
        app = AppBuilder<ModernCSharpApp>.WithHost(host).WithModules(new FixedModules(new ModernCSharpModule())).Run();

    public Task<Result<RollScore>> Score(params int[] rolls) => host.SendAsync(new ScoreRolls(rolls));

    public void Stop() => app?.Stop();
}
