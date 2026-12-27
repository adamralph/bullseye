namespace Bullseye.Internal;

internal abstract class Target(string name, string description, IReadOnlyCollection<string> dependencies)
{
    internal string Name { get; } = name;

    internal string Description { get; } = description;

    internal IReadOnlyCollection<string> Dependencies { get; } = dependencies;

    internal abstract Task RunAsync(bool dryRun, bool parallel, SemaphoreSlim parallelTargets, Output output, Func<Exception, bool> messageOnly, IReadOnlyCollection<Target> dependencyPath);

    public override string ToString() => Name;
}
