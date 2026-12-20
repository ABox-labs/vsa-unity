using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;

namespace U7Probe.Generics
{
    public sealed class Article { }
    public struct Score { public int Value; }
    public sealed class FooBar { }
    public struct Loose { public int Value; }
    public interface IBox<T> { string Name { get; } }
    public sealed class Box<T> : IBox<T> { public string Name => typeof(T).Name; }
    public interface IPair<TA, TB> { string Name { get; } }
    public sealed class Pair<TA, TB> : IPair<TA, TB> { public string Name => typeof(TA).Name + "+" + typeof(TB).Name; }

    public static class Probe
    {
        static string Case(string name, Func<string> body)
        {
            try { return name + "=" + body(); }
            catch (Exception e) { return name + "=FAIL " + e.GetType().Name + ": " + e.Message; }
        }

        static string One(Action<IServiceCollection> register, Type service)
        {
            var services = new ServiceCollection();
            register(services);
            using var provider = services.BuildServiceProvider();
            var item = provider.GetRequiredService(service);
            return (string)service.GetProperty("Name").GetValue(item);
        }

        static string List(Action<IServiceCollection> register, Type service)
        {
            var services = new ServiceCollection();
            register(services);
            using var provider = services.BuildServiceProvider();
            var items = (IEnumerable)provider.GetRequiredService(typeof(IEnumerable<>).MakeGenericType(service));
            return items.Cast<object>().Count() + " items";
        }

        static void OpenBox(IServiceCollection s) => s.AddSingleton(typeof(IBox<>), typeof(Box<>));

        public static string Run()
        {
            var cases = new[]
            {
                Case("D1", () => One(OpenBox, typeof(IBox<Article>))),
                Case("D2", () => One(OpenBox, typeof(IBox<Score>))),
                Case("D3", () => One(OpenBox, typeof(IBox<int>))),
                Case("D4", () => One(s => s.AddSingleton<IBox<Score>, Box<Score>>(), typeof(IBox<Score>))),
                Case("D5", () => One(s => { OpenBox(s); s.AddSingleton<IBox<Score>, Box<Score>>(); }, typeof(IBox<Score>))),
                Case("D6", () => List(s => { OpenBox(s); s.AddSingleton<IBox<Score>, Box<Score>>(); }, typeof(IBox<Score>))),
                Case("D7", () => List(s => { OpenBox(s); s.AddSingleton<IBox<Article>, Box<Article>>(); }, typeof(IBox<Article>))),
                Case("D8", () => List(OpenBox, typeof(IBox<FooBar>))),
                Case("D9", () => List(s => s.AddSingleton(typeof(IPair<,>), typeof(Pair<,>)), typeof(IPair<Article, Score>))),
                Case("D10", () => List(s => s.AddSingleton(typeof(IPair<,>), typeof(Pair<,>)), typeof(IPair<Article, Article>))),
                Case("D11", () => List(OpenBox, typeof(IBox<List<Score>>))),
                Case("R1", () => ((IBox<Loose>)Activator.CreateInstance(typeof(Box<>).MakeGenericType(typeof(Loose)))).Name),
            };
            return "DI " + typeof(ServiceCollection).Assembly.GetName().Version + " / " + typeof(ServiceProvider).Assembly.GetName().Name + " " + typeof(ServiceProvider).Assembly.GetName().Version + " :: " + string.Join(" | ", cases);
        }
    }
}
