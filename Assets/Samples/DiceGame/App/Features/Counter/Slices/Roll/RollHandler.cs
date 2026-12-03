using System.Threading;
using System.Threading.Tasks;
using DiceGame.Features.Counter.Domain;
using DiceGame.Plugins.Dice.Contracts.Commands;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using Umpire.Vsa.Infrastructure;

namespace DiceGame.Features.Counter.Slices.Roll {
    sealed class RollHandler : RequestHandler<RollRequest, RollResponse> {
        const int Sides = 6;

        readonly IBus bus;
        readonly IRepository<RollLog, int> logs;

        public RollHandler(IBus bus, IRepository<RollLog, int> logs) {
            this.bus = bus;
            this.logs = logs;
        }

        public override async Task<Result<RollResponse>> HandleAsync(IEnvelope<RollRequest> envelope) {
            var roll = await bus.Publish(new RollDice(Sides), envelope.Cancellation);
            if (!roll.IsSuccess) {
                return roll.Error;
            }
            return await roll.Value.Match(
                rolled: r => Log(r.Value, envelope.Cancellation),
                invalid: i => Task.FromResult<Result<RollResponse>>(
                    new Error("dice.sides", $"A die needs 1 side or more, not {i.Sides}.")));
        }

        async Task<Result<RollResponse>> Log(int value, CancellationToken cancellation) {
            var log = await logs.GetAsync(RollLog.OnlyId, cancellation) ?? RollLog.Start();
            log.Add(value);
            logs.Add(log);
            await logs.SaveChangesAsync(cancellation);
            return new RollResponse(log.Last, log.Count);
        }
    }
}
