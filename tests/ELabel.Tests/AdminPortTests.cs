using ELabel.Extensions;
using ELabel.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ELabel.Tests
{
    public class AdminPortTests
    {
        private const string PublicAddress = "https://labels.example";

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Without_a_port_the_admin_answers_everywhere(string? port)
        {
            Assert.Null(AdminPortExtensions.ReadAdminPort(Configuration(port)));
            Assert.True(new AdminAccess(null).IsOpenTo(ConnectionTo(8080)));
        }

        [Fact]
        public void With_a_port_the_admin_answers_only_there()
        {
            AdminAccess access = new(AdminPortExtensions.ReadAdminPort(Configuration("8081", PublicAddress)));

            Assert.True(access.IsOpenTo(ConnectionTo(8081)));
            Assert.False(access.IsOpenTo(ConnectionTo(8080)));
        }

        [Fact]
        public void The_host_header_does_not_open_the_admin()
        {
            HttpContext context = ConnectionTo(8080);
            context.Request.Host = new HostString("labels.example", 8081);

            Assert.False(new AdminAccess(8081).IsOpenTo(context));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("65536")]
        [InlineData("-1")]
        [InlineData("admin")]
        public void An_invalid_port_stops_the_app(string port)
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => AdminPortExtensions.ReadAdminPort(Configuration(port, PublicAddress)));

            Assert.Contains("ELABEL_ADMIN_PORT", error.Message);
        }

        [Fact]
        public void A_port_without_the_public_address_stops_the_app()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => AdminPortExtensions.ReadAdminPort(Configuration("8081")));

            Assert.Contains("ELABEL_PUBLIC_URL", error.Message);
        }

        [Theory]
        [InlineData("http_ports", "8080;8081")]
        [InlineData("https_ports", "8081")]
        [InlineData("urls", "http://*:8080;http://+:8081")]
        public void The_admin_port_cannot_be_a_public_one(string key, string value)
        {
            IConfiguration configuration = Configuration("8081", PublicAddress);
            configuration[key] = value;

            Assert.Throws<InvalidOperationException>(() => AdminPortExtensions.ReadAdminPort(configuration));
        }

        [Theory]
        [InlineData(null, "8080", null, null, "8080;8081")]
        [InlineData(null, null, "8443", null, "8081")]
        [InlineData("http://localhost:5206", "8080", null, "http://localhost:5206;http://*:8081", "8080")]
        [InlineData(null, null, null, "http://localhost:5000;http://*:8081", null)]
        public void The_admin_port_joins_the_addresses_the_app_listens_on(string? urls, string? httpPorts, string? httpsPorts, string? expectedUrls, string? expectedHttpPorts)
        {
            IConfiguration configuration = Configuration("8081", PublicAddress);
            configuration["urls"] = urls;
            configuration["http_ports"] = httpPorts;
            configuration["https_ports"] = httpsPorts;

            AdminPortExtensions.Listen(configuration, 8081);

            Assert.Equal(expectedUrls, configuration["urls"]);
            Assert.Equal(expectedHttpPorts, configuration["http_ports"]);
            Assert.Equal(httpsPorts, configuration["https_ports"]);
        }

        [Theory]
        [InlineData(null, true, true)]
        [InlineData(null, false, false)]
        [InlineData("Admin", true, false)]
        [InlineData("Identity", true, false)]
        public void Only_anonymous_pages_outside_an_area_are_public(string? area, bool anonymous, bool expected)
        {
            List<object> metadata = [new ActionDescriptor { RouteValues = new Dictionary<string, string?> { ["area"] = area } }];
            if (anonymous)
                metadata.Add(new AllowAnonymousAttribute());

            Assert.Equal(expected, AdminPortExtensions.IsPublic(new Endpoint(null, new EndpointMetadataCollection(metadata), "page")));
        }

        [Theory]
        [InlineData("https://labels.example", "https://labels.example")]
        [InlineData("https://labels.example/", "https://labels.example")]
        [InlineData("https://labels.example/elabel/", "https://labels.example/elabel")]
        [InlineData("http://labels.example:8080", "http://labels.example:8080")]
        public void The_public_address_is_the_base_url_whatever_the_request(string configured, string expected)
        {
            ServiceProvider services = new ServiceCollection().AddBaseUrlProvider(Configuration(null, configured)).BuildServiceProvider();

            Assert.Equal(expected, services.GetRequiredService<IBaseUrlProvider>().GetBaseUrl());
        }

        [Theory]
        [InlineData("labels.example")]
        [InlineData("/elabel")]
        [InlineData("ftp://labels.example")]
        [InlineData("https://labels.example/?a=b")]
        [InlineData("https://user@labels.example")]
        public void A_malformed_public_address_stops_the_app(string value)
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => PublicUrl.Read(Configuration(null, value)));

            Assert.Contains("ELABEL_PUBLIC_URL", error.Message);
        }

        private static IConfiguration Configuration(string? port, string? publicUrl = null) => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ADMIN_PORT"] = port, ["PUBLIC_URL"] = publicUrl })
            .Build();

        private static DefaultHttpContext ConnectionTo(int port)
        {
            DefaultHttpContext context = new();
            context.Connection.LocalPort = port;
            return context;
        }
    }
}
