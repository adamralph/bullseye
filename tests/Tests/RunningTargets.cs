using Bullseye;
using Xunit;

namespace Tests;

public static class RunningTargets
{
    [Fact]
    public static async Task Default()
    {
        // arrange
        var (@default, other) = (false, false);

        var targets = new Targets();
        targets.Add("default", () => @default = true);
        targets.Add(nameof(other), () => other = true);

        // act
        await targets.RunWithoutExitingAsync([]);

        // assert
        Assert.True(@default);
        Assert.False(other);
    }

    [Fact]
    public static async Task Specific()
    {
        // arrange
        var (first, second, third) = (false, false, false);

        var targets = new Targets();
        targets.Add(nameof(first), () => first = true);
        targets.Add(nameof(second), () => second = true);
        targets.Add(nameof(third), () => third = true);

        // act
        await targets.RunWithoutExitingAsync([nameof(first), nameof(second),]);

        // assert
        Assert.True(first);
        Assert.True(second);
        Assert.False(third);
    }

    [Fact]
    public static async Task TargetNameAbbreviation()
    {
        // arrange
        var (foo, bar) = (false, false);

        var targets = new Targets();
        targets.Add(nameof(foo), () => foo = true);
        targets.Add(nameof(bar), () => bar = true);

        // act
        await targets.RunWithoutExitingAsync([nameof(foo)[..1],]);

        // assert
        Assert.True(foo);
        Assert.False(bar);
    }

    [Fact]
    public static async Task TargetNameAbbreviationWithTargetMatchingAbbreviation()
    {
        // arrange
        var (foo, foo1) = (false, false);

        var targets = new Targets();
        targets.Add(nameof(foo), () => foo = true);
        targets.Add(nameof(foo1), () => foo1 = true);

        // act
        await targets.RunWithoutExitingAsync([nameof(foo),]);

        // assert
        Assert.True(foo);
        Assert.False(foo1);
    }

    [Fact]
    public static async Task AmbiguousTargetNameAbbreviation()
    {
        // arrange
        var targets = new Targets();
        targets.Add("foo1", () => { });
        targets.Add("foo2", () => { });

        // act
        var exception = await Record.ExceptionAsync(() => targets.RunWithoutExitingAsync(["f",]));

        // assert
        Assert.NotNull(exception);
        Assert.Contains("ambiguous target", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public static async Task SingleNonExistent()
    {
        // arrange
        var existing = false;

        var targets = new Targets();
        targets.Add(nameof(existing), () => existing = true);

        // act
        var exception = await Record.ExceptionAsync(() => targets.RunWithoutExitingAsync([nameof(existing), "non-existing",]));

        // assert
        Assert.NotNull(exception);
        Assert.Contains("non-existing", exception.Message, StringComparison.Ordinal);
        Assert.False(existing);
    }

    [Fact]
    public static async Task MultipleNonExistent()
    {
        // arrange
        var existing = false;

        var targets = new Targets();
        targets.Add(nameof(existing), () => existing = true);

        // act
        var exception = await Record.ExceptionAsync(
            () => targets.RunWithoutExitingAsync([nameof(existing), "non-existing", "also-non-existing",]));

        // assert
        Assert.NotNull(exception);
        Assert.Contains("non-existing", exception.Message, StringComparison.Ordinal);
        Assert.Contains("also-non-existing", exception.Message, StringComparison.Ordinal);
        Assert.False(existing);
    }

    [Fact]
    public static async Task DryRun()
    {
        // arrange
        var ran = false;

        var targets = new Targets();
        targets.Add("target", () => ran = true);

        // act
        await targets.RunWithoutExitingAsync(["target", "-n",]);

        // assert
        Assert.False(ran);
    }

    [Fact]
    public static async Task UnknownOption()
    {
        // arrange
        var ran = false;

        var targets = new Targets();
        targets.Add("target", () => ran = true);

        // act
        var exception = await Record.ExceptionAsync(() => targets.RunWithoutExitingAsync(["target", "-b",]));

        // assert
        Assert.NotNull(exception);
        Assert.Contains("Unknown option -b", exception.Message, StringComparison.Ordinal);
        Assert.Contains(". \"--help\" for usage", exception.Message, StringComparison.Ordinal);
        Assert.False(ran);
    }

    [Fact]
    public static async Task UnknownOptions()
    {
        // arrange
        var ran = false;

        var targets = new Targets();
        targets.Add("target", () => ran = true);

        // act
        var exception = await Record.ExceptionAsync(() => targets.RunWithoutExitingAsync(["target", "-b", "-z",]));

        // assert
        Assert.NotNull(exception);
        Assert.Contains("Unknown options -b -z", exception.Message, StringComparison.Ordinal);
        Assert.Contains(". \"--help\" for usage", exception.Message, StringComparison.Ordinal);
        Assert.False(ran);
    }

    [Fact]
    public static async Task Repeated()
    {
        // arrange
        var count = 0;
        var targets = new Targets();
        targets.Add("default", () => ++count);

        // act
        await targets.RunWithoutExitingAsync(["default",]);
        await targets.RunWithoutExitingAsync(["default",]);

        // assert
        Assert.Equal(2, count);
    }

    [Fact]
    public static async Task QuietSuppressesBullseyeOutput()
    {
        // arrange
        await using var writer = new StringWriter();

        var targets = new Targets();
        targets.Add("default", async () => await writer.WriteLineAsync("target output"));

        // act
        await targets.RunWithoutExitingAsync(["--quiet", "--console",], outputWriter: writer);

        // assert
        Assert.Equal($"target output{Environment.NewLine}", writer.ToString());
    }

    [Fact]
    public static async Task QuietKeepsGitHubActionsGroups()
    {
        // arrange
        await using var writer = new StringWriter();
        var targets = new Targets();
        targets.Add("default", async () => await writer.WriteLineAsync("target output"));

        // act
        await targets.RunWithoutExitingAsync(["--quiet", "--github-actions",], outputWriter: writer);

        // assert
        var output = writer.ToString();
        Assert.Contains("target output", output, StringComparison.Ordinal);
        Assert.Contains("::group::", output, StringComparison.Ordinal);
        Assert.Contains("::endgroup::", output, StringComparison.Ordinal);
        Assert.DoesNotContain("Starting...", output, StringComparison.Ordinal);
        Assert.DoesNotContain("Succeeded", output, StringComparison.Ordinal);
    }

    [Fact]
    public static async Task QuietShowsErrors()
    {
        // arrange
        await using var writer = new StringWriter();

        var targets = new Targets();
        targets.Add("fail", () => throw new InvalidOperationException("bad"));

        // act
        var exception = await Record.ExceptionAsync(() => targets.RunWithoutExitingAsync(["fail", "--quiet", "--no-color"], outputWriter: writer));

        // assert
        Assert.NotNull(exception);
        var output = writer.ToString();
        Assert.Contains("bad", output, StringComparison.Ordinal);
        Assert.Contains("FAILED!", output, StringComparison.Ordinal);
        Assert.DoesNotContain("Starting...", output, StringComparison.Ordinal);
        Assert.DoesNotContain("Outcome", output, StringComparison.Ordinal);
    }

    [Fact]
    public static async Task QuietStillShowsHelp()
    {
        // arrange
        await using var writer = new StringWriter();
        var targets = new Targets();
        targets.Add("target", () => { });

        // act
        await targets.RunWithoutExitingAsync(["--help", "--quiet", "--no-color"], outputWriter: writer);

        // assert
        var output = writer.ToString();
        Assert.Contains("Usage:", output, StringComparison.Ordinal);
        Assert.Contains("--quiet", output, StringComparison.Ordinal);
    }

    [Fact]
    public static async Task QuietStillListsTargets()
    {
        // arrange
        await using var writer = new StringWriter();
        var targets = new Targets();
        targets.Add("target", () => { });

        // act
        await targets.RunWithoutExitingAsync(["--list-targets", "--quiet", "--no-color"], outputWriter: writer);

        // assert
        Assert.Contains("target", writer.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public static async Task QuietAndVerboseLastOneWins()
    {
        // arrange
        await using var quietWriter = new StringWriter();
        await using var verboseWriter = new StringWriter();
        var targets = new Targets();
        targets.Add("target", () => { });

        // act
        await targets.RunWithoutExitingAsync(["target", "--verbose", "--quiet", "--no-color",], outputWriter: quietWriter);
        await targets.RunWithoutExitingAsync(["target", "--quiet", "--verbose", "--no-color",], outputWriter: verboseWriter);

        // assert
        Assert.DoesNotContain("Starting...", quietWriter.ToString(), StringComparison.Ordinal);
        Assert.Contains("Starting...", verboseWriter.ToString(), StringComparison.Ordinal);
    }
}
