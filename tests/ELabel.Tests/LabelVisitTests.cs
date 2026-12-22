using ELabel.Data;
using ELabel.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ELabel.Tests
{
    public class LabelVisitTests : IDisposable
    {
        private const string Phone = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_2 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.2 Mobile/15E148 Safari/604.1";

        private static readonly DateOnly Today = new(2026, 12, 22);

        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public void A_person_reading_the_label_on_a_phone_counts()
        {
            Assert.True(LabelVisits.IsCountable(Request("GET", Phone), Anonymous()));
        }

        [Theory]
        [InlineData("HEAD", Phone)]
        [InlineData("GET", "")]
        [InlineData("GET", "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)")]
        [InlineData("GET", "facebookexternalhit/1.1 (+http://www.facebook.com/externalhit_uatext.php)")]
        [InlineData("GET", "WhatsApp/2.24.1 A")]
        [InlineData("GET", "curl/8.5.0")]
        public void A_crawler_a_link_preview_or_a_head_request_does_not_count(string method, string userAgent)
        {
            Assert.False(LabelVisits.IsCountable(Request(method, userAgent), Anonymous()));
        }

        [Fact]
        public void The_admin_checking_a_label_does_not_count()
        {
            ClaimsPrincipal admin = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Admin")], "Identity.Application"));

            Assert.False(LabelVisits.IsCountable(Request("GET", Phone), admin));
        }

        [Fact]
        public async Task Visits_on_one_day_add_up_in_one_row_and_a_new_day_starts_another()
        {
            Product product = await _database.AddProductAsync("Contagem");

            using (ApplicationDbContext context = _database.CreateContext())
            {
                await context.RecordAsync(product.Id, Today.AddDays(-1), Token);
                await context.RecordAsync(product.Id, Today, Token);
                await context.RecordAsync(product.Id, Today, Token);
            }

            using ApplicationDbContext reader = _database.CreateContext();
            List<LabelVisit> visits = await reader.LabelVisit.OrderBy(v => v.Day).ToListAsync(Token);
            Assert.Equal([(Today.AddDays(-1), 1), (Today, 2)], visits.Select(v => (v.Day, v.Count)));
            Assert.Equal(2, await reader.CountSinceAsync(Today, Token));
        }

        [Fact]
        public async Task Deleting_a_product_deletes_its_visits()
        {
            Product product = await _database.AddProductAsync("Apagado");
            using (ApplicationDbContext context = _database.CreateContext())
                await context.RecordAsync(product.Id, Today, Token);

            using (ApplicationDbContext context = _database.CreateContext())
                await context.Product.Where(p => p.Id == product.Id).ExecuteDeleteAsync(Token);

            using ApplicationDbContext reader = _database.CreateContext();
            Assert.False(await reader.LabelVisit.AnyAsync(Token));
        }

        private static HttpRequest Request(string method, string userAgent)
        {
            DefaultHttpContext context = new();
            context.Request.Method = method;
            context.Request.Headers.UserAgent = userAgent;

            return context.Request;
        }

        private static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

        public void Dispose() => _database.Dispose();
    }
}
