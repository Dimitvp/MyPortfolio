using System;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Portfolio.Web.Tests
{
    public class PublicPageTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public PublicPageTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task UnknownAddress_ShowsThePageNotFoundPage()
        {
            using var response = await _factory.CreateClient().GetAsync("/missing");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Contains("Page not found.", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task DownloadResume_ReturnsThePdf()
        {
            using var response = await _factory.CreateClient().GetAsync("/Home/DownloadResume");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        }

        [Fact]
        public async Task HomePage_HasOneMainHeading()
        {
            var page = await _factory.CreateClient().GetStringAsync("/");

            Assert.Single(Regex.Matches(page, "<h1[ >]"));
        }

        [Theory]
        [InlineData("/robots.txt")]
        [InlineData("/sitemap.xml")]
        [InlineData("/images/share.jpg")]
        public async Task FileForSearchEnginesAndSharing_IsServed(string path)
        {
            using var response = await _factory.CreateClient().GetAsync(path);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task HomePage_OnlyUsesImagesThatExist()
        {
            var client = _factory.CreateClient();
            var page = await client.GetStringAsync("/");
            var images = Regex.Matches(page, "<img[^>]*\\ssrc=\"([^\"]+)\"").Select(match => match.Groups[1].Value);

            foreach (var image in images)
            {
                using var response = await client.GetAsync(image);
                Assert.True(response.IsSuccessStatusCode, image);
            }
        }

        [Fact]
        public async Task FormCookie_IsSecureOverHttps()
        {
            var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

            using var response = await client.GetAsync("/");

            var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.Contains("Antiforgery"));
            Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        }
    }
}
