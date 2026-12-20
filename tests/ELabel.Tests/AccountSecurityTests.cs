using ELabel.Data;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using System.Reflection;

namespace ELabel.Tests
{
    public class AccountSecurityTests
    {
        private const string DefaultIdentityUi = "Microsoft.AspNetCore.Identity.UI";

        private static readonly Assembly App = typeof(ApplicationDbContext).Assembly;

        [Fact]
        public void The_default_identity_ui_is_not_an_application_part()
        {
            // Its Register page would let anyone create an account, and every account is an administrator.
            IEnumerable<string> parts = App.GetCustomAttributes<ApplicationPartAttribute>().Select(part => part.AssemblyName);

            Assert.DoesNotContain(DefaultIdentityUi, parts);
        }

        [Fact]
        public void The_default_identity_ui_is_not_referenced()
        {
            Assert.DoesNotContain(App.GetReferencedAssemblies(), assembly => assembly.Name == DefaultIdentityUi);
        }
    }
}
