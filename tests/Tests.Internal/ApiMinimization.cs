using Fixtures;
using Tests.Internal.Fixtures;
using Xunit;

namespace Tests.Internal;

public static class ApiMinimization
{
    public static TheoryData<Type> TypesInInternalNamespaces => [.. Sut.TypesInInternalNamespaces];

    [Theory]
    [MemberData(nameof(TypesInInternalNamespaces))]
    public static void TypesInInternalNamespacesAreNotPublic(Type type) => Assert.False(type.IsPubliclyVisible());
}
