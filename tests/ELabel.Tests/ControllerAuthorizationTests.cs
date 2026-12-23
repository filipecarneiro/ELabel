using ELabel.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Reflection;

namespace ELabel.Tests
{
    public class ControllerAuthorizationTests
    {
        private static readonly Assembly App = typeof(ApplicationDbContext).Assembly;

        // The label, its images and the home pages are public; everything else needs a signed-in user.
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

            string[] expected =
            [
                "LabelController", "ImageController", "LoginModel", "LogoutModel", "ProductController.Preview",
                "HomeController.Index", "HomeController.Privacy", "HomeController.Error"
            ];
            Assert.Equal(expected.Order(), anonymousTypes.Concat(anonymousActions).Order());
        }

        [Fact]
        public void Controllers_without_an_attribute_need_a_signed_in_user()
        {
            MvcOptions options = new();

            IdentitySetup.RequireSignedInUser(options);

            AuthorizeFilter filter = Assert.Single(options.Filters.OfType<AuthorizeFilter>());
            Assert.Contains(filter.Policy!.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
        }

        [Fact]
        public void Razor_pages_without_an_attribute_need_a_signed_in_user()
        {
            RazorPagesOptions options = new();

            IdentitySetup.RequireSignedInUser(options);

            Assert.Equal(2, options.Conventions.Count);
        }

        private static IEnumerable<Type> Controllers() =>
            App.GetTypes().Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract);
    }
}
