namespace Portfolio.Web.Contact
{
    public class TurnstileOptions
    {
        public const string SectionName = "Turnstile";

        // The hidden field that the Turnstile widget adds to its form.
        public const string TokenFieldName = "cf-turnstile-response";

        public string SiteKey { get; set; }
        public string SecretKey { get; set; }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(SiteKey) && !string.IsNullOrWhiteSpace(SecretKey);
    }
}
