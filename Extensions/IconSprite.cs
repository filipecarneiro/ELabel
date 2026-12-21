using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace ELabel.Extensions
{
    public static class IconSprite
    {
        public const string Path = "~/img/icons.svg";

        // The version query lets the sprite be cached as immutable; theme.js keeps it when it swaps the fragment.
        public static string Icon(this IUrlHelper url, string name)
        {
            HttpContext context = url.ActionContext.HttpContext;
            IFileVersionProvider versions = context.RequestServices.GetRequiredService<IFileVersionProvider>();

            return versions.AddFileVersionToPath(context.Request.PathBase, url.Content(Path)) + "#" + name;
        }
    }
}
