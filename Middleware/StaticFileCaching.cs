namespace ELabel.Middleware
{
    public static class StaticFileCaching
    {
        public const string Versioned = "public, max-age=31536000, immutable";
        public const string Unversioned = "public, max-age=604800";

        // asp-append-version and IconSprite add ?v=<hash>, so a changed file gets a new URL and the old one never changes.
        public static string CacheControlFor(HttpRequest request)
        {
            return request.Query.ContainsKey("v") ? Versioned : Unversioned;
        }
    }
}
