using ELabel.Extensions;
using Microsoft.AspNetCore.Http;

namespace ELabel.Tests
{
    public class BaseUrlProviderTests
    {
        [Fact]
        public void The_base_url_is_the_address_the_visitor_reached()
        {
            DefaultHttpContext context = new();
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("labels.example");
            context.Request.PathBase = "/elabel";

            string baseUrl = new RequestBaseUrlProvider(new HttpContextAccessor { HttpContext = context }).GetBaseUrl();

            Assert.Equal("https://labels.example/elabel", baseUrl);
        }

        [Fact]
        public void Outside_a_request_the_base_url_is_refused_rather_than_guessed()
        {
            RequestBaseUrlProvider provider = new(new HttpContextAccessor());

            Assert.Throws<InvalidOperationException>(provider.GetBaseUrl);
        }
    }
}
