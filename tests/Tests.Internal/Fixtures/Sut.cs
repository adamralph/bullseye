using System.Reflection;
using Bullseye;
using Fixtures;

namespace Tests.Internal.Fixtures;

internal static class Sut
{
    private static IReadOnlyCollection<Assembly> Assemblies { get; } =
    [
        // Bullseye
        typeof(Targets).Assembly
    ];

    private static IReadOnlyCollection<TypeInfo> Types { get; } =
    [
        .. Assemblies.SelectMany(a => a.DefinedTypes).Where(t => !t.IsCompilerGenerated() && !t.HasGeneratedName())
    ];

    internal static IEnumerable<TypeInfo> TypesInInternalNamespaces { get; } =
        Types.Where(t => t.Namespace != null && t.Namespace.Contains("Internal", StringComparison.OrdinalIgnoreCase));
}
