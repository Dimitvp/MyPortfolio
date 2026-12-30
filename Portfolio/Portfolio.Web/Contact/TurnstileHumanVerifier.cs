using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Portfolio.Web.Contact
{
    // Checks the Cloudflare Turnstile token that the visitor's browser received.
    // https://developers.cloudflare.com/turnstile/get-started/server-side-validation/
    public class TurnstileHumanVerifier : IHumanVerifier
    {
        private const string VerifyUrl = "https://challenges.cloudflare.com/turnstile/v0/siteverify";
        private const int MaxTokenLength = 2048;

        private readonly HttpClient _httpClient;
        private readonly TurnstileOptions _options;
        private readonly ILogger<TurnstileHumanVerifier> _logger;

        public TurnstileHumanVerifier(
            HttpClient httpClient,
            IOptions<TurnstileOptions> options,
            ILogger<TurnstileHumanVerifier> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<HumanVerificationResult> VerifyAsync(
            string token, string visitorIp, CancellationToken cancellationToken)
        {
            if (!_options.IsConfigured)
            {
                // Fail closed: a missing key must not silently reopen the form to bots.
                _logger.LogWarning("Contact form used but Turnstile is not configured");
                return HumanVerificationResult.Unavailable;
            }

            if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
            {
                return HumanVerificationResult.Rejected;
            }

            try
            {
                var response = await AskCloudflareAsync(token, visitorIp, cancellationToken);
                return ToResult(response);
            }
            catch (Exception exception) when (IsOutage(exception, cancellationToken))
            {
                _logger.LogError(exception, "Turnstile verification failed");
                return HumanVerificationResult.Unavailable;
            }
        }

        private async Task<SiteVerifyResponse> AskCloudflareAsync(
            string token, string visitorIp, CancellationToken cancellationToken)
        {
            var fields = new Dictionary<string, string>
            {
                ["secret"] = _options.SecretKey,
                ["response"] = token
            };

            if (!string.IsNullOrEmpty(visitorIp))
            {
                fields["remoteip"] = visitorIp;
            }

            using var content = new FormUrlEncodedContent(fields);
            using var response = await _httpClient.PostAsync(VerifyUrl, content, cancellationToken);

            // Error details come as JSON with a 4xx status too, so only 5xx is an outage.
            if ((int)response.StatusCode >= 500)
            {
                response.EnsureSuccessStatusCode();
            }

            return await response.Content.ReadFromJsonAsync<SiteVerifyResponse>(cancellationToken)
                ?? throw new JsonException("Turnstile returned an empty response.");
        }

        private HumanVerificationResult ToResult(SiteVerifyResponse response)
        {
            if (response.Success)
            {
                return HumanVerificationResult.Verified;
            }

            var errorCodes = response.ErrorCodes ?? Array.Empty<string>();
            _logger.LogWarning("Turnstile rejected a contact message: {ErrorCodes}", string.Join(", ", errorCodes));

            return Array.Exists(errorCodes, IsServiceError)
                ? HumanVerificationResult.Unavailable
                : HumanVerificationResult.Rejected;
        }

        // Our own configuration or Cloudflare is at fault, not the visitor.
        private static bool IsServiceError(string errorCode) =>
            errorCode is "missing-input-secret" or "invalid-input-secret" or "internal-error";

        private static bool IsOutage(Exception exception, CancellationToken cancellationToken) =>
            exception is HttpRequestException or JsonException or NotSupportedException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

        private sealed record SiteVerifyResponse(
            [property: JsonPropertyName("success")] bool Success,
            [property: JsonPropertyName("error-codes")] string[] ErrorCodes);
    }
}
