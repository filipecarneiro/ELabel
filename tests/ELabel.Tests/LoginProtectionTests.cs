using ELabel.Areas.Identity.Pages.Account;
using ELabel.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Reflection;
using System.Threading.RateLimiting;

namespace ELabel.Tests
{
    public class LoginProtectionTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        [Fact]
        public void The_login_page_is_rate_limited()
        {
            EnableRateLimitingAttribute? attribute = typeof(LoginModel).GetCustomAttribute<EnableRateLimitingAttribute>();

            Assert.Equal(IdentitySetup.LoginRateLimitPolicy, attribute?.PolicyName);
        }

        [Fact]
        public void One_client_is_refused_after_the_requests_of_a_minute()
        {
            using RateLimiter limiter = CreateLimiter("203.0.113.7");

            for (int request = 0; request < IdentitySetup.LoginRequestsPerMinute; request++)
                Assert.True(limiter.AttemptAcquire().IsAcquired);

            Assert.False(limiter.AttemptAcquire().IsAcquired);
        }

        [Fact]
        public void Clients_are_counted_apart()
        {
            Assert.NotEqual(PartitionKey("203.0.113.7"), PartitionKey("198.51.100.9"));
        }

        [Fact]
        public async Task The_admin_is_locked_after_the_failed_attempts_and_a_restart_unlocks_it()
        {
            using ServiceProvider services = _database.CreateIdentityServices();
            await EnsureAdminAsync(services, "Admin-Password1");

            using (IServiceScope scope = services.CreateScope())
            {
                UserManager<IdentityUser> users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
                IdentityUser admin = (await users.FindByNameAsync(DatabaseInitializer.AdminName))!;

                for (int attempt = 0; attempt < IdentitySetup.MaxFailedLoginAttempts; attempt++)
                    await users.AccessFailedAsync(admin);

                Assert.True(await users.IsLockedOutAsync(admin));
            }

            await EnsureAdminAsync(services, "Admin-Password1");

            using IServiceScope check = services.CreateScope();
            UserManager<IdentityUser> checkUsers = check.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            Assert.False(await checkUsers.IsLockedOutAsync((await checkUsers.FindByNameAsync(DatabaseInitializer.AdminName))!));
        }

        [Theory]
        [InlineData("Short1a", false)]
        [InlineData("Longer1a", true)]
        public async Task The_admin_password_needs_eight_characters(string password, bool accepted)
        {
            using ServiceProvider services = _database.CreateIdentityServices();

            Exception? error = await Record.ExceptionAsync(() => EnsureAdminAsync(services, password));

            Assert.Equal(accepted, error == null);
        }

        private static RateLimiter CreateLimiter(string address)
        {
            RateLimitPartition<string> partition = IdentitySetup.LoginPartition(Context(address));

            return partition.Factory(partition.PartitionKey);
        }

        private static string PartitionKey(string address) => IdentitySetup.LoginPartition(Context(address)).PartitionKey;

        private static DefaultHttpContext Context(string address)
        {
            DefaultHttpContext context = new();
            context.Connection.RemoteIpAddress = IPAddress.Parse(address);
            return context;
        }

        private static async Task EnsureAdminAsync(ServiceProvider services, string password)
        {
            using IServiceScope scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().EnsureAdminAsync(password);
        }

        public void Dispose() => _database.Dispose();
    }
}
