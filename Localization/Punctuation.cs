namespace ELabel.Localization
{
    public static class Punctuation
    {
        /// <summary>A colon and the space after it; French also sets a no-break space before it.</summary>
        public static string Colon(string language) => language == "fr" ? " : " : ": ";
    }
}
