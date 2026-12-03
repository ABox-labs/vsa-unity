using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ModernCSharp.Tests;

// The C# 14 slice of the ModernCSharp module, through the Umpire bus over LocalHost.
public sealed class ModernSliceTests {
    const float WaitSeconds = 10;

    [UnityTest]
    public IEnumerator A_primary_constructor_handler_answers_through_the_bus() {
        var sample = new ModernCSharpSample();
        sample.Start();

        var many = sample.Score(2, 5, 6);
        var same = sample.Score(4, 1, 4);
        var single = sample.Score(3);
        var end = Time.realtimeSinceStartup + WaitSeconds;
        while (!(many.IsCompleted && same.IsCompleted && single.IsCompleted) && Time.realtimeSinceStartup < end) {
            yield return null;
        }
        sample.Stop();

        Assert.That(many.IsCompleted && same.IsCompleted && single.IsCompleted, Is.True, "No reply in 10 s.");
        Assert.That(many.Result.Value, Is.EqualTo(new RollScore(13, "many")), many.Result.ToString());
        Assert.That(same.Result.Value, Is.EqualTo(new RollScore(9, "same ends")));
        Assert.That(single.Result.Value, Is.EqualTo(new RollScore(3, "single 3")));
    }
}
