using ELabel.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace ELabel.Data
{
    /// <summary>
    /// The anonymous daily count of label visits: no address, cookie or user agent is stored.
    /// </summary>
    public static partial class LabelVisits
    {
        /// <summary>
        /// A visit counts when a person reads the label: a GET by someone not signed in to the admin and not a crawler or a link preview.
        /// </summary>
        public static bool IsCountable(HttpRequest request, ClaimsPrincipal user)
        {
            if (!HttpMethods.IsGet(request.Method))
                return false;

            if (user.Identity?.IsAuthenticated == true)
                return false;

            string userAgent = request.Headers.UserAgent.ToString();

            return !string.IsNullOrWhiteSpace(userAgent) && !Robot().IsMatch(userAgent);
        }

        public static async Task RecordAsync(this ApplicationDbContext context, Guid productId, DateOnly day, CancellationToken cancellationToken = default)
        {
            if (await IncrementAsync(context, productId, day, cancellationToken) > 0)
                return;

            context.Add(new LabelVisit { ProductId = productId, Day = day, Count = 1 });

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Another request inserted the same day first: its row now exists, so count on it.
                context.ChangeTracker.Clear();
                await IncrementAsync(context, productId, day, cancellationToken);
            }
        }

        public static Task<int> CountSinceAsync(this ApplicationDbContext context, DateOnly firstDay, CancellationToken cancellationToken = default)
        {
            return context.LabelVisit.Where(v => v.Day >= firstDay).SumAsync(v => v.Count, cancellationToken);
        }

        private static Task<int> IncrementAsync(ApplicationDbContext context, Guid productId, DateOnly day, CancellationToken cancellationToken)
        {
            return context.LabelVisit
                          .Where(v => v.ProductId == productId && v.Day == day)
                          .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.Count, v => v.Count + 1), cancellationToken);
        }

        [GeneratedRegex("bot|crawl|spider|slurp|preview|facebookexternalhit|whatsapp|telegram|curl|wget|python|httpclient", RegexOptions.IgnoreCase)]
        private static partial Regex Robot();
    }
}
