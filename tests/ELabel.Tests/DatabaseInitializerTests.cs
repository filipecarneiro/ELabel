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

        [Fact]
        public async Task A_start_deletes_every_other_user_and_role()
        {
            using ServiceProvider services = _database.CreateIdentityServices();
            await EnsureAdminAsync(services, "first-Password1");
            using (IServiceScope setup = services.CreateScope())
            {
                UserManager<IdentityUser> users = setup.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
                RoleManager<IdentityRole> roles = setup.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                await roles.CreateAsync(new IdentityRole("Editor"));
                IdentityUser other = new() { UserName = "Other" };
                await users.CreateAsync(other, "other-Password1");
                await users.AddToRoleAsync(other, "Editor");
                await users.CreateAsync(new IdentityUser { UserName = "admin2" }, "other-Password1");
            }

            using (IServiceScope start = services.CreateScope())
                await start.ServiceProvider.GetRequiredService<DatabaseInitializer>().RemoveOtherAccountsAsync();

            using IServiceScope scope = services.CreateScope();
            Assert.Equal([DatabaseInitializer.AdminName], scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>().Users.Select(user => user.UserName).ToList());
            Assert.Equal([DatabaseInitializer.AdminName], scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().Roles.Select(role => role.Name).ToList());
        }

        private static async Task EnsureAdminAsync(ServiceProvider services, string password)
        {
            using IServiceScope scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().EnsureAdminAsync(password);
        }

        public void Dispose() => _database.Dispose();
    }
}
