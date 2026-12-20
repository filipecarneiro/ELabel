using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace ELabel.Data
{
    public static class IdentitySetup
    {
        public const string LoginRateLimitPolicy = "login";

        // Requests per minute and client address; a login attempt is a GET and a POST.
        public const int LoginRequestsPerMinute = 20;

        public const int MaxFailedLoginAttempts = 5;

        public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        public static IdentityBuilder AddELabelIdentity(this IServiceCollection services)
        {
            return services.AddIdentity<IdentityUser, IdentityRole>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = false;
                    options.User.RequireUniqueEmail = false;
                    options.Password.RequiredLength = 8;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Password.RequireDigit = false;
                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = MaxFailedLoginAttempts;
                    options.Lockout.DefaultLockoutTimeSpan = LockoutDuration;
                })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();
        }

        public static IServiceCollection AddLoginRateLimiter(this IServiceCollection services)
        {
            return services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(LoginRateLimitPolicy, LoginPartition);
            });
        }

        // Behind the proxy the address is the client's only because UseForwardedHeaders runs before UseRateLimiter.
        public static RateLimitPartition<string> LoginPartition(HttpContext context)
        {
            return RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = LoginRequestsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
        }
    }
}
