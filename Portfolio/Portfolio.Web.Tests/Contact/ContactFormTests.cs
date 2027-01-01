using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Web.Contact;
using Xunit;

namespace Portfolio.Web.Tests.Contact
{
    // Posts the real form through the whole pipeline; only the mailer and Cloudflare are faked.
    public class ContactFormTests
    {
        private readonly FakeMailer _mailer = new();
        private readonly FakeHumanVerifier _verifier = new();

        [Fact]
        public async Task Send_VerifiedHuman_SendsTheMessage()
        {
            _verifier.Result = HumanVerificationResult.Verified;

            var response = await PostFormAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("widget-token", _verifier.LastToken);
            Assert.Equal(1, _mailer.SentCount);
        }

        [Theory]
        [InlineData(HumanVerificationResult.Rejected, HttpStatusCode.BadRequest)]
        [InlineData(HumanVerificationResult.Unavailable, HttpStatusCode.ServiceUnavailable)]
        public async Task Send_NotVerified_DoesNotSend(HumanVerificationResult result, HttpStatusCode expected)
        {
            _verifier.Result = result;

            var response = await PostFormAsync();

            Assert.Equal(expected, response.StatusCode);
            Assert.Equal(0, _mailer.SentCount);
        }

        [Fact]
        public async Task Send_InvalidMessage_DoesNotSpendTheToken()
        {
            var response = await PostFormAsync(message: "short");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Null(_verifier.LastToken);
        }

        [Fact]
        public async Task Send_MessageWithLink_AsksToRemoveItAndDoesNotSend()
        {
            _verifier.Result = HumanVerificationResult.Verified;

            var response = await PostFormAsync(message: "Great rates at https://spam.example today.");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("Links are not accepted", await response.Content.ReadAsStringAsync());
            Assert.Null(_verifier.LastToken);
            Assert.Equal(0, _mailer.SentCount);
        }

        private async Task<HttpResponseMessage> PostFormAsync(string message = "Hello, I would like to talk.")
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Turnstile:SiteKey", "test-site-key");
                builder.UseSetting("Turnstile:SecretKey", "test-secret-key");
                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton<IContactMailer>(_mailer);
                    services.AddSingleton<IHumanVerifier>(_verifier);
                });
            });
            using var client = factory.CreateClient();

            var page = await client.GetStringAsync("/");
            Assert.Contains("data-sitekey=\"test-site-key\"", page);
            Assert.DoesNotContain("test-secret-key", page);

            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ReadAntiforgeryToken(page),
                ["contactName"] = "Visitor",
                ["contactEmail"] = "visitor@example.com",
                ["contactMessageText"] = message,
                ["cf-turnstile-response"] = "widget-token"
            });
            return await client.PostAsync("/contact", form);
        }

        private static string ReadAntiforgeryToken(string page) =>
            Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        private sealed class FakeMailer : IContactMailer
        {
            public bool IsAvailable => true;
            public int SentCount { get; private set; }

            public Task SendAsync(ContactMessage message, CancellationToken cancellationToken)
            {
                SentCount++;
                return Task.CompletedTask;
            }
        }

        private sealed class FakeHumanVerifier : IHumanVerifier
        {
            public HumanVerificationResult Result { get; set; }
            public string LastToken { get; private set; }

            public Task<HumanVerificationResult> VerifyAsync(
                string token, string visitorIp, CancellationToken cancellationToken)
            {
                LastToken = token;
                return Task.FromResult(Result);
            }
        }
    }
}
