using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace ELabel.Labels
{
    /// <summary>
    /// QuestPDF's licence and the embedded Noto fonts, set once for the process.
    /// </summary>
    public static class LabelPdfSetup
    {
        public const string Sans = "Noto Sans";
        public const string Mono = "Noto Sans Mono";

        private static readonly Lazy<bool> Initialized = new(Initialize);

        public static void EnsureInitialized() => _ = Initialized.Value;

        private static bool Initialize()
        {
            // The Community licence covers open source; README states when an installation needs another.
            QuestPDF.Settings.License = LicenseType.Community;

            // Only the embedded fonts, so the PDF looks the same on Windows and in the chiseled image, which has none.
            QuestPDF.Settings.UseSystemFonts = false;

            foreach (string file in new[] { "NotoSans-Regular.ttf", "NotoSans-Bold.ttf", "NotoSans-Italic.ttf", "NotoSansMono-Regular.ttf" })
                FontManager.RegisterFontFromEmbeddedResource(typeof(LabelPdfSetup).Assembly, $"ELabel.Fonts.{file}");

            return true;
        }
    }
}
