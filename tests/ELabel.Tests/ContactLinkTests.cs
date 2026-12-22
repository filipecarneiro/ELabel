using ELabel.Labels;

namespace ELabel.Tests
{
    public class ContactLinkTests
    {
        [Theory]
        [InlineData("info@quinta.pt", "mailto:info@quinta.pt")]
        [InlineData(" https://quinta.pt/contact ", "https://quinta.pt/contact")]
        [InlineData("+351 (22) 000-0000", "tel:+351220000000")]
        [InlineData("Ask at the cellar door", null)]
        [InlineData("Info: info@quinta.pt", null)]
        [InlineData("javascript:alert(1)", null)]
        [InlineData("12345", null)]
        [InlineData(" ", null)]
        public void A_contact_links_only_as_an_email_website_or_phone(string contact, string? href)
        {
            Assert.Equal(href, ContactLink.Href(contact));
        }
    }
}
