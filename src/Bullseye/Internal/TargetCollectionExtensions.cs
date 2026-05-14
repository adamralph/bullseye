using System.Runtime.InteropServices;

namespace Bullseye.Internal;

internal static class TargetCollectionExtensions
{
    internal static async Task RunAsync(
        this TargetCollection targets,
        IReadOnlyCollection<string> args,
        Func<Exception, bool> messageOnly,
        Func<string> getMessagePrefix,
        TextWriter outputWriter,
        TextWriter diagnosticsWriter,
        bool exit)
    {
        var (names, options, unknownOptions, showHelp) = ArgsParser.Parse(args);

        await targets.RunAsync(
            args,
            names,
            options,
            unknownOptions,
            showHelp,
            messageOnly,
            getMessagePrefix,
            outputWriter,
            diagnosticsWriter,
            exit).Tax();
    }

    internal static async Task RunAsync(
        this TargetCollection targets,
        IReadOnlyCollection<string> names,
        IOptions options,
        IReadOnlyCollection<string> unknownOptions,
        bool showHelp,
        Func<Exception, bool> messageOnly,
        Func<string> getMessagePrefix,
        TextWriter outputWriter,
        TextWriter diagnosticsWriter,
        bool exit) =>
        await targets.RunAsync(
            [],
            names,
            options,
            unknownOptions,
            showHelp,
            messageOnly,
            getMessagePrefix,
            outputWriter,
            diagnosticsWriter,
            exit).Tax();

    private static async Task RunAsync(
        this TargetCollection targets,
        IReadOnlyCollection<string> args,
        IReadOnlyCollection<string> names,
        IOptions options,
        IReadOnlyCollection<string> unknownOptions,
        bool showHelp,
        Func<Exception, bool> messageOnly,
        Func<string> getMessagePrefix,
        TextWriter outputWriter,
        TextWriter diagnosticsWriter,
        bool exit)
    {
        if (exit)
        {
            try
            {
                await targets.RunAsync(args, names, options, unknownOptions, showHelp, messageOnly, getMessagePrefix, outputWriter, diagnosticsWriter).Tax();
            }
            catch (InvalidUsageException ex)
            {
                await diagnosticsWriter.WriteLineAsync(ex.Message).Tax();
                Environment.Exit(2);
            }
            catch (TargetFailedException)
            {
                Environment.Exit(1);
            }

            Environment.Exit(0);
        }
        else
        {
            await targets.RunAsync(args, names, options, unknownOptions, showHelp, messageOnly, getMessagePrefix, outputWriter, diagnosticsWriter).Tax();
        }
    }

    private static async Task RunAsync(
        this TargetCollection targets,
        IReadOnlyCollection<string> args,
        IReadOnlyCollection<string> names,
        IOptions options,
        IReadOnlyCollection<string> unknownOptions,
        bool showHelp,
        Func<Exception, bool> messageOnly,
        Func<string> getMessagePrefix,
        TextWriter outputWriter,
        TextWriter diagnosticsWriter)
    {
        if (options.Clear)
        {
            try
            {
                Console.Clear();
            }
#pragma warning disable CA1031 // Do not catch general exception types
            catch (Exception ex)
#pragma warning restore CA1031 // Do not catch general exception types
            {
                await diagnosticsWriter.WriteLineAsync($"{getMessagePrefix()}: Failed to clear the console: {ex}").Tax();
            }
        }

        var noColor = options.NoColor;

        if (Environment.GetEnvironmentVariable("NO_COLOR") != null)
        {
            if (options.Verbosity == Verbosity.Verbose)
            {
                await diagnosticsWriter.WriteLineAsync($"{getMessagePrefix()}: NO_COLOR environment variable is set. Colored output is disabled.").Tax();
            }

            noColor = true;
        }

        var host = options.Host.DetectIfNull();

        var osPlatform =
            RuntimeInformation.IsOSPlatform(OSPlatform.FreeBSD)
                ? OSPlatform.FreeBSD
                : RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
                    ? OSPlatform.Linux
                    : RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
                        ? OSPlatform.OSX
                        : RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                            ? OSPlatform.Windows
                            : OSPlatform.Create($"Unknown (RID: {RuntimeInformation.RuntimeIdentifier})");

        var output = new Output(
            outputWriter,
            diagnosticsWriter,
            args,
            options.DryRun,
            host,
            options.Host != null,
            noColor,
            options.NoExtendedChars,
            osPlatform,
            options.Parallel,
            getMessagePrefix,
            options.SkipDependencies,
            options.Verbosity);

        var outputState = await output.InitializeAsync().Tax();

        try
        {
            await output.HeaderAsync(() => typeof(TargetCollection).Assembly.GetInformationalVersion()).Tax();

            await targets.RunAsync(
                names,
                options.DryRun,
                options.ListDependencies,
                options.ListInputs,
                options.ListTargets,
                options.ListTree,
                options.Parallel,
                options.SkipDependencies,
                unknownOptions,
                showHelp,
                messageOnly,
                output).Tax();
        }
        finally
        {
            await outputState.DisposeAsync().Tax();
        }
    }

    private static async Task RunAsync(
        this TargetCollection targets,
        IReadOnlyCollection<string> names,
        bool dryRun,
        bool listDependencies,
        bool listInputs,
        bool listTargets,
        bool listTree,
        bool parallel,
        bool skipDependencies,
        IReadOnlyCollection<string> unknownOptions,
        bool showHelp,
        Func<Exception, bool> messageOnly,
        Output output)
    {
        if (unknownOptions.Count > 0)
        {
            throw new InvalidUsageException($"Unknown option{(unknownOptions.Count > 1 ? "s" : "")} {unknownOptions.Spaced()}. \"--help\" for usage.");
        }

        if (showHelp)
        {
            await output.UsageAsync(targets).Tax();
            return;
        }

        names = targets.Expand(names);

        if (listTree || listDependencies || listInputs || listTargets)
        {
            IEnumerable<string> rootTargets = names.Count > 0 ? names : targets.Select(target => target.Name).OrderBy(name => name);
            var maxDepth = listTree ? int.MaxValue : listDependencies ? 1 : 0;
            var maxDepthToShowInputs = listTree ? int.MaxValue : 0;

            await output.ListAsync(targets, rootTargets, maxDepth, maxDepthToShowInputs, listInputs).Tax();
            return;
        }

        names = names.Count > 0 ? names : ["default",];

        await targets.RunAsync(names, dryRun, parallel, skipDependencies, messageOnly, output).Tax();
    }

    private static List<string> Expand(this TargetCollection targets, IReadOnlyCollection<string> names)
    {
        var expandedNames = new List<string>();
        var ambiguousNames = new List<string>();

        foreach (var name in names)
        {
            var match = targets.SingleOrDefault(target => target.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                expandedNames.Add(name);
                continue;
            }

            var matches = targets.Where(target => target.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase)).ToList();

            if (matches.Count > 1)
            {
                ambiguousNames.Add($"{name} ({matches.Select(target => target.Name).Spaced()})");
                continue;
            }

            expandedNames.Add(matches.Count != 0 ? matches[0].Name : name);
        }

        return ambiguousNames.Count == 0
            ? expandedNames
            : throw new InvalidUsageException($"Ambiguous target{(ambiguousNames.Count > 1 ? "s" : "")}: {ambiguousNames.Spaced()}");
    }
}
