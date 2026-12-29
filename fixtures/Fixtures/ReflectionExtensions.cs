using System.Reflection;

namespace Fixtures;

public static class ReflectionExtensions
{
    public static bool IsPubliclyVisible(this Type type) =>
        type.IsPublic || (type.IsNestedPublic && type.DeclaringType!.IsPubliclyVisible());

    public static bool IsCompilerGenerated(this TypeInfo type) =>
        type.GetCustomAttribute<System.Runtime.CompilerServices.CompilerGeneratedAttribute>() is not null;

#if NET10_0
    public static bool HasGeneratedName(this TypeInfo type) => type.Name.StartsWith('<');
#else
    public static bool HasGeneratedName(this TypeInfo type) => type.Name.StartsWith('<', StringComparison.Ordinal);
#endif
}
