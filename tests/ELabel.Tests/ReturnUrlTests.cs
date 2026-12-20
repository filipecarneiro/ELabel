using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;

namespace ELabel.Tests
{
    public class ReturnUrlTests
    {
        [Theory]
        [InlineData("https://evil.example/")]
        [InlineData("//evil.example/")]
        [InlineData("/\\evil.example/")]
        [InlineData(null)]
        [InlineData("")]
        public void A_return_url_that_is_not_local_falls_back(string? returnUrl)
        {
            Assert.Equal("/Admin/", Extensions.UrlHelper.LocalOrDefault(CreateUrlHelper(), returnUrl, "~/Admin/"));
        }

        [Theory]
        [InlineData("/Admin/Ingredient")]
        [InlineData("/Admin/Product/Edit/41ea7321-2549-442e-a3d4-f3fb9b72a482?tab=2")]
        public void A_local_return_url_is_kept(string returnUrl)
        {
            Assert.Equal(returnUrl, Extensions.UrlHelper.LocalOrDefault(CreateUrlHelper(), returnUrl, "~/Admin/"));
        }

        private static IUrlHelper CreateUrlHelper()
        {
            ActionContext context = new(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());

            return new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(context);
        }
    }
}
