using ELabel.Middleware;
using ELabel.Turnstile;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;

namespace ELabel.Tests
{
    public class TurnstileTests
    {
        private static CancellationToken Token => TestContext.Current.CancellationToken;

        private readonly RecordingLogger<TurnstileVerifier> _logger = new();

        [Theory]
        [InlineData(null, null)]
        [InlineData("", " ")]
        public async Task Without_keys_every_login_passes_and_cloudflare_is_not_asked(string? siteKey, string? secretKey)
        {
            FakeCloudflare cloudflare = new(_ => throw new InvalidOperationException("Cloudflare was asked."));

            Assert.Equal(TurnstileOutcome.Passed, await Verifier(cloudflare, siteKey, secretKey).VerifyAsync(null, Token));
        }

        [Theory]
        [InlineData("site", null)]
        [InlineData("site", "")]
        [InlineData(null, "secret")]
        [InlineData(" ", "secret")]
        public void Only_one_key_stops_the_app(string? siteKey, string? secretKey)
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => Settings(siteKey, secretKey));

            Assert.Contains("ELABEL_TURNSTILE_SITE_KEY", error.Message);
            Assert.Contains("ELABEL_TURNSTILE_SECRET_KEY", error.Message);
        }

        [Fact]
        public async Task A_good_token_passes_and_is_sent_with_the_secret()
        {
            FakeCloudflare cloudflare = new(_ => Json("""{"success":true,"error-codes":[]}"""));

            Assert.Equal(TurnstileOutcome.Passed, await Verifier(cloudflare).VerifyAsync("token", Token));
            Assert.Equal(TurnstileVerifier.VerifyAddress, cloudflare.Address);
            Assert.Equal("secret=secret&response=token", cloudflare.Body);
        }

        [Fact]
        public async Task A_missing_or_oversized_token_is_refused_without_asking_cloudflare()
        {
            FakeCloudflare cloudflare = new(_ => throw new InvalidOperationException("Cloudflare was asked."));
            TurnstileVerifier verifier = Verifier(cloudflare);

            Assert.Equal(TurnstileOutcome.Refused, await verifier.VerifyAsync(null, Token));
            Assert.Equal(TurnstileOutcome.Refused, await verifier.VerifyAsync("", Token));
            Assert.Equal(TurnstileOutcome.Refused, await verifier.VerifyAsync(new string('a', TurnstileVerifier.MaxTokenLength + 1), Token));
        }

        [Theory]
        [InlineData("invalid-input-response")]
        [InlineData("timeout-or-duplicate")]
        public async Task A_token_that_cloudflare_rejects_is_refused(string errorCode)
        {
            FakeCloudflare cloudflare = new(_ => Json($$"""{"success":false,"error-codes":["{{errorCode}}"]}"""));

            Assert.Equal(TurnstileOutcome.Refused, await Verifier(cloudflare).VerifyAsync("token", Token));
            Assert.Empty(_logger.Levels);
        }

        [Theory]
        [InlineData("""{"success":false,"error-codes":["invalid-input-secret"]}""")]
        [InlineData("""{"success":false,"error-codes":["internal-error"]}""")]
        [InlineData("""{"success":false,"error-codes":[]}""")]
        [InlineData("""{"success":false}""")]
        [InlineData("""{"error-codes":[]}""")]
        [InlineData("null")]
        [InlineData("<html>Bad gateway</html>")]
        public async Task An_answer_that_does_not_judge_the_token_is_logged_as_an_error(string body)
        {
            FakeCloudflare cloudflare = new(_ => Json(body));

            Assert.Equal(TurnstileOutcome.Unavailable, await Verifier(cloudflare).VerifyAsync("token", Token));
            Assert.Equal([LogLevel.Error], _logger.Levels);
        }

        [Fact]
        public async Task No_answer_is_logged_as_an_error()
        {
            Exception[] failures = [new HttpRequestException("No route"), new TaskCanceledException("Timeout")];

            foreach (Exception failure in failures)
                Assert.Equal(TurnstileOutcome.Unavailable, await Verifier(new FakeCloudflare(_ => throw failure)).VerifyAsync("token", Token));

            Assert.Equal([LogLevel.Error, LogLevel.Error], _logger.Levels);
        }

        [Fact]
        public async Task A_visitor_who_leaves_is_not_an_error_of_cloudflare()
        {
            using CancellationTokenSource left = new();
            await left.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Verifier(new FakeCloudflare(_ => Json("{}"))).VerifyAsync("token", left.Token));
            Assert.Empty(_logger.Levels);
        }

        [Fact]
        public void The_login_policy_names_cloudflare_only_with_turnstile()
        {
            Assert.DoesNotContain("cloudflare", SecurityHeadersExtensions.LoginContentSecurityPolicy(withTurnstile: false));

            string policy = SecurityHeadersExtensions.LoginContentSecurityPolicy(withTurnstile: true);
            Assert.Contains("script-src 'self' https://challenges.cloudflare.com;", policy);
            Assert.Contains("frame-src https://challenges.cloudflare.com;", policy);
        }

        private TurnstileVerifier Verifier(FakeCloudflare cloudflare, string? siteKey = "site", string? secretKey = "secret") =>
            new(new HttpClient(cloudflare), Settings(siteKey, secretKey), _logger);

        private static TurnstileSettings Settings(string? siteKey, string? secretKey) => TurnstileSettings.Read(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["TURNSTILE_SITE_KEY"] = siteKey, ["TURNSTILE_SECRET_KEY"] = secretKey })
            .Build());

        private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body) };

        private sealed class FakeCloudflare(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
        {
            public Uri? Address { get; private set; }

            public string? Body { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Address = request.RequestUri;
                Body = await request.Content!.ReadAsStringAsync(cancellationToken);
                return answer(request);
            }
        }
    }
}
