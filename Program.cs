using ELabel.Data;
using ELabel.Extensions;
using ELabel.Localization;
using ELabel.Middleware;
using ELabel.Models;
using ELabel.Turnstile;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using IPNetwork = System.Net.IPNetwork;

var builder = WebApplication.CreateBuilder(args);

// The Server header only tells a visitor which web server runs the app.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Load Producer configuration from appsettings.json
builder.Services.Configure<Producer>(builder.Configuration.GetSection("Producer"));

// Load environment variable with ELABEL prefix
builder.Configuration.AddEnvironmentVariables(prefix: "ELABEL_");

builder.AddAdminPort();

builder.Services.AddELabelIdentity();
builder.Services.AddLoginRateLimiter();
builder.Services.AddTurnstile(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

// Only the scaffolded Login and Logout pages exist: the default Identity UI would expose Register to anyone.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/Login";
});

// Adding the view/localization services
builder.Services.AddLocalization();
// Loaded at startup so a malformed glossary stops the app before it serves a label.
builder.Services.AddSingleton<IGlossary>(Glossary.LoadEmbedded());
builder.Services.AddSingleton<ICountryNames>(CountryNames.LoadEmbedded());
builder.Services.AddSingleton<IProvenancePhrases>(ProvenancePhrases.LoadEmbedded());
builder.Services.AddControllersWithViews(IdentitySetup.RequireSignedInUser).AddViewLocalization();
builder.Services.AddSingleton<IStringLocalizerFactory, ResourceManagerStringLocalizerFactory>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddBaseUrlProvider(builder.Configuration);
builder.Services.AddScoped<ELabel.Labels.LabelReader>();
builder.Services.AddScoped<ELabel.Labels.LabelPdf>();
builder.Services.AddScoped<ELabel.Data.DashboardReader>();

builder.Services.AddRazorPages(IdentitySetup.RequireSignedInUser);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    string? knownProxy = builder.Configuration.GetValue<string>("KnownProxy");
    if (!String.IsNullOrWhiteSpace(knownProxy))
        options.KnownProxies.Add(IPAddress.Parse(knownProxy));

    string? knownNetworks = builder.Configuration.GetValue<string>("KnownNetworks");
    if (!String.IsNullOrWhiteSpace(knownNetworks))
    {
        foreach (string knownNetwork in knownNetworks.Split(','))
        {
            options.KnownIPNetworks.Add(IPNetwork.Parse(knownNetwork));
        }
    }
});

//builder.Services.AddTransient<UrlResolver>();

builder.Services.AddTransient<DatabaseInitializer>();
builder.Services.AddTransient<IStartupFilter, DatabaseInitializationStartupFilter>();

// Configure supported cultures and localization options
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    // Official languages of the EU (and ISO 639-1 language codes)
    CultureInfo[] supportedCultures = new[]
    {
        new CultureInfo("bg"), // Bulgarian (BG)
        new CultureInfo("hr"), // Croatian (HR)
        new CultureInfo("cs"), // Czech (CS)
        new CultureInfo("da"), // Danish (DA)
        new CultureInfo("nl"), // Dutch (NL)
        new CultureInfo("en"), // English (EN)
        new CultureInfo("et"), // Estonian (ET)
        new CultureInfo("fi"), // Finnish (FI)
        new CultureInfo("fr"), // French (FR)
        new CultureInfo("de"), // German (DE)
        new CultureInfo("el"), // Greek (EL)
        new CultureInfo("hu"), // Hungarian (HU)
        new CultureInfo("ga"), // Irish (GA)
        new CultureInfo("it"), // Italian (IT)
        new CultureInfo("lv"), // Latvian (LV)
        new CultureInfo("lt"), // Lithuanian (LT)
        new CultureInfo("mt"), // Maltese (MT)
        new CultureInfo("pl"), // Polish (PL)
        new CultureInfo("pt"), // Portuguese (PT)
        new CultureInfo("ro"), // Romanian (RO)
        new CultureInfo("sk"), // Slovak (SK)
        new CultureInfo("sl"), // Slovene (SL)
        new CultureInfo("es"), // Spanish (ES)
        new CultureInfo("sv"), // Swedish (SV)
    };

    // State what the default culture for your application is. This will be used if no specific culture
    // can be determined for a given request.
    options.DefaultRequestCulture = new RequestCulture(culture: "en", uiCulture: "en");

    // You must explicitly state which cultures your application supports.
    // These are the cultures the app supports for formatting numbers, dates, etc.
    options.SupportedCultures = supportedCultures;

    // These are the cultures the app supports for UI strings, i.e. we have localized resources for.
    options.SupportedUICultures = supportedCultures;

    // Using Accept-Language HTTP header from browsers
    options.ApplyCurrentCultureToResponseHeaders = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    // The database is migrated by DatabaseInitializationStartupFilter, in every environment.
    app.UseExceptionHandler("/Home/Error/500");
}

app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");

// TLS ends at the reverse proxy, which owns the HTTPS redirect and Strict-Transport-Security.
app.UseForwardedHeaders();
app.UseSecurityHeaders();

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = StaticFileCaching.CacheControlFor(ctx.Context.Request)
});

app.UseRouting();
app.UseAdminPort();
app.UseRateLimiter();

var locOptions = app.Services.GetService<IOptions<RequestLocalizationOptions>>();
app.UseRequestLocalization(locOptions?.Value!);
app.UseInvariantCultureForAdmin();

app.UseAuthorization();

app.MapControllerRoute(
    name: "Admin",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.MapRazorPages();

// For the reverse proxy and the CI smoke test: 200 when the app reaches its database, 503 otherwise.
app.MapHealthChecks("/healthz").AllowAnonymous().DisableRateLimiting();

app.Run();
