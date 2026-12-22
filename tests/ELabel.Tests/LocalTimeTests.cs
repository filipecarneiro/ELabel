using ELabel.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace ELabel.Tests
{
    public class LocalTimeTests
    {
        [Theory]
        [InlineData(DateTimeKind.Unspecified)]
        [InlineData(DateTimeKind.Utc)]
        public void A_stored_moment_is_marked_as_utc_for_the_browser_to_convert(DateTimeKind kind)
        {
            TagHelperOutput output = Render(new DateTime(2026, 12, 22, 11, 47, 5, kind));

            Assert.Equal("time", output.TagName);
            Assert.Equal("2026-12-22T11:47:05Z", output.Attributes["datetime"].Value);
            Assert.True(output.Attributes.ContainsName("data-local-time"));
            Assert.Equal("22 Dec 2026, 11:47 UTC", output.Content.GetContent());
        }

        private static TagHelperOutput Render(DateTime value)
        {
            TagHelperContext context = new([], new Dictionary<object, object>(), "test");
            TagHelperOutput output = new("local-time", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

            new LocalTimeTagHelper { Value = value }.Process(context, output);

            return output;
        }
    }
}
