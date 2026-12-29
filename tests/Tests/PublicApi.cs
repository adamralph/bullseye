using Fixtures.Xunit;
using PublicApiGenerator;
using Xunit;

namespace Tests;

public static class PublicApi
{
    [Fact]
    public static Task Surface()
    {
        var options = new ApiGeneratorOptions { IncludeAssemblyAttributes = false };

        var publicApi = typeof(Bullseye.Targets).Assembly.GeneratePublicApi(options);

        return Assert.ExpectedAsync(publicApi);
    }
}
