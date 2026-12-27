namespace Bullseye.Internal;

internal static class StringExtensions
{
    internal static string Spaced(this IEnumerable<string> strings) => string.Join(" ", strings);
}
