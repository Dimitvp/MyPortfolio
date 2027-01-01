using System;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Portfolio.Web.Contact
{
    // Spam exists to deliver a link, and some of it gets past Turnstile. A person sees the error and can remove the link.
    // Bare names such as "ASP.NET" or "example.com" are allowed, because honest messages contain them too.
    [AttributeUsage(AttributeTargets.Property)]
    public sealed partial class NoLinksAttribute : ValidationAttribute
    {
        public NoLinksAttribute() : base("Links are not accepted here. Please remove them and send the message again.")
        {
        }

        public override bool IsValid(object value) => value is not string text || !LinkPattern().IsMatch(text);

        // Web addresses, HTML links and forum links.
        [GeneratedRegex(@"https?://|\bwww\.|<a\s|\[url\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex LinkPattern();
    }
}
