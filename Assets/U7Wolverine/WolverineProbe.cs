using System;
using System.Threading.Tasks;
using JasperFx.CodeGeneration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Wolverine;

namespace U7Probe.Wolverine
{
    public sealed record Ping(string Text);
    public sealed record Pong(string Text);

    public static class PingHandler
    {
        public static Pong Handle(Ping ping) => new Pong("pong " + ping.Text);
    }

    public static class Probe
    {
        public static string Run() => "dynamic: " + Mode(TypeLoadMode.Dynamic) + " || static: " + Mode(TypeLoadMode.Static);

        static string Mode(TypeLoadMode mode)
        {
            try
            {
                var task = Task.Run(() => RunAsync(mode));
                if (!task.Wait(TimeSpan.FromSeconds(60))) return "timeout";
                return task.Result;
            }
            catch (Exception e)
            {
                var inner = e is AggregateException a && a.InnerException != null ? a.InnerException : e;
                var lines = inner.ToString().Split('\n'); return "FAIL " + string.Join(" / ", lines, 0, Math.Min(8, lines.Length)).Replace("\r", "");
            }
        }

        static async Task<string> RunAsync(TypeLoadMode mode)
        {
            // Unity has no entry assembly; JasperFx reads it. .NET 9+ lets us set it.
            if (System.Reflection.Assembly.GetEntryAssembly() == null) System.Reflection.Assembly.SetEntryAssembly(typeof(Probe).Assembly);
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Logging.ClearProviders();
            builder.Environment.ApplicationName = "U7Probe.Wolverine";
            builder.Environment.ContentRootPath = Environment.CurrentDirectory;
            builder.UseWolverine(opts =>
            {
                opts.ApplicationAssembly = typeof(Probe).Assembly;
                opts.Discovery.DisableConventionalDiscovery();
                opts.Discovery.IncludeType(typeof(PingHandler));
                opts.CodeGeneration.TypeLoadMode = mode;
                if (mode == TypeLoadMode.Dynamic) opts.UseRuntimeCompilation();
            });
            using var host = builder.Build();
            await host.StartAsync();
            var bus = host.Services.GetRequiredService<IMessageBus>();
            var pong = await bus.InvokeAsync<Pong>(new Ping("wolverine"));
            await host.StopAsync();
            return pong.Text;
        }
    }
}
