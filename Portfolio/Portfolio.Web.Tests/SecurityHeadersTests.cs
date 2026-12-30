using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Portfolio.Web.Tests
{
    public class SecurityHeadersTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public SecurityHeadersTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/Home/Error")]
        [InlineData("/css/layout.css")]
        [InlineData("/missing")]
        public async Task Response_HasTheSecurityHeaders(string path)
        {
            using var response = await _factory.CreateClient().GetAsync(path);

            var policy = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Contains("default-src 'self'", policy);
            Assert.DoesNotContain("unsafe", policy);
            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        }

        // The policy blocks these, so the page would break without an error on the server.
        [Theory]
        [InlineData("<script(?![^>]*\\bsrc=)")]
        [InlineData("<style")]
        [InlineData("<[^>]+\\s(style|on[a-z]+)=")]
        public async Task HomePage_HasNoInlineCode(string inlineCode)
        {
            var page = await _factory.CreateClient().GetStringAsync("/");

            Assert.DoesNotMatch(new Regex(inlineCode, RegexOptions.IgnoreCase), page);
        }
    }
}
