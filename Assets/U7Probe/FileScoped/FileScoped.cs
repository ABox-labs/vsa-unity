namespace U7Probe.FileScoped { file class Hidden { public static int V => 42; } public static class Probe { public static string Run() => "file class " + Hidden.V; } }
