using System.Runtime.InteropServices;
using Bullseye;
using Bullseye.Internal;
using Fixtures.Xunit;
using Xunit;

namespace Tests.Internal;

public static class OutputTests
{
    public static TheoryData<Host> Hosts { get; } = [.. Enum.GetValues<Host>(),];

    [Fact]
    public static async Task DefaultHost()
    {
        // arrange
        await using var writer = new StringWriter();
        var ordinal = 1;

        // act
        foreach (var boolArray in GetAllPermutations(5))
        {
            await writer.WriteSampleOutput(
                noColor: true,
                noExtendedChars: !boolArray[0],
                host: default,
                hostForced: boolArray[1],
                OSPlatform.Create("Unknown"),
                skipDependencies: boolArray[2],
                dryRun: boolArray[3],
                parallel: boolArray[4],
                verbose: true,
                ["arg1", "arg2",],
                ordinal++);
        }

        // assert
        await Assert.ExpectedAsync(writer.ToString());
    }

    [Theory]
    [MemberData(nameof(Hosts))]
    public static async Task AllHosts(Host host)
    {
        // arrange
        await using var writer = new StringWriter();
        var ordinal = 1;

        foreach (var noColor in new[] { true, false, })
        {
            foreach (var osPlatform in new List<OSPlatform>
            {
                OSPlatform.Create("Unknown (RID: unknown)"),
                OSPlatform.Windows,
                OSPlatform.Linux,
                OSPlatform.OSX,
            })
            {
                await writer.WriteSampleOutput(
                    noColor,
                    noExtendedChars: false,
                    host,
                    hostForced: true,
                    osPlatform,
                    skipDependencies: true,
                    dryRun: true,
                    parallel: true,
                    verbose: true,
                    args: [],
                    ordinal++);
            }
        }

        // assert
        await Assert.ExpectedAsync(writer.ToString(), [host]);
    }

    private static async Task WriteSampleOutput(
        this TextWriter writer,
        bool noColor,
        bool noExtendedChars,
        Host host,
        bool hostForced,
        OSPlatform osPlatform,
        bool skipDependencies,
        bool dryRun,
        bool parallel,
        bool verbose,
        IReadOnlyCollection<string> args,
        int ordinal)
    {
        await writer.WriteLineAsync();
        await writer.WriteLineAsync($"noColor: {noColor}");
        await writer.WriteLineAsync($"noExtendedChars: {noExtendedChars}");
        await writer.WriteLineAsync($"host: {host}");
        await writer.WriteLineAsync($"hostForced: {hostForced}");
        await writer.WriteLineAsync($"osPlatform: {osPlatform}");
        await writer.WriteLineAsync($"skipDependencies: {skipDependencies}");
        await writer.WriteLineAsync($"dryRun: {dryRun}");
        await writer.WriteLineAsync($"parallel: {parallel}");
        await writer.WriteLineAsync($"verbose: {verbose}");
        await writer.WriteLineAsync($"args: {string.Join(" ", args)}");
        await writer.WriteLineAsync();

        var output = new Output(
            writer,
            TextWriter.Null,
            args,
            dryRun,
            host,
            hostForced,
            noColor,
            noExtendedChars,
            osPlatform,
            parallel,
            () => $"prefix{ordinal}",
            skipDependencies,
            verbose ? Verbosity.Verbose : Verbosity.Normal);

        await output.WriteSample(dryRun);
    }

    private static async Task WriteSample(this Output output, bool dryRun)
    {
        var badInput = new NoActionTarget("badInput", "", []);
        var badInputDuration = dryRun ? TimeSpan.Zero : TimeSpan.FromMilliseconds(1.234);
        var badInputEx = new InvalidOperationException("badInputEx");
        var badInputId = Guid.ParseExact("AA123".PadRight(32, '0'), "N");

        var badInputsTarget = new NoActionTarget("badInputsTarget", "", []);

        var badTarget = new NoActionTarget("badTarget", "", []);
        var badTargetDuration = dryRun ? TimeSpan.Zero : TimeSpan.FromMilliseconds(3.456);
        var badTargetEx = new InvalidOperationException("badTargetEx");

        var emptyTargets = Enumerable.Empty<Target>();

        var goodInput1 = new NoActionTarget("goodInput1", "", []);
        var goodInput2 = new NoActionTarget("goodInput2", "", []);
        var goodInputDuration1 = dryRun ? TimeSpan.Zero : TimeSpan.FromSeconds(1.234);
        var goodInputDuration2 = dryRun ? TimeSpan.Zero : TimeSpan.FromSeconds(2.345);
        var goodInputId1 = Guid.ParseExact("BB123".PadRight(32, '0'), "N");
        var goodInputId2 = Guid.ParseExact("BB234".PadRight(32, '0'), "N");

        var goodInputsTarget = new NoActionTarget("goodInputsTarget", "", []);

        var goodTarget1 = new NoActionTarget("goodTarget1", "", []);
        var goodTarget2 = new NoActionTarget("goodTarget2", "", []);
        var goodTargetDuration1 = TimeSpan.Zero;
        var goodTargetDuration2 = dryRun ? TimeSpan.Zero : TimeSpan.FromMinutes(1.234);

        var looseInput = new NoActionTarget("looseInput", "", []);
        var looseInputDuration = TimeSpan.Zero;
        var looseInputId = Guid.ParseExact("CC123".PadRight(32, '0'), "N");

        var looseTarget = new NoActionTarget("looseTarget", "", []);

        var looseTargets = new List<Target> { new NoActionTarget("looseTarget", "", []), };

        var noInputsTarget = new NoActionTarget("noInputsTarget", "", []);

        var targets = new List<Target>
        {
            new NoActionTarget("target1", "", []),
            new NoActionTarget("target2", "", []),
            new NoActionTarget("target3", "", []),
        };

        var verboseTargets = new Queue<Target>(
            [
                new NoActionTarget("verboseTarget1", "", []),
                new NoActionTarget("verboseTarget2", "", []),
                new NoActionTarget("verboseTarget3", "", []),
            ]);

        var version = "version";

        await output.HeaderAsync(() => version);

        await output.AwaitingAsync(verboseTargets.Last(), verboseTargets);
        await output.WalkingDependenciesAsync(verboseTargets.Last(), verboseTargets);

        await output.SucceededAsync(emptyTargets);

        await output.SucceededAsync(looseTarget, looseInput, looseInputId, verboseTargets, looseInputDuration);
        await output.SucceededAsync(looseTargets);

        await output.StartingAsync(targets);
        {
            await output.NoInputsAsync(noInputsTarget, verboseTargets);

            await output.SucceededAsync(goodTarget1, verboseTargets, goodTargetDuration1);

            await output.StartingAsync(goodTarget2, verboseTargets);
            await output.SucceededAsync(goodTarget2, verboseTargets, goodTargetDuration2);

            await output.StartingAsync(badTarget, verboseTargets);
            {
                await output.ErrorAsync(badTarget, badTargetEx);
            }
            await output.FailedAsync(badTarget, badTargetEx, badTargetDuration, verboseTargets);

            await output.StartingAsync(goodInputsTarget, goodInput1, goodInputId1, verboseTargets);
            await output.SucceededAsync(goodInputsTarget, goodInput1, goodInputId1, verboseTargets, goodInputDuration1);

            await output.StartingAsync(goodInputsTarget, goodInput2, goodInputId2, verboseTargets);
            await output.SucceededAsync(goodInputsTarget, goodInput2, goodInputId2, verboseTargets, goodInputDuration2);

            await output.StartingAsync(badInputsTarget, goodInput1, goodInputId1, verboseTargets);
            await output.SucceededAsync(badInputsTarget, goodInput1, goodInputId1, verboseTargets, goodInputDuration1);

            await output.StartingAsync(badInputsTarget, badInput, badInputId, verboseTargets);
            {
                await output.ErrorAsync(badInputsTarget, badInput, badInputEx);
            }
            await output.FailedAsync(badInputsTarget, badInput, badInputId, badInputEx, badInputDuration, verboseTargets);
        }
        await output.SucceededAsync(targets);
        await output.FailedAsync(targets);
    }

    private static IEnumerable<bool[]> GetAllPermutations(int size)
    {
        for (var i = 0; i < 1 << size; ++i)
        {
            var value = new bool[size];
            for (var j = 0; j < size; j++)
            {
                value[j] = (i & (1 << j)) != 0;
            }

            yield return value;
        }
    }
}
