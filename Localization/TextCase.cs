using System.Globalization;

namespace ELabel.Localization
{
    /// <summary>
    /// Sentence case for text where the CSS class first-letter-upper cannot reach, such as a meta tag.
    /// </summary>
    public static class TextCase
    {
        public static string UpperFirst(string text, CultureInfo culture) =>
            text.Length == 0 ? text : string.Concat(text[..1].ToUpper(culture), text.AsSpan(1));
    }
}
