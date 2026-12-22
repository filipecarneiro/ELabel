using ELabel.TagHelpers;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace ELabel.Tests
{
    public class LegalCitationsTests
    {
        private static string Html(string text)
        {
            using StringWriter writer = new();
            LegalCitations.Link(text).WriteTo(writer, HtmlEncoder.Default);
            return writer.ToString();
        }

        [Theory]
        [InlineData("Indication of Article 46 of Delegated Regulation (EU) 2019/33.", "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0033-20250118#art_46", "Article 46 of Delegated Regulation (EU) 2019/33")]
        [InlineData("Term of Annex III of Delegated Regulation (EU) 2019/33: compulsory.", "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0033-20250118#anx_III", "Annex III of Delegated Regulation (EU) 2019/33")]
        [InlineData("Required by Articles 15(6) and 18(3) of Regulation (EU) 2025/40 since 2026.", "https://eur-lex.europa.eu/eli/reg/2025/40/oj/eng#art_15", "Articles 15(6) and 18(3) of Regulation (EU) 2025/40")]
        [InlineData("Certified under Regulation (EU) 2018/848, whose bottle", "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02018R0848-20250325", "Regulation (EU) 2018/848")]
        public void A_citation_links_to_the_act_at_the_article_or_annex_it_names(string text, string href, string linked)
        {
            string html = Html(text);

            Assert.Contains($"<a href=\"{HtmlEncoder.Default.Encode(href)}\" rel=\"noopener\" target=\"_blank\">{HtmlEncoder.Default.Encode(linked)}</a>", html);
            Assert.Single(Regex.Matches(html, "<a "));
        }

        [Fact]
        public void The_text_around_the_citations_stays_encoded_and_each_citation_gets_its_own_link()
        {
            string html = Html("Article 8(1) of Regulation (EU) No 1169/2011 & <b>Article 46 of Delegated Regulation (EU) 2019/33</b>");

            Assert.Equal(2, Regex.Count(html, "<a "));
            Assert.Contains("#art_8\"", html);
            Assert.Contains("#art_46\"", html);
            Assert.Contains("&amp; &lt;b&gt;", html);
        }

        [Fact]
        public void An_act_without_a_known_address_stays_text()
        {
            Assert.DoesNotContain("<a ", Html("Article 5 of Regulation (EU) 2099/1."));
        }

        public static TheoryData<string, string> Descriptions()
        {
            TheoryData<string, string> data = new();
            foreach (Type type in typeof(ELabel.Models.Product).Assembly.GetTypes())
            {
                IEnumerable<MemberInfo> members = new MemberInfo[] { type }.Concat(type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly));
                foreach (MemberInfo member in members)
                    if (member.GetCustomAttribute<DisplayAttribute>()?.Description is string description && description.Contains("Regulation"))
                        data.Add($"{type.Name}.{member.Name}", description);
            }
            return data;
        }

        [Theory]
        [MemberData(nameof(Descriptions))]
        public void Every_regulation_a_description_cites_is_linked(string member, string description)
        {
            Assert.False(string.IsNullOrEmpty(member));
            Assert.Equal(Regex.Count(description, "Regulation"), LegalCitations.CitedActs(description).Count());
            Assert.All(LegalCitations.CitedActs(description), act => Assert.True(LegalCitations.IsKnown(act), act));
        }
    }
}
