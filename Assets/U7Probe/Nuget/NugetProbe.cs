using Humanizer;
namespace U7Probe.Nuget { public static class Probe { public static string Run() => "PackageReference Humanizer: " + "some_title_text".Humanize() + " via " + typeof(StringHumanizeExtensions).Assembly.Location; } }

// rebuild 2
