using Microsoft.AspNetCore.Mvc;

namespace ELabel.Extensions
{
    public static class UrlHelper
    {
        // LocalRedirect throws on a URL that is not local; this keeps a forged returnUrl from becoming a 500.
        public static string LocalOrDefault(IUrlHelper url, string? returnUrl, string fallback)
        {
            return url.IsLocalUrl(returnUrl) ? returnUrl! : url.Content(fallback);
        }
    }
}
