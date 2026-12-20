namespace U7Probe.Required { public class Q { public required int X { get; init; } } public static class Probe { public static string Run() => "required X=" + new Q { X = 5 }.X; } }
