using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace ELabel.TagHelpers
{
    /// <summary>
    /// Links the citations of an EU regulation in a help text to its text on EUR-Lex, at the article or annex cited.
    /// </summary>
    public static partial class LegalCitations
    {
        // The consolidated versions the README lists; their pages and the ELI pages give each article the id art_N and each annex anx_N.
        private static readonly Dictionary<string, string> Acts = new()
        {
            ["1169/2011"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02011R1169-20250401",
            ["228/2013"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02013R0228-20250627",
            ["1308/2013"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02013R1308-20260818",
            ["251/2014"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02014R0251-20260318",
            ["2018/848"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02018R0848-20250325",
            ["2019/33"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0033-20250118",
            ["2019/934"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0934-20241229",
            ["2021/2117"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:32021R2117",
            ["2024/1143"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02024R1143-20260318",
            ["2025/40"] = "https://eur-lex.europa.eu/eli/reg/2025/40/oj/eng",
            ["2026/471"] = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:32026R0471",
        };

        [GeneratedRegex(@"(?:\b(?<kind>Articles?|Annex) (?<number>\d+|[IVXL]+)\b[^.;]{0,40}? of )?(?:Delegated |Implementing )?Regulation \(EU\) (?:No )?(?<act>\d+/\d{4}|\d{4}/\d+)")]
        private static partial Regex Citation();

        /// <summary>The acts cited in the text, as their numbers.</summary>
        public static IEnumerable<string> CitedActs(string text) =>
            Citation().Matches(text).Select(match => match.Groups["act"].Value);

        public static bool IsKnown(string act) => Acts.ContainsKey(act);

        public static IHtmlContent Link(string text)
        {
            HtmlContentBuilder content = new();
            int start = 0;
            foreach (Match match in Citation().Matches(text))
            {
                if (!Acts.TryGetValue(match.Groups["act"].Value, out string? url))
                    continue;

                content.Append(text[start..match.Index]);
                TagBuilder link = new("a");
                link.Attributes["href"] = url + Fragment(match);
                link.Attributes["target"] = "_blank";
                link.Attributes["rel"] = "noopener";
                link.InnerHtml.Append(match.Value);
                content.AppendHtml(link);
                start = match.Index + match.Length;
            }
            content.Append(text[start..]);
            return content;
        }

        /// <summary>The linked text as an HTML string, for an attribute such as a popover's content.</summary>
        public static string LinkToString(string text)
        {
            using StringWriter writer = new();
            Link(text).WriteTo(writer, HtmlEncoder.Default);
            return writer.ToString();
        }

        private static string Fragment(Match match) => match.Groups["kind"].Value switch
        {
            "" => "",
            "Annex" => "#anx_" + match.Groups["number"].Value,
            _ => "#art_" + match.Groups["number"].Value,
        };
    }
}
