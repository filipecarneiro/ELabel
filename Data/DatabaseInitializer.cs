using Microsoft.AspNetCore.Identity;

namespace ELabel.Data
{
    /// <summary>
    /// Creates the Admin role and user, and sets the user's password to the configured one on every start.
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
