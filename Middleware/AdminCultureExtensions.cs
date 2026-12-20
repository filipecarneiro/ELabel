using System.Globalization;

namespace ELabel.Middleware
{
    public static class AdminCultureExtensions
    {
        private static readonly PathString AdminPath = new("/Admin");

        /// <summary>
        /// Formats and binds admin numbers with the invariant culture, so a form shown in one
        /// language is never read back in another (where "0,75" would become 75).
        /// </summary>
        public static IApplicationBuilder UseInvariantCultureForAdmin(this IApplicationBuilder app)
        {
            return app.UseWhen(
                context => context.Request.Path.StartsWithSegments(AdminPath),
                admin => admin.Use(async (context, next) =>
                {
                    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                    await next(context);
                }));
        }
    }
}
