using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Globalization;
using System.Threading.Tasks;
using System.Web;

namespace ELabel.TagHelpers
{
    /*
     * Display of nutrient values with tolerance and rounding defined by EU Regulation No 1169/2011
     * https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX%3A02011R1169-20180101&qid=1701362311604
     * See the Commission services summary table here:
     * https://food.ec.europa.eu/system/files/2016-10/labelling_nutrition-vitamins_minerals-guidance_tolerances_summary_table_012013_en.pdf
     */

    public enum ValueRange
    {
        Zero,
        Low,    // Tolerable
        Normal,
        High
    }

    public class NutrientTagHelper : TagHelper
    {
        [HtmlAttributeName("value")]
        public float Value { get; set; }

        [HtmlAttributeName("tolerance")]
        public float Tolerance { get; set; } = 0.5f;

        [HtmlAttributeName("max-decimals")]
        public short MaxDecimals { get; set; } = 1;

        [HtmlAttributeName("unit")]
        public string Unit { get; set; } = $"g";

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "span";

            (string valueText, ValueRange valueRange) = Localization.NutritionValues.Nutrient(Value, Tolerance, MaxDecimals, CultureInfo.CurrentCulture);

            string nutrientHtml = $"<span class='display' data-value='{Value}' data-value-range='{valueRange.ToString().ToLower()}'>{HttpUtility.HtmlEncode(valueText)}</span>&nbsp;<span class='unit'>{Unit}</span>";

            output.Attributes.SetAttribute("class", "nutrient");
            output.Content.SetHtmlContent(nutrientHtml);
        }
    }
}
