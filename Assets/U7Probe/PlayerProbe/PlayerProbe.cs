using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

namespace U7Probe
{
    public static class PlayerProbe
    {
        static readonly string[] Names =
        {
            "RecordStruct", "FileScoped", "Required", "CollectionExpr", "FieldKeyword", "ExtensionBlocks",
            "StaticAbstract", "DefaultInterface", "LockType", "RandomShared", "Net9Apis", "Net10Apis", "Emit", "MsExtensions", "Generics", "Wolverine",
        };

        static void Line(string s) => Debug.Log("[U7PLAYER] " + s);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Log()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-u7probe") < 0) return;
            Line("Environment.Version=" + Environment.Version);
            Line("FrameworkDescription=" + RuntimeInformation.FrameworkDescription);
            Line("CoreLib=" + typeof(object).Assembly.FullName);
            Line("Backend=" + (Type.GetType("Mono.Runtime") != null ? "Mono" : "not Mono"));
            Line("RuntimeFeature.IsDynamicCodeSupported=" + RuntimeFeature.IsDynamicCodeSupported + " IsDynamicCodeCompiled=" + RuntimeFeature.IsDynamicCodeCompiled);
            foreach (var f in new[] { "DefaultImplementationsOfInterfaces", "VirtualStaticsInInterfaces" })
                Line("RuntimeFeature." + f + "=" + RuntimeFeature.IsSupported(f));
            var loaded = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var n in Names)
            {
                var name = "U7Probe." + n;
                try
                {
                    var asm = loaded.FirstOrDefault(a => a.GetName().Name == name) ?? System.Reflection.Assembly.Load(name);
                    var t = asm.GetType(name + ".Probe", true);
                    Line(name + " PASS " + t.GetMethod("Run").Invoke(null, null));
                }
                catch (Exception e)
                {
                    var inner = e is System.Reflection.TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : e;
                    Line(name + " FAIL " + inner.GetType().Name + ": " + inner.Message);
                }
            }
            Line("done");
            Application.Quit(0);
        }
    }
}
