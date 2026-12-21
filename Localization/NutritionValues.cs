using ELabel.TagHelpers;
using System.Globalization;

namespace ELabel.Localization
{
    /// <summary>
    /// Rounding of the nutrition declaration by the Commission guidance on tolerances for Regulation (EU) No 1169/2011, shared by the page and the PDF.
    /// </summary>
    public static class NutritionValues
    {
        /// <summary>Energy is always rounded to the nearest kJ or kcal.</summary>
        public static string Energy(float value, CultureInfo culture) => value.ToString("N0", culture);

        /// <summary>A value at or below the tolerance reads "&lt; tolerance"; from the high bound on, one decimal less.</summary>
        public static (string Text, ValueRange Range) Nutrient(float value, float tolerance, short maxDecimals, CultureInfo culture)
        {
            // The high bound is inferred from the Commission's tolerance summary table.
            float highValue = maxDecimals switch
            {
                1 => 10,
                >= 2 => 1,
                _ => float.MaxValue,
            };

            (ValueRange range, short decimals) = value switch
            {
                <= 0 => (ValueRange.Zero, (short)0),
                _ when value <= tolerance => (ValueRange.Low, maxDecimals),
                _ when value < highValue => (ValueRange.Normal, maxDecimals),
                _ => (ValueRange.High, (short)(maxDecimals > 0 ? maxDecimals - 1 : 0)),
            };

            NumberFormatInfo format = (NumberFormatInfo)culture.NumberFormat.Clone();
            format.NumberDecimalDigits = decimals;

            string text = range switch
            {
                ValueRange.Zero => "0",
                ValueRange.Low => "< " + tolerance.ToString("N", format),
                _ => value.ToString("N", format),
            };

            return (text, range);
        }
    }
}
