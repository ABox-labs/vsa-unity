using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace U7Probe
{
    public static class PlayerBuild
    {
        public static void Build() => BuildWith("Builds/U7Basic/Basic.exe", null);

        public static void BuildIl2cpp() => BuildWith("Builds/U7Il2cpp/Basic.exe", ScriptingImplementation.IL2CPP);

        static void BuildWith(string path, ScriptingImplementation? backend)
        {
            if (backend.HasValue)
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend.Value);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Samples/Basic/Basic.unity" },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[U7BUILD] result=" + report.summary.result + " backend=" + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) + " stripping=" + PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Standalone) + " seconds=" + report.summary.totalTime.TotalSeconds + " errors=" + report.summary.totalErrors);
            EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
