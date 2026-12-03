using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace ModernCSharp.Tests;   // C# 10: file-scoped namespace

// Each test uses one or more C# 10-14 features and checks the result at run time in the Unity Mono runtime.
// The assembly compiles only with a patched Editor (csc.rsp: -langVersion:14).
public sealed class ModernFeatureTests {
    // C# 12: primary constructor. A VSA handler can take its services like this.
    sealed class Greeter(string name) {
        public string Hi() => $"hi {name}";
    }

    // C# 10: record struct
    readonly record struct Point(int X, int Y);

    // C# 14: the field keyword
    sealed class Counter {
        public int Value { get; set => field = Math.Max(0, value); }
    }

    // C# 11: required members (with the polyfill attributes in Polyfills.cs)
    sealed class Settings {
        public required string Name { get; init; }
    }

    sealed class Box {
        public int Value;
    }

    [Test]
    public void Primary_constructor_keeps_its_parameter() {
        Assert.That(new Greeter("dice").Hi(), Is.EqualTo("hi dice"));
    }

    [Test]
    public void Collection_expressions_and_spread() {
        int[] a = [1, 2, 3];
        List<int> b = [.. a, 4];
        Assert.That(b, Is.EqualTo(new[] { 1, 2, 3, 4 }));
    }

    [Test]
    public void List_patterns_match_the_ends() {
        int[] rolls = [1, 5, 6];
        Assert.That(rolls is [1, .., 6], Is.True);
        Assert.That(rolls is [_, var middle, _] && middle == 5, Is.True);
    }

    [Test]
    public void Raw_string_literal_keeps_quotes() {
        var json = """{"sides": 6}""";
        Assert.That(json, Is.EqualTo("{\"sides\": 6}"));
    }

    [Test]
    public void Record_struct_has_value_equality() {
        Assert.That(new Point(1, 2), Is.EqualTo(new Point(1, 2)));
    }

    [Test]
    public void Field_keyword_runs_the_setter_logic() {
        var counter = new Counter { Value = -3 };
        Assert.That(counter.Value, Is.EqualTo(0));
    }

    [Test]
    public void Extension_members_add_a_property() {
        Assert.That(4.IsEven, Is.True);
        Assert.That(DiceMath.Max(1, 9, 4), Is.EqualTo(9));
    }

    [Test]
    public void Null_conditional_assignment_skips_null() {
        Box? none = null;
        var some = new Box();
        none?.Value = 3;
        some?.Value = 3;
        Assert.That(some.Value, Is.EqualTo(3));
    }

    [Test]
    public void Params_span_takes_any_count() {
        Assert.That(DiceMath.Sum(1, 2, 3), Is.EqualTo(6));
    }

    [Test]
    public void Required_member_is_set() {
        var settings = new Settings { Name = "dice" };
        Assert.That(settings.Name, Is.EqualTo("dice"));
    }

    [Test]
    public void File_local_type_is_usable_in_its_file() {
        Assert.That(Hidden.Answer, Is.EqualTo(42));
    }
}

// C# 11: file-local type
file static class Hidden {
    public const int Answer = 42;
}

static class DiceMath {
    // C# 13: params collections
    public static int Sum(params ReadOnlySpan<int> values) {
        var total = 0;
        foreach (var v in values) total += v;
        return total;
    }

    // C# 14: extension members (an extension property and a static extension method)
    extension(int n) {
        public bool IsEven => n % 2 == 0;
    }

    extension(Math) {
        public static int Max(params ReadOnlySpan<int> values) {
            var max = int.MinValue;
            foreach (var v in values) max = Math.Max(max, v);
            return max;
        }
    }
}
