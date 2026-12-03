using System.Collections;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DiceUnions.Tests;

// Checks real C# 15 unions in the Unity Mono runtime, and a union result that goes through the Umpire bus.
public sealed class DiceUnionsTests {
    const float WaitSeconds = 10;

    [Test]
    public void Cases_are_plain_records_with_no_shared_base() {
        Assert.That(typeof(Rolled).BaseType, Is.EqualTo(typeof(object)));
        Assert.That(typeof(Invalid).BaseType, Is.EqualTo(typeof(object)));
        Assert.That(typeof(DiceRoll).IsValueType, Is.True);
        Assert.That(typeof(IUnion).IsAssignableFrom(typeof(DiceRoll)), Is.True);
    }

    [Test]
    public void A_case_converts_to_the_union_and_the_switch_finds_it() {
        DiceRoll rolled = new Rolled(4);
        DiceRoll invalid = new Invalid(0);

        Assert.That(rolled.Value, Is.EqualTo(new Rolled(4)));
        Assert.That(Describe.Roll(rolled), Is.EqualTo("rolled 4"));
        Assert.That(Describe.Roll(invalid), Is.EqualTo("a die needs 1 side or more, not 0"));
    }

    [Test]
    public void Value_type_and_string_cases() {
        Assert.That(Describe.Key(7), Is.EqualTo("id 7"));
        Assert.That(Describe.Key("ana"), Is.EqualTo("name ana"));
    }

    [Test]
    public void Generic_union_holds_a_value_or_a_problem() {
        Outcome<int> ok = 5;
        Outcome<int> problem = new Problem("dice.sides");

        Assert.That(Describe.Of(ok), Is.EqualTo("ok 5"));
        Assert.That(Describe.Of(problem), Is.EqualTo("problem dice.sides"));
    }

    [Test]
    public void Default_union_has_no_case() {
        DiceRoll none = default;
        Assert.That(none.Value, Is.Null);
    }

    [UnityTest]
    public IEnumerator A_union_result_goes_through_the_Umpire_bus() {
        var sample = new DiceUnionsSample();
        sample.Start();

        var good = sample.Roll(6);
        var bad = sample.Roll(0);
        var end = Time.realtimeSinceStartup + WaitSeconds;
        while (!(good.IsCompleted && bad.IsCompleted) && Time.realtimeSinceStartup < end) {
            yield return null;
        }
        sample.Stop();

        Assert.That(good.IsCompleted && bad.IsCompleted, Is.True, "No reply in 10 s.");
        Assert.That(good.Result.IsSuccess, Is.True, good.Result.ToString());
        Assert.That(good.Result.Value.Value, Is.TypeOf<Rolled>());
        Assert.That(((Rolled)good.Result.Value.Value!).Value, Is.InRange(1, 6));
        Assert.That(bad.Result.Value.Value, Is.EqualTo(new Invalid(0)));
    }
}
