using System;
using System.Threading.Tasks;
using DiceGame.Plugins.Dice.Contracts.Commands;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

namespace DiceGame.Plugins.Dice.Handlers.Commands {
    sealed class RollDiceHandler : CommandHandler<RollDice, DiceRoll> {
        static readonly Random Random = new Random();

        public override Task<Result<DiceRoll>> HandleAsync(IEnvelope<RollDice> envelope) {
            var sides = envelope.Message.Sides;
            if (sides < 1) {
                return Task.FromResult<Result<DiceRoll>>(new DiceRoll.Invalid(sides));
            }
            lock (Random) {
                return Task.FromResult<Result<DiceRoll>>(new DiceRoll.Rolled(Random.Next(1, sides + 1)));
            }
        }
    }
}
