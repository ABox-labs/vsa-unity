// The Unity class library does not have these types. The C# 15 compiler needs them for each union declaration.
namespace System.Runtime.CompilerServices {
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
    public sealed class UnionAttribute : Attribute { }

    public interface IUnion {
        object? Value { get; }
    }

    static class IsExternalInit { }
}
