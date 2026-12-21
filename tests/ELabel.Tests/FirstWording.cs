using System.Text.RegularExpressions;

namespace ELabel.Tests
{
    /// <summary>The law's name without the alternative some languages give after it in parentheses, as in Polish "wartość energetyczna (energia)".</summary>
    internal static partial class FirstWording
    {
        public static string Of(string text) => Alternative().Replace(text, "");

        [GeneratedRegex(@"\s+\([^()]*\)$")]
        private static partial Regex Alternative();
    }
}
