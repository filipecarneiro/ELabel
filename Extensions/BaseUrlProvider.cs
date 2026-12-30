namespace ELabel.Extensions
{
    public interface IBaseUrlProvider
    {
        /// <summary>
        /// The app's public address, as the visitor reached it, such as https://labels.example/elabel.
        /// </summary>
        string GetBaseUrl();
    }

    /// <summary>
    /// Reads the address from the current request; behind a proxy, UseForwardedHeaders has already set the scheme and host.
    /// </summary>
    public sealed class RequestBaseUrlProvider : IBaseUrlProvider
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public RequestBaseUrlProvider(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string GetBaseUrl()
        {
            HttpRequest request = _httpContextAccessor.HttpContext?.Request
                ?? throw new InvalidOperationException("The base URL is only known while serving a request.");

            return $"{request.Scheme}://{request.Host}{request.PathBase}";
        }
    }

    /// <summary>
    /// The address of ELABEL_PUBLIC_URL, whichever one the request came to.
    /// </summary>
    public sealed class ConfiguredBaseUrlProvider(string publicUrl) : IBaseUrlProvider
    {
        public string GetBaseUrl() => publicUrl;
    }

    public static class BaseUrlProviderExtensions
    {
        public static IServiceCollection AddBaseUrlProvider(this IServiceCollection services, IConfiguration configuration)
        {
            string? publicUrl = PublicUrl.Read(configuration);

            return publicUrl == null
                ? services.AddScoped<IBaseUrlProvider, RequestBaseUrlProvider>()
                : services.AddSingleton<IBaseUrlProvider>(new ConfiguredBaseUrlProvider(publicUrl));
        }
    }
}
