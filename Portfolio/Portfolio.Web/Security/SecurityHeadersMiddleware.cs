using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Portfolio.Web.Security
{
    // Tells the browser what this site may load, so that an injected script or frame does not run.
    public class SecurityHeadersMiddleware
    {
        // Everything comes from this site, except the Turnstile widget on the contact form.
        // https://developers.cloudflare.com/turnstile/reference/content-security-policy/
        private const string Turnstile = "https://challenges.cloudflare.com";

        private static readonly string ContentSecurityPolicy = string.Join("; ",
            "default-src 'self'",
            $"script-src 'self' {Turnstile}",
            $"frame-src {Turnstile}",
            "img-src 'self' data:",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'self'");

        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public Task InvokeAsync(HttpContext context)
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

            return _next(context);
        }
    }

    public static class SecurityHeadersMiddlewareExtensions
    {
        public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
            app.UseMiddleware<SecurityHeadersMiddleware>();
    }
}
