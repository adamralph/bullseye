using Bullseye;
using Xunit;

namespace Tests;

public static class CommandLineTests
{
    [Fact]
    public static void ParseDefaults()
    {
        // arrange
        var args = Enumerable.Empty<string>();

        // act
        var result = CommandLine.Parse(args);

        // assert
        Assert.False(result.Options.Clear);
        Assert.False(result.Options.DryRun);
        Assert.Null(result.Options.Host);
        Assert.False(result.Options.ListDependencies);
        Assert.False(result.Options.ListInputs);
        Assert.False(result.Options.ListTargets);
        Assert.False(result.Options.ListTree);
        Assert.False(result.Options.NoColor);
        Assert.False(result.Options.NoExtendedChars);
        Assert.False(result.Options.Parallel);
        Assert.False(result.Options.SkipDependencies);
        Assert.Equal(Verbosity.Normal, result.Options.Verbosity);

        Assert.False(result.ShowHelp);
        Assert.Empty(result.Targets);
        Assert.Empty(result.UnknownOptions);
    }

    [Fact]
    public static void ParseShortNames()
    {
        // arrange
        var args = new[]
        {
            "-c",
            "-n",
            "--github-actions",
            "-d",
            "-i",
            "-l",
            "-t",
            "-N",
            "-E",
            "-p",
            "-s",
            "-h",
            "target0",
            "target1",
            "-0",
            "-1",
        };

        // act
        var result = CommandLine.Parse(args);

        // assert
        Assert.True(result.Options.Clear);
        Assert.True(result.Options.DryRun);
        Assert.Equal(Host.GitHubActions, result.Options.Host);
        Assert.True(result.Options.ListDependencies);
        Assert.True(result.Options.ListInputs);
        Assert.True(result.Options.ListTargets);
        Assert.True(result.Options.ListTree);
        Assert.True(result.Options.NoColor);
        Assert.True(result.Options.NoExtendedChars);
        Assert.True(result.Options.Parallel);
        Assert.True(result.Options.SkipDependencies);

        Assert.True(result.ShowHelp);
        Assert.Equal(["target0", "target1",], result.Targets);
        Assert.Equal(["-0", "-1",], result.UnknownOptions);
    }

    [Fact]
    public static void ParseLongNames()
    {
        // arrange
        var args = new[]
        {
            "--clear",
            "--dry-run",
            "--github-actions",
            "--list-dependencies",
            "--list-inputs",
            "--list-targets",
            "--list-tree",
            "--no-color",
            "--no-extended-chars",
            "--parallel",
            "--skip-dependencies",
            "--help",
            "target0",
            "target1",
            "--unknown0",
            "--unknown1",
        };

        // act
        var result = CommandLine.Parse(args);

        // assert
        Assert.True(result.Options.Clear);
        Assert.True(result.Options.DryRun);
        Assert.Equal(Host.GitHubActions, result.Options.Host);
        Assert.True(result.Options.ListDependencies);
        Assert.True(result.Options.ListInputs);
        Assert.True(result.Options.ListTargets);
        Assert.True(result.Options.ListTree);
        Assert.True(result.Options.NoColor);
        Assert.True(result.Options.NoExtendedChars);
        Assert.True(result.Options.Parallel);
        Assert.True(result.Options.SkipDependencies);

        Assert.True(result.ShowHelp);
        Assert.Equal(["target0", "target1",], result.Targets);
        Assert.Equal(["--unknown0", "--unknown1",], result.UnknownOptions);
    }

    [Fact]
    public static void ParseQuiet()
    {
        // act
        var shortResult = CommandLine.Parse(["-q",]);
        var longResult = CommandLine.Parse(["--quiet",]);

        // assert
        Assert.Equal(Verbosity.Quiet, shortResult.Options.Verbosity);
        Assert.Equal(Verbosity.Quiet, longResult.Options.Verbosity);
    }

    [Fact]
    public static void ParseVerbose()
    {
        // act
        var shortResult = CommandLine.Parse(["-v",]);
        var longResult = CommandLine.Parse(["--verbose",]);

        // assert
        Assert.Equal(Verbosity.Verbose, shortResult.Options.Verbosity);
        Assert.Equal(Verbosity.Verbose, longResult.Options.Verbosity);
    }

    [Fact]
    public static void LastVerbosityWins()
    {
        // act
        var quietThenVerbose = CommandLine.Parse(["--quiet", "--verbose",]);
        var verboseThenQuiet = CommandLine.Parse(["--verbose", "--quiet",]);

        // assert
        Assert.Equal(Verbosity.Verbose, quietThenVerbose.Options.Verbosity);
        Assert.Equal(Verbosity.Quiet, verboseThenQuiet.Options.Verbosity);
    }
}
