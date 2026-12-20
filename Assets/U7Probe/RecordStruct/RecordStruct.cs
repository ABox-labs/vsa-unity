namespace U7Probe.RecordStruct { public record struct R(int A); public static class Probe { public static string Run() => new R(3).ToString(); } }
