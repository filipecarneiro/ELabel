using ELabel.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace ELabel.Tests
{
    public class DatabaseInitializerTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        [Fact]
        public async Task The_first_start_creates_the_admin_with_its_role()
        {
            using ServiceProvider services = _database.CreateIdentityServices();

            await EnsureAdminAsync(services, "first-Password1");

            using IServiceScope scope = services.CreateScope();
            UserManager<IdentityUser> users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            IdentityUser admin = (await users.FindByNameAsync(DatabaseInitializer.AdminName))!;
            Assert.True(await users.IsInRoleAsync(admin, DatabaseInitializer.AdminName));
            Assert.True(await users.CheckPasswordAsync(admin, "first-Password1"));
        }

        [Fact]
        public async Task A_later_start_sets_the_configured_password()
        {
            using ServiceProvider services = _database.CreateIdentityServices();

            await EnsureAdminAsync(services, "first-Password1");
            await EnsureAdminAsync(services, "second-Password2");

            using IServiceScope scope = services.CreateScope();
            UserManager<IdentityUser> users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            IdentityUser admin = (await users.FindByNameAsync(DatabaseInitializer.AdminName))!;
            Assert.False(await users.CheckPasswordAsync(admin, "first-Password1"));
            Assert.True(await users.CheckPasswordAsync(admin, "second-Password2"));
        }

        [Fact]
        public async Task A_password_the_policy_refuses_stops_the_start()
        {
            using ServiceProvider services = _database.CreateIdentityServices();

            InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => EnsureAdminAsync(services, "x"));

            Assert.StartsWith("Could not create the admin user", error.Message);
        }

        private static async Task EnsureAdminAsync(ServiceProvider services, string password)
        {
            using IServiceScope scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().EnsureAdminAsync(password);
        }

        public void Dispose() => _database.Dispose();
    }
}
