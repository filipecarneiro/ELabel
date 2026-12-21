using System.Text.RegularExpressions;

namespace ELabel.Tests
{
    public partial class IconSpriteTests
    {
        private static readonly string Root = PipelineTests.RepositoryRoot();

        [Fact]
        public void Every_icon_a_view_names_is_in_the_sprite()
        {
            Dictionary<string, string> sprite = Symbols(Path.Combine(Root, "wwwroot", "img", "icons.svg"));
            List<string> named = Directory.EnumerateFiles(Path.Combine(Root, "Views"), "*.cshtml", SearchOption.AllDirectories)
                .SelectMany(file => NamedIcon().Matches(File.ReadAllText(file)).Select(match => match.Groups["name"].Value))
                .Distinct()
                .ToList();

            Assert.NotEmpty(named);
            Assert.All(named, name => Assert.True(sprite.ContainsKey(name), $"icons.svg has no symbol \"{name}\"."));
        }

        [Fact]
        public void Every_symbol_of_the_sprite_matches_the_library()
        {
            Dictionary<string, string> library = Symbols(Path.Combine(Root, "wwwroot", "lib", "bootstrap-icons", "bootstrap-icons.svg"));

            Assert.All(Symbols(Path.Combine(Root, "wwwroot", "img", "icons.svg")), symbol =>
                Assert.Equal(library[symbol.Key], symbol.Value));
        }

        [Fact]
        public void No_view_loads_the_whole_library_sprite()
        {
            Assert.All(Directory.EnumerateFiles(Path.Combine(Root, "Views"), "*.cshtml", SearchOption.AllDirectories), file =>
                Assert.DoesNotContain("bootstrap-icons.svg", File.ReadAllText(file)));
        }

        private static Dictionary<string, string> Symbols(string file)
        {
            return Symbol().Matches(File.ReadAllText(file)).ToDictionary(match => match.Groups["id"].Value, match => match.Value);
        }

        // Url.Icon("name") in the markup, and data-icon="name", which theme.js swaps into the theme button.
        [GeneratedRegex("""(?:Url\.Icon\("|data-icon=")(?<name>[a-z0-9-]+)""")]
        private static partial Regex NamedIcon();

        [GeneratedRegex("""<symbol[^>]*\bid="(?<id>[a-z0-9-]+)".*?</symbol>""", RegexOptions.Singleline)]
        private static partial Regex Symbol();
    }
}
