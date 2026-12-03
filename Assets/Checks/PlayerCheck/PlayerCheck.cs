using System;
using System.Collections;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using CheckProbe;
using Sample;
using Umpire.Config;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Unity;
using Umpire.Vsa.Composition;
using UnityEngine;

namespace Checks {
    // The player check: a smoke test of the Basic sample in a built player (IL2CPP or Mono).
    // It writes one CHECK line for each item. player-check.ps1 reads the lines. See README.md.
    public sealed class PlayerCheck : MonoBehaviour {
        const float WaitSeconds = 10;

        int failures;

        static IEnumerator WaitAtMostTenSeconds(Func<bool> done) {
            var end = Time.realtimeSinceStartup + WaitSeconds;
            while (!done() && Time.realtimeSinceStartup < end) {
                yield return null;
            }
        }

        static string TextOf<T>(Task<Result<T>> send, Func<T, string> text) =>
            send.IsFaulted ? send.Exception.InnerException.GetType().Name + ": " + send.Exception.InnerException.Message
            : !send.IsCompleted ? "not done"
            : send.Result.IsSuccess ? text(send.Result.Value)
            : send.Result.Error.Message;

        // The shell starts the app in its Start, which runs first (execution order -10000).
        void Start() {
            StartCoroutine(Run());
        }

        IEnumerator Run() {
            Line("backend", Application.isEditor ? "editor" : "player");
            Line("shell", Shell.Owner.GetType().FullName, "Basic.BasicShell");
            Line("running", Shell.AppIsRunning ? "yes" : "no", "yes");
            CheckArguments();
            var types = Shell.Services.GetRequiredService<AppTypes>();
            Line("modules", string.Join(",", types.Modules.Select(m => m.Name).OrderBy(n => n)), "CheckProbe,Counter,Dice,DiceUnions,ModernCSharp,Sample,Views");
            var moves = types.Registered()
                .Where(t => t.IsGenericType && t.GetGenericTypeDefinition().Name.StartsWith("MoveHandler"))
                .Select(t => t.GetGenericArguments()[0].Name)
                .OrderBy(n => n);
            Line("typeArguments", string.Join(",", moves), "Deck,Hand");
            CheckSettings(types);
            yield return SendFromAnotherThread();
            yield return SendStructArguments();
            yield return CheckUnions();
            yield return CheckModern();
            foreach (var (name, value, expected) in FactoryCheck.Run()) {
                Line(name, value, expected);
            }
            Debug.Log(failures == 0 ? "CHECK done ok" : $"CHECK done failures={failures}");
            if (!Application.isEditor) {
                Application.Quit(failures == 0 ? 0 : 1);
            }
        }

        void CheckArguments() {
            if (Application.isEditor) {
                return;
            }
            var arguments = Shell.Services.GetRequiredService<HostArguments>();
            Line("argument", arguments["Probe:Value"] ?? "null", "42");
            Line("argument-order", arguments["Probe:Order"] ?? "null", "process");
            Line("unity-argument", arguments["batchmode"] ?? "null", "null");
        }

        // The settings asset on the shell gives the module settings. The UmpireConfig line binds a TOML table to
        // the settings class by reflection (vsa-template#388): stripping must keep the setters.
        void CheckSettings(AppTypes types) {
            var settings = Shell.Services.GetRequiredService<CheckProbeSettings>();
            Line("setting-asset", settings.Source + " " + settings.Value, "asset 5");
            try {
                var module = types.Modules.OfType<CheckProbeModule>().Single();
                var config = UmpireConfig.Parse("[CheckProbe]\nsource = \"config\"\nvalue = 7\n");
                var bound = new UmpireConfigSettings(config).Get<CheckProbeSettings>(module);
                Line("setting-config", bound == null ? "null" : bound.Source + " " + bound.Value, "config 7");
            } catch (Exception e) {
                Line("setting-config", e.GetType().Name + ": " + e.Message, "config 7");
            }
        }

        // A request through the LocalHost of the shell, from a thread pool thread.
        IEnumerator SendFromAnotherThread() {
            var host = Shell.Owner.Host;
            var ping = Task.Run(() => host.SendAsync(new PingRequest("far")));
            yield return WaitAtMostTenSeconds(() => ping.IsCompleted);
            Line("request", TextOf(ping, pong => pong.Text), "pong far");
        }

        // Handlers closed over struct type arguments, through the bus of a scope.
        // An exception gives a FAIL line, so the player still quits.
        IEnumerator SendStructArguments() {
            const string expected = "moved card 7 to Hand; moved card 3 to Deck";
            IServiceScope scope = null;
            Task<Result<string>> hand = null;
            Task<Result<string>> deck = null;
            try {
                scope = Shell.Services.CreateScope();
                var bus = scope.ServiceProvider.GetRequiredService<IBus>();
                hand = bus.Publish(new Move<Hand>(7), CancellationToken.None);
                deck = bus.Publish(new Move<Deck>(3), CancellationToken.None);
            } catch (Exception e) {
                scope?.Dispose();
                Line("struct-argument", e.GetType().Name + ": " + e.Message, expected);
                yield break;
            }
            yield return WaitAtMostTenSeconds(() => hand.IsCompleted && deck.IsCompleted);
            scope.Dispose();
            Line("struct-argument", TextOf(hand, text => text) + "; " + TextOf(deck, text => text), expected);
        }

        // C# 15 unions of the DiceUnions sample in the player: a union response through the bus of a second app,
        // and the three union kinds. This file stays C# 9, so it makes unions with their constructors.
        IEnumerator CheckUnions() {
            var sample = new DiceUnions.DiceUnionsSample();
            Task<Result<DiceUnions.DiceRoll>> good = null;
            Task<Result<DiceUnions.DiceRoll>> bad = null;
            try {
                sample.Start();
                good = sample.Roll(6);
                bad = sample.Roll(0);
            } catch (Exception e) {
                Line("union-bus", e.GetType().Name + ": " + e.Message, "rolled");
                yield break;
            }
            yield return WaitAtMostTenSeconds(() => good.IsCompleted && bad.IsCompleted);
            StopExtraApp("union-stop", sample.Stop);
            Line("union-bus", TextOf(good, r => DiceUnions.Describe.Roll(r).Split(' ')[0]) + "; " + TextOf(bad, DiceUnions.Describe.Roll),
                "rolled; a die needs 1 side or more, not 0");
            Line("union-cases", DiceUnions.Describe.Key(new DiceUnions.IdOrName(7)) + "; " + DiceUnions.Describe.Key(new DiceUnions.IdOrName("ana"))
                + "; " + DiceUnions.Describe.Of(new DiceUnions.Outcome<int>(new DiceUnions.Problem("dice.sides"))),
                "id 7; name ana; problem dice.sides");
        }

        // The C# 14 slice of the ModernCSharp sample in the player, through the bus of a second app.
        IEnumerator CheckModern() {
            var sample = new ModernCSharp.ModernCSharpSample();
            Task<Result<ModernCSharp.RollScore>> score = null;
            try {
                sample.Start();
                score = sample.Score(4, 1, 4);
            } catch (Exception e) {
                Line("csharp14-bus", e.GetType().Name + ": " + e.Message, "9 same ends");
                yield break;
            }
            yield return WaitAtMostTenSeconds(() => score.IsCompleted);
            StopExtraApp("csharp14-stop", sample.Stop);
            Line("csharp14-bus", TextOf(score, s => s.Total + " " + s.Shape), "9 same ends");
        }

        // The stop of a second extra app throws in IL2CPP, also with the stock Editor and C# 9 code (see
        // docs/csharp-patch/README.md and the claude/il2cpp-second-app-stop branch). The stop gets its own line, so the
        // player still quits and the other lines stay readable.
        void StopExtraApp(string name, Action stop) {
            try {
                stop();
                Line(name, "stopped", "stopped");
            } catch (Exception e) {
                Line(name, e.GetType().Name + ": " + e.Message, "stopped");
            }
        }

        void Line(string name, string value, string expected = null) {
            var ok = expected == null || value == expected;
            if (!ok) {
                failures++;
            }
            Debug.Log($"CHECK {name}={value}" + (ok ? "" : $" FAIL expected={expected}"));
        }
    }
}
