using System.Runtime.InteropServices;

namespace Bullseye.Internal;

internal partial class Output
{
    internal async Task<IAsyncDisposable> InitializeAsync()
    {
        if (noColor || osPlatform != OSPlatform.Windows)
        {
            return new NullAsyncDisposable();
        }

        var diagnostics = Verbosity == Verbosity.Verbose ? diagnosticsWriter : TextWriter.Null;
        var prefix = Verbosity == Verbosity.Verbose ? getPrefix : () => "";

        var (handle, gotHandle) = await NativeMethodsWrapper.TryGetStandardOutputHandleAsync(diagnostics, prefix).Tax();
        if (!gotHandle)
        {
            return new NullAsyncDisposable();
        }

        var (oldMode, gotMode) = await NativeMethodsWrapper.TryGetConsoleScreenBufferOutputModeAsync(handle, diagnostics, prefix).Tax();
        if (!gotMode)
        {
            return new NullAsyncDisposable();
        }

        var newMode = oldMode | NativeMethods.ConsoleOutputModes.EnableVirtualTerminalProcessing;

        await NativeMethodsWrapper.TrySetConsoleScreenBufferOutputModeAsync(handle, newMode, diagnostics, prefix).Tax();

        return new State(handle, oldMode, diagnostics, prefix);
    }

    private sealed class State(
        IntPtr handle,
        NativeMethods.ConsoleOutputModes oldMode,
        TextWriter diagnostics,
        Func<string> getMessagePrefix)
        : IAsyncDisposable
    {
        public Task DisposeAsync() =>
            NativeMethodsWrapper.TrySetConsoleScreenBufferOutputModeAsync(handle, oldMode, diagnostics, getMessagePrefix);
    }

    private sealed class NullAsyncDisposable : IAsyncDisposable
    {
        public Task DisposeAsync() => Task.CompletedTask;
    }
}
