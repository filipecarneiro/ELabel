using ELabel.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;

namespace ELabel.Tests
{
    public class ControllerAuthorizationTests
    {
        // The label and its images are public; everything else needs a signed-in user.
        private static readonly string[] PublicControllers = ["HomeController", "LabelController", "ImageController"];

        [Fact]
        public void Every_controller_but_the_public_ones_requires_authorization()
        {
            IEnumerable<string> open = typeof(ApplicationDbContext).Assembly.GetTypes()
                .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
                .Where(type => type.GetCustomAttribute<AuthorizeAttribute>(inherit: true) == null)
                .Select(type => type.Name);

            Assert.Equal(PublicControllers.Order(), open.Order());
        }
    }
}
