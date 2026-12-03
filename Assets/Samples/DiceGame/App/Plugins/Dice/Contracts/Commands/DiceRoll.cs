using DiceGame.Unions;

namespace DiceGame.Plugins.Dice.Contracts.Commands {
    // The result of RollDice: a value, or a die that cannot roll. The [Union] generator closes the cases and
    // writes Match, so each caller must give one function for each case.
    [Union]
    public abstract partial record DiceRoll {
        public sealed record Rolled(int Value) : DiceRoll;
        public sealed record Invalid(int Sides) : DiceRoll;
    }
}
