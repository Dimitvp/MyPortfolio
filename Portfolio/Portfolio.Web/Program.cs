
using System;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Portfolio.Web.Contact;
using Portfolio.Web.Controllers;
using Portfolio.Web.Security;

var builder = WebApplication.CreateBuilder(args);
// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);
builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));

builder.Services.Configure<ContactOptions>(builder.Configuration.GetSection(ContactOptions.SectionName));
builder.Services.AddSingleton<IContactMailer, SmtpContactMailer>();

builder.Services.Configure<TurnstileOptions>(builder.Configuration.GetSection(TurnstileOptions.SectionName));
builder.Services.AddHttpClient<IHumanVerifier, TurnstileHumanVerifier>(client => client.Timeout = TimeSpan.FromSeconds(10));

// At most 5 contact form posts per visitor IP every 10 minutes.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(ContactController.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
});

// TLS is terminated by the nginx reverse proxy in front of the container.
// Docker's port publishing rewrites the source address, so the proxy is not on
// loopback from the app's point of view; the port is bound to 127.0.0.1 only.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseSecurityHeaders();

app.UseRouting();
app.UseRateLimiter();

app.UseAuthorization();

// Compressed at publish time; the versioned addresses in the pages are cached for good.
app.MapStaticAssets();

// MapControllerRoute alone does not hand the versioned addresses to the views; MapControllers does, for every controller.
app.MapControllers().WithStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapFallbackToController(nameof(HomeController.PageNotFound), "Home");

app.Run();

// Lets the integration tests start the app.
public partial class Program { }
