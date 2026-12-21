using Microsoft.AspNetCore.Identity;

namespace ELabel.Data
{
    /// <summary>
    /// Creates the Admin role and user, sets the user's password to the configured one, and removes every other account and role, on every start.
    /// </summary>
    public class DatabaseInitializer
    {
        public const string AdminName = "Admin";

        /// <summary>Configuration key; the environment variable is ELABEL_ADMIN_PASSWORD.</summary>
        public const string AdminPasswordKey = "ADMIN_PASSWORD";

        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<DatabaseInitializer> _logger;

        public DatabaseInitializer(UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager, ILogger<DatabaseInitializer> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
        }

        public async Task EnsureAdminAsync(string adminPassword)
        {
            if (!await _roleManager.RoleExistsAsync(AdminName))
                ThrowIfFailed(await _roleManager.CreateAsync(new IdentityRole(AdminName)), "create the Admin role");

            IdentityUser? adminUser = await _userManager.FindByNameAsync(AdminName);

            if (adminUser == null)
            {
                adminUser = new IdentityUser { UserName = AdminName };
                ThrowIfFailed(await _userManager.CreateAsync(adminUser, adminPassword), "create the admin user");
                ThrowIfFailed(await _userManager.AddToRoleAsync(adminUser, AdminName), "give the admin user the Admin role");
                _logger.LogInformation("Admin user {UserName} created", AdminName);
                return;
            }

            string token = await _userManager.GeneratePasswordResetTokenAsync(adminUser);
            ThrowIfFailed(await _userManager.ResetPasswordAsync(adminUser, token, adminPassword), "set the admin password");

            // A restart is how the owner unlocks an admin locked out by failed logins.
            ThrowIfFailed(await _userManager.SetLockoutEnabledAsync(adminUser, true), "enable lockout for the admin user");
            ThrowIfFailed(await _userManager.SetLockoutEndDateAsync(adminUser, null), "unlock the admin user");
            ThrowIfFailed(await _userManager.ResetAccessFailedCountAsync(adminUser), "reset the failed logins of the admin user");
            _logger.LogInformation("Password of admin user {UserName} set from the configuration", AdminName);
        }

        /// <summary>
        /// Deletes every user and role but Admin: the admin, configured by the deployment, is the only account the app knows.
        /// </summary>
        public async Task RemoveOtherAccountsAsync()
        {
            List<IdentityUser> users = _userManager.Users.Where(user => user.UserName != AdminName).ToList();
            foreach (IdentityUser user in users)
            {
                ThrowIfFailed(await _userManager.DeleteAsync(user), $"delete the user {user.UserName}");
                _logger.LogWarning("User {UserName} deleted: only the admin user may sign in", user.UserName);
            }

            List<IdentityRole> roles = _roleManager.Roles.Where(role => role.Name != AdminName).ToList();
            foreach (IdentityRole role in roles)
            {
                ThrowIfFailed(await _roleManager.DeleteAsync(role), $"delete the role {role.Name}");
                _logger.LogWarning("Role {RoleName} deleted: only the Admin role is kept", role.Name);
            }
        }

        public static string ReadAdminPassword(IConfiguration configuration)
        {
            string? password = configuration[AdminPasswordKey];

            if (string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("The admin password is not configured: set the environment variable ELABEL_ADMIN_PASSWORD (in Docker, ADMIN_PASSWORD in the .env file).");

            return password;
        }

        private static void ThrowIfFailed(IdentityResult result, string action)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not {action}: {string.Join(" ", result.Errors.Select(error => error.Description))}");
        }
    }
}
