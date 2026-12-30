using System.Text.Json;
using System.Text.Json.Serialization;

namespace ELabel.Turnstile
{
    public enum TurnstileOutcome
    {
        Passed,
        Refused,

        /// <summary>Cloudflare did not answer, or not to the question: the visitor may be fine, but nobody can tell.</summary>
        Unavailable
    }

    /// <summary>
    /// Asks Cloudflare whether the token that came with a login is good.
    /// </summary>
    public sealed class TurnstileVerifier(HttpClient httpClient, TurnstileSettings settings, ILogger<TurnstileVerifier> logger)
    {
        /// <summary>Name of the form field that the widget adds.</summary>
        public const string TokenField = "cf-turnstile-response";

        public const int MaxTokenLength = 2048;

        public static readonly Uri VerifyAddress = new("https://challenges.cloudflare.com/turnstile/v0/siteverify");

        public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        // Errors of the token; any other is about the keys or the service, not about the visitor.
        private static readonly string[] TokenErrors = ["missing-input-response", "invalid-input-response", "timeout-or-duplicate"];

        public async Task<TurnstileOutcome> VerifyAsync(string? token, CancellationToken cancellationToken)
        {
            if (!settings.Enabled)
                return TurnstileOutcome.Passed;

            if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
                return TurnstileOutcome.Refused;

            try
            {
                using FormUrlEncodedContent form = new(new Dictionary<string, string> { ["secret"] = settings.SecretKey!, ["response"] = token });
                using HttpResponseMessage response = await httpClient.PostAsync(VerifyAddress, form, cancellationToken);
                Answer answer = JsonSerializer.Deserialize<Answer>(await response.Content.ReadAsStringAsync(cancellationToken))
                    ?? throw new JsonException("The answer is empty.");

                return Judge(answer);
            }
            catch (Exception e) when (e is HttpRequestException or JsonException || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                logger.LogError(e, "Turnstile could not be asked about a login");
                return TurnstileOutcome.Unavailable;
            }
        }

        private TurnstileOutcome Judge(Answer answer)
        {
            if (answer.Success)
                return TurnstileOutcome.Passed;

            if (answer.ErrorCodes.Length > 0 && answer.ErrorCodes.All(TokenErrors.Contains))
                return TurnstileOutcome.Refused;

            logger.LogError("Turnstile did not check a login: {ErrorCodes}", string.Join(", ", answer.ErrorCodes));
            return TurnstileOutcome.Unavailable;
        }

        private sealed record Answer
        {
            [JsonPropertyName("success")]
            public required bool Success { get; init; }

            [JsonPropertyName("error-codes")]
            public string[] ErrorCodes { get; init; } = [];
        }
    }

    public static class TurnstileExtensions
    {
        public static IServiceCollection AddTurnstile(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton(TurnstileSettings.Read(configuration));
            services.AddHttpClient<TurnstileVerifier>(client => client.Timeout = TurnstileVerifier.Timeout);

            return services;
        }
    }
}
