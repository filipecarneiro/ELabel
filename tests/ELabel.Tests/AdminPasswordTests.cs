using ELabel.Data;
using Microsoft.Extensions.Configuration;

namespace ELabel.Tests
{
    public class AdminPasswordTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void A_missing_admin_password_stops_the_start(string? password)
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => DatabaseInitializer.ReadAdminPassword(Configuration(password)));

            Assert.Contains("ELABEL_ADMIN_PASSWORD", error.Message);
        }

        [Fact]
        public void The_configured_admin_password_is_used()
        {
            Assert.Equal("Configured-Password1", DatabaseInitializer.ReadAdminPassword(Configuration("Configured-Password1")));
        }

        [Fact]
        public void The_password_comes_from_the_prefixed_environment_variable()
        {
            const string variable = "ELABEL_TEST_ADMIN_PASSWORD_PREFIX_ADMIN_PASSWORD";
            Environment.SetEnvironmentVariable(variable, "From-Environment1");
            try
            {
                IConfiguration configuration = new ConfigurationBuilder().AddEnvironmentVariables("ELABEL_TEST_ADMIN_PASSWORD_PREFIX_").Build();

                Assert.Equal("From-Environment1", DatabaseInitializer.ReadAdminPassword(configuration));
            }
            finally
            {
                Environment.SetEnvironmentVariable(variable, null);
            }
        }

        private static IConfiguration Configuration(string? password) =>
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [DatabaseInitializer.AdminPasswordKey] = password }).Build();
    }
}
