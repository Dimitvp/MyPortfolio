using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Portfolio.Web.Contact;
using Xunit;

namespace Portfolio.Web.Tests.Contact
{
    public class TurnstileHumanVerifierTests
    {
        [Fact]
        public async Task VerifyAsync_AcceptedToken_ReturnsVerifiedAndSendsTheToken()
        {
            var handler = RespondWith(HttpStatusCode.OK, """{"success":true,"error-codes":[]}""");

            var result = await VerifyAsync(handler, "token");

            Assert.Equal(HumanVerificationResult.Verified, result);
            Assert.Equal("secret=secret&response=token&remoteip=203.0.113.7", handler.LastRequestBody);
        }

        [Theory]
        [InlineData("invalid-input-response", HumanVerificationResult.Rejected)]
        [InlineData("timeout-or-duplicate", HumanVerificationResult.Rejected)]
        [InlineData("invalid-input-secret", HumanVerificationResult.Unavailable)]
        [InlineData("internal-error", HumanVerificationResult.Unavailable)]
        public async Task VerifyAsync_FailedToken_SeparatesVisitorFromServiceErrors(
            string errorCode, HumanVerificationResult expected)
        {
            var handler = RespondWith(
                HttpStatusCode.BadRequest, $$"""{"success":false,"error-codes":["{{errorCode}}"]}""");

            Assert.Equal(expected, await VerifyAsync(handler, "token"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task VerifyAsync_MissingToken_IsRejectedWithoutARequest(string token)
        {
            var handler = RespondWith(HttpStatusCode.OK, """{"success":true}""");

            Assert.Equal(HumanVerificationResult.Rejected, await VerifyAsync(handler, token));
            Assert.Null(handler.LastRequestBody);
        }

        [Fact]
        public async Task VerifyAsync_OversizedToken_IsRejectedWithoutARequest()
        {
            var handler = RespondWith(HttpStatusCode.OK, """{"success":true}""");

            Assert.Equal(HumanVerificationResult.Rejected, await VerifyAsync(handler, new string('x', 2049)));
            Assert.Null(handler.LastRequestBody);
        }

        [Fact]
        public async Task VerifyAsync_MissingSecretKey_IsUnavailable()
        {
            var handler = RespondWith(HttpStatusCode.OK, """{"success":true}""");

            var result = await VerifyAsync(handler, "token", secretKey: "");

            Assert.Equal(HumanVerificationResult.Unavailable, result);
            Assert.Null(handler.LastRequestBody);
        }

        [Fact]
        public async Task VerifyAsync_CloudflareError_IsUnavailable()
        {
            var handler = RespondWith(HttpStatusCode.BadGateway, "<html>");

            Assert.Equal(HumanVerificationResult.Unavailable, await VerifyAsync(handler, "token"));
        }

        [Fact]
        public async Task VerifyAsync_Timeout_IsUnavailable()
        {
            var handler = new StubHttpMessageHandler(() => throw new TaskCanceledException());

            Assert.Equal(HumanVerificationResult.Unavailable, await VerifyAsync(handler, "token"));
        }

        private static StubHttpMessageHandler RespondWith(HttpStatusCode status, string body) =>
            new(() => new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });

        private static async Task<HumanVerificationResult> VerifyAsync(
            HttpMessageHandler handler, string token, string secretKey = "secret")
        {
            using var httpClient = new HttpClient(handler);
            var options = Options.Create(new TurnstileOptions { SiteKey = "site", SecretKey = secretKey });
            var verifier = new TurnstileHumanVerifier(
                httpClient, options, NullLogger<TurnstileHumanVerifier>.Instance);

            return await verifier.VerifyAsync(token, "203.0.113.7", CancellationToken.None);
        }
    }
}
