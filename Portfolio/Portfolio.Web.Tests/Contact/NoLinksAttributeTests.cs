using Portfolio.Web.Contact;
using Xunit;

namespace Portfolio.Web.Tests.Contact
{
    public class NoLinksAttributeTests
    {
        private readonly NoLinksAttribute _attribute = new();

        [Theory]
        [InlineData("I found that car rental https://spam.example offered great rates.")]
        [InlineData("HTTP://SPAM.EXAMPLE")]
        [InlineData("Visit www.spam.example today")]
        [InlineData("Search for <a href='//spam.example'>car hire</a>")]
        [InlineData("[url=spam.example]car hire[/url]")]
        public void IsValid_TextWithLink_ReturnsFalse(string text)
        {
            Assert.False(_attribute.IsValid(text));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("We need an ASP.NET and Node.js developer, write to jobs@example.com.")]
        [InlineData("I saw dimitar-nikolov.net and would like to talk. Is <b> faster than <article>?")]
        [InlineData("Здравей, искам да поговорим за проект.")]
        public void IsValid_TextWithoutLink_ReturnsTrue(string text)
        {
            Assert.True(_attribute.IsValid(text));
        }
    }
}
