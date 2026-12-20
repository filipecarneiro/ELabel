using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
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

        public static readonly AuthorizationPolicy SignedInUser = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

        /// <summary>
        /// Every controller needs a signed-in user unless it says [AllowAnonymous], so a new one is private when its author forgets.
        /// A filter rather than a fallback policy: a URL that matches no endpoint stays a 404 instead of a redirect to the login.
        /// </summary>
        public static void RequireSignedInUser(MvcOptions options)
        {
            options.Filters.Add(new AuthorizeFilter(SignedInUser));
        }

        public static void RequireSignedInUser(RazorPagesOptions options)
        {
            options.Conventions.AuthorizeFolder("/");
            options.Conventions.AuthorizeAreaFolder("Identity", "/");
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
