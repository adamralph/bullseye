using System.Runtime.InteropServices;

namespace Bullseye.Internal;

internal static class NativeMethodsWrapper
{
    internal static async Task<(IntPtr handle, bool succeeded)> TryGetStandardOutputHandleAsync(TextWriter diagnostics, Func<string> getMessagePrefix)
    {
        var (handle, error) = (NativeMethods.GetStdHandle(NativeMethods.StdHandle.StdOutputHandle), Marshal.GetLastWin32Error());

        if (error != 0)
        {
            await diagnostics.WriteLineAsync($"{getMessagePrefix()}: Failed to get a handle to the standard output device (GetStdHandle). Error code: {error}").Tax();
            return default;
        }

        await diagnostics.WriteLineAsync($"{getMessagePrefix()}: Got a handle to the standard output device (GetStdHandle): {handle}").Tax();
        return (handle, true);
    }

    internal static async Task<(NativeMethods.ConsoleOutputModes mode, bool succeeded)> TryGetConsoleScreenBufferOutputModeAsync(IntPtr standardOutputHandle, TextWriter diagnostics, Func<string> getMessagePrefix)
    {
        if (!NativeMethods.GetConsoleMode(standardOutputHandle, out var mode))
        {
            await diagnostics.WriteLineAsync($"{getMessagePrefix()}: Failed to get the current output mode of the console screen buffer (GetConsoleMode). Error code: {Marshal.GetLastWin32Error()}").Tax();
            return default;
        }

        await diagnostics.WriteLineAsync($"{getMessagePrefix()}: Got the current output mode of the console screen buffer (GetConsoleMode): {mode}").Tax();
        return (mode, true);
    }

    internal static async Task TrySetConsoleScreenBufferOutputModeAsync(IntPtr standardOutputHandle, NativeMethods.ConsoleOutputModes mode, TextWriter diagnostics, Func<string> getMessagePrefix)
    {
        if (!NativeMethods.SetConsoleMode(standardOutputHandle, mode))
        {
            await diagnostics.WriteLineAsync($"{getMessagePrefix()}: Failed to set the output mode of the console screen buffer (SetConsoleMode). Error code: {Marshal.GetLastWin32Error()}").Tax();
        }

        await diagnostics.WriteLineAsync($"{getMessagePrefix()}: Set the current output mode of the console screen buffer (SetConsoleMode): {mode}").Tax();
    }
}
