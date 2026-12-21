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

        public const string CrossOriginOpenerPolicy = "same-origin";

        public const string PermissionsPolicy = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";

        // The admin and its login share a layout that this policy does not cover, so they get no CSP.
        private static readonly PathString[] AdminPaths = [new("/Admin"), new("/Identity")];

        public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        {
            return app.Use(async (context, next) =>
            {
                IHeaderDictionary headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = PermissionsPolicy;
                headers["Cross-Origin-Opener-Policy"] = CrossOriginOpenerPolicy;

                if (!AdminPaths.Any(path => context.Request.Path.StartsWithSegments(path)))
                    headers.ContentSecurityPolicy = PublicContentSecurityPolicy;

                await next(context);
            });
        }
    }
}
