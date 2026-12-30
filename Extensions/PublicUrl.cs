namespace ELabel.Extensions
{
    /// <summary>
    /// The address the labels are published at, for the QR codes, when the admin is reached at another one.
    /// </summary>
    public static class PublicUrl
    {
        /// <summary>Configuration key; the environment variable is ELABEL_PUBLIC_URL.</summary>
        public const string PublicUrlKey = "PUBLIC_URL";

        /// <returns>The address without a trailing slash, or null when it is not configured.</returns>
        public static string? Read(IConfiguration configuration)
        {
            string? value = configuration[PublicUrlKey];
            if (string.IsNullOrWhiteSpace(value))
                return null;

            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? url)
                || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
                || url.Query.Length > 0 || url.Fragment.Length > 0 || url.UserInfo.Length > 0)
                throw new InvalidOperationException("ELABEL_PUBLIC_URL must be the full address of the labels, such as https://labels.example.com.");

            return url.AbsoluteUri.TrimEnd('/');
        }
    }
}
