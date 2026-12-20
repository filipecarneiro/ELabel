using ELabel.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace ELabel.Tests
{
    public class ControllerAuthorizationTests
    {
        private static readonly Assembly App = typeof(ApplicationDbContext).Assembly;

        // The label and its images are public; everything else needs a signed-in user.
        private static readonly string[] PublicControllers = ["HomeController", "LabelController", "ImageController"];

        [Fact]
        public void Every_controller_but_the_public_ones_requires_authorization()
        {
            IEnumerable<string> open = Controllers()
                .Where(type => type.GetCustomAttribute<AuthorizeAttribute>(inherit: true) == null)
                .Select(type => type.Name);

            Assert.Equal(PublicControllers.Order(), open.Order());
        }

        [Fact]
        public void Only_the_known_endpoints_allow_anonymous_visitors()
        {
            IEnumerable<string> anonymousTypes = App.GetTypes()
                .Where(type => typeof(ControllerBase).IsAssignableFrom(type) || typeof(PageModel).IsAssignableFrom(type))
                .Where(type => type.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true) != null)
                .Select(type => type.Name);
            IEnumerable<string> anonymousActions = Controllers()
                .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() != null)
                .Select(method => $"{method.DeclaringType!.Name}.{method.Name}");

            string[] expected = [.. PublicControllers, "LoginModel", "LogoutModel", "ProductController.Preview"];
            Assert.Equal(expected.Order(), anonymousTypes.Concat(anonymousActions).Order());
        }

        [Fact]
        public async Task Endpoints_without_an_attribute_need_a_signed_in_user()
        {
            ServiceCollection services = new();
            services.AddLogging();
            services.AddPrivateByDefault();
            using ServiceProvider provider = services.BuildServiceProvider();

            AuthorizationPolicy? fallback = await provider.GetRequiredService<IAuthorizationPolicyProvider>().GetFallbackPolicyAsync();

            Assert.NotNull(fallback);
            Assert.Contains(fallback.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
        }

        private static IEnumerable<Type> Controllers() =>
            App.GetTypes().Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract);
    }
}
