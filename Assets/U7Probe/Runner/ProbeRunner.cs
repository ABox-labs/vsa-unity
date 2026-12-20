using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

namespace U7Probe
{
    public static class ProbeRunner
    {
        static void Line(string s) => Debug.Log("[U7PROBE] " + s);

        public static void Run()
        {
            Line("Environment.Version=" + Environment.Version);
            Line("FrameworkDescription=" + RuntimeInformation.FrameworkDescription);
            Line("RuntimeIdentifier=" + typeof(RuntimeInformation).GetProperty("RuntimeIdentifier")?.GetValue(null));
            Line("CoreLib=" + typeof(object).Assembly.FullName + " @ " + typeof(object).Assembly.Location);
            Line("ImageRuntimeVersion=" + typeof(object).Assembly.ImageRuntimeVersion);
            Line("Application.unityVersion=" + Application.unityVersion);
            Line("Mono type present=" + (Type.GetType("Mono.Runtime") != null));
            Line("RuntimeFeature.IsDynamicCodeSupported=" + RuntimeFeature.IsDynamicCodeSupported + " IsDynamicCodeCompiled=" + RuntimeFeature.IsDynamicCodeCompiled);
            foreach (var f in new[] { "DefaultImplementationsOfInterfaces", "VirtualStaticsInInterfaces", "ByRefFields", "CovariantReturnsOfClasses", "NumericIntPtr", "ByRefLikeGenerics" })
                Line("RuntimeFeature." + f + "=" + RuntimeFeature.IsSupported(f));
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("Microsoft.Extensions")).OrderBy(a => a.GetName().Name))
                Line("Loaded " + asm.FullName + " @ " + (asm.IsDynamic ? "dynamic" : asm.Location));

            var probes = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("U7Probe.") && a.GetName().Name != "U7Probe.Runner")
                .OrderBy(a => a.GetName().Name);
            foreach (var asm in probes)
            {
                var name = asm.GetName().Name;
                try
                {
                    var t = asm.GetTypes().First(x => x.Name == "Probe");
                    Line(name + " PASS " + t.GetMethod("Run").Invoke(null, null));
                }
                catch (Exception e)
                {
                    var inner = e is System.Reflection.TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : e;
                    Line(name + " FAIL " + inner.GetType().Name + ": " + inner.Message);
                }
            }
            Line("done");
        }
    }
}
