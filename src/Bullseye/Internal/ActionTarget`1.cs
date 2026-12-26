using System.Diagnostics;

namespace Bullseye.Internal;

internal sealed class ActionTarget<TInput>(string name, string description, IReadOnlyCollection<string> dependencies, IEnumerable<TInput> inputs, Func<TInput, Task> action)
    : Target(name, description, dependencies), IHaveInputs
{
    public IEnumerable<object?> Inputs => inputs.Cast<object?>();

    internal override async Task RunAsync(bool dryRun, bool parallel, SemaphoreSlim parallelTargets, Output output, Func<Exception, bool> messageOnly, IReadOnlyCollection<Target> dependencyPath)
    {
        var inputsList = inputs.ToList();

        if (inputsList.Count == 0)
        {
            await output.NoInputsAsync(this, dependencyPath).Tax();
            return;
        }

        if (parallel)
        {
            var tasks = inputsList.Select(async input =>
            {
                await parallelTargets.WaitAsync().Tax();
                try
                {
                    await RunAsync(input, Guid.NewGuid(), dryRun, output, messageOnly, dependencyPath).Tax();
                }
                finally
                {
                    _ = parallelTargets.Release();
                }
            }).ToList();

            await Task.WhenAll(tasks).Tax();
        }
        else
        {
            foreach (var input in inputsList)
            {
                await RunAsync(input, Guid.NewGuid(), dryRun, output, messageOnly, dependencyPath).Tax();
            }
        }
    }

    private async Task RunAsync(TInput input, Guid id, bool dryRun, Output output, Func<Exception, bool> messageOnly, IReadOnlyCollection<Target> dependencyPath)
    {
        await output.BeginGroupAsync(this, input).Tax();

        try
        {
            await output.StartingAsync(this, input, id, dependencyPath).Tax();

            var stopWatch = new Stopwatch();

            if (!dryRun)
            {
                await RunAsync(input, id, output, messageOnly, dependencyPath, stopWatch).Tax();
            }

            await output.SucceededAsync(this, input, id, dependencyPath, stopWatch.Elapsed).Tax();
        }
        finally
        {
            await output.EndGroupAsync().Tax();
        }
    }

    private async Task RunAsync(TInput input, Guid id, Output output, Func<Exception, bool> messageOnly, IReadOnlyCollection<Target> dependencyPath, Stopwatch stopWatch)
    {
        stopWatch.Start();

        try
        {
            await action(input).Tax();
        }
        catch (Exception ex)
        {
            var duration = stopWatch.Elapsed;

            if (!messageOnly(ex))
            {
                await output.ErrorAsync(this, input, ex).Tax();
            }

            await output.FailedAsync(this, input, id, ex, duration, dependencyPath).Tax();

            throw new TargetFailedException($"Target '{Name}' failed with input '{input}'.", ex);
        }
    }
}
