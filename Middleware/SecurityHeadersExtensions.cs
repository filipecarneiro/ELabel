using ELabel.Turnstile;

namespace ELabel.Middleware
{
    /// <summary>
    /// Sends the security headers the app owns. Strict-Transport-Security belongs to the reverse proxy, where TLS ends.
    /// </summary>
    public static class SecurityHeadersExtensions
    {
        /// <summary>
        /// The policy of the public pages, which load only their own scripts, styles and images. Their scripts write no HTML,
        /// so Trusted Types is enforced with no policy at all.
        /// </summary>
        public const string PublicContentSecurityPolicy =
            "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src data:; " +
            "base-uri 'none'; form-action 'self'; frame-ancestors 'none'; " +
            "require-trusted-types-for 'script'; trusted-types 'none'";

        private const string TurnstileOrigin = "https://challenges.cloudflare.com";

        public const string CrossOriginOpenerPolicy = "same-origin";

        public const string PermissionsPolicy = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";

        // The scripts and styles of the admin are not ready for a policy, so it gets no CSP.
        private static readonly PathString[] AdminPaths = [new("/Admin"), new("/Identity")];

        private static readonly PathString LoginPath = new("/Identity/Account/Login");

        /// <summary>
        /// The policy of the login page: its own files, and Turnstile only when it is on. No Trusted Types, as jQuery writes HTML.
        /// </summary>
        public static string LoginContentSecurityPolicy(bool withTurnstile)
        {
            string turnstile = withTurnstile ? $" {TurnstileOrigin}" : "";

            return $"default-src 'none'; script-src 'self'{turnstile}; frame-src {(withTurnstile ? TurnstileOrigin : "'none'")}; " +
                "style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self'; " +
                "base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
        }

        public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        {
            string loginPolicy = LoginContentSecurityPolicy(app.ApplicationServices.GetRequiredService<TurnstileSettings>().Enabled);

            return app.Use(async (context, next) =>
            {
                IHeaderDictionary headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = PermissionsPolicy;
                headers["Cross-Origin-Opener-Policy"] = CrossOriginOpenerPolicy;

                if (context.Request.Path.StartsWithSegments(LoginPath))
                    headers.ContentSecurityPolicy = loginPolicy;
                else if (!AdminPaths.Any(path => context.Request.Path.StartsWithSegments(path)))
                    headers.ContentSecurityPolicy = PublicContentSecurityPolicy;

                await next(context);
            });
        }
    }
}
