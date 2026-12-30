namespace ELabel.Turnstile
{
    /// <summary>
    /// The keys of the Cloudflare Turnstile widget on the login page; without them the login has no such check.
    /// </summary>
    public sealed class TurnstileSettings
    {
        /// <summary>Configuration key; the environment variable is ELABEL_TURNSTILE_SITE_KEY.</summary>
        public const string SiteKeyKey = "TURNSTILE_SITE_KEY";

        /// <summary>Configuration key; the environment variable is ELABEL_TURNSTILE_SECRET_KEY.</summary>
        public const string SecretKeyKey = "TURNSTILE_SECRET_KEY";

        /// <summary>The public key, written in the login page.</summary>
        public string? SiteKey { get; private init; }

        public string? SecretKey { get; private init; }

        public bool Enabled => SiteKey != null;

        public static TurnstileSettings Read(IConfiguration configuration)
        {
            string? siteKey = configuration[SiteKeyKey];
            string? secretKey = configuration[SecretKeyKey];

            if (string.IsNullOrWhiteSpace(siteKey) && string.IsNullOrWhiteSpace(secretKey))
                return new TurnstileSettings();

            if (string.IsNullOrWhiteSpace(siteKey) || string.IsNullOrWhiteSpace(secretKey))
                throw new InvalidOperationException("Turnstile is half configured: set both ELABEL_TURNSTILE_SITE_KEY and ELABEL_TURNSTILE_SECRET_KEY, or neither.");

            return new TurnstileSettings { SiteKey = siteKey, SecretKey = secretKey };
        }
    }
}
