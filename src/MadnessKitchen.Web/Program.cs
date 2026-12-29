using System.Globalization;
using MadnessKitchen.Web.Components;
using MadnessKitchen.Web.Data;
using MadnessKitchen.Web.Identity;
using MadnessKitchen.Web.Recipes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, AdminAuthenticationStateProvider>();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddAuthorizationBuilder().AddPolicy("Administrator", p => p.RequireAuthenticatedUser().RequireRole("Administrator"));
var connection = builder.Configuration.GetConnectionString("Kitchen") ??
    throw new InvalidOperationException("Set ConnectionStrings__Kitchen to a local PostgreSQL connection string. See README.md.");
builder.Services.AddDbContextFactory<KitchenDb>(o => o.UseNpgsql(connection));
builder.Services.AddIdentityCore<IdentityUser>(o =>
{
    o.Password.RequiredLength = 12;
    o.User.RequireUniqueEmail = true;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<KitchenDb>().AddSignInManager().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/Login";
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});
builder.Services.AddScoped<RecipeOperations>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
var app = builder.Build();

if (args.Contains("--migrate"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<KitchenDb>().Database.MigrateAsync();
    Console.WriteLine("Database migrations applied.");
    return;
}
if (args.Contains("--provision-admin"))
{
    await AdminProvisioning.Run(app.Services);
    return;
}
if (args.Contains("--seed-development"))
{
    if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Development seed requires the Development environment.");
    await DevelopmentContent.Seed(app.Services);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new("en"),
    SupportedCultures = [new CultureInfo("en"), new CultureInfo("fr-CA")],
    SupportedUICultures = [new CultureInfo("en"), new CultureInfo("fr-CA")],
    RequestCultureProviders = [new RouteLocaleProvider()]
});
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/admin") || context.Request.Path.StartsWithSegments("/Account"))
    {
        context.Response.Headers.CacheControl = "no-store, private";
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
    }
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});
app.UseAntiforgery();
app.MapPost("/Account/Logout", async (HttpContext context, Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery) =>
{
    try { await antiforgery.ValidateRequestAsync(context); }
    catch (Microsoft.AspNetCore.Antiforgery.AntiforgeryValidationException) { return Results.BadRequest("Invalid request."); }
    await context.SignOutAsync(IdentityConstants.ApplicationScheme);
    return Results.LocalRedirect("/en/recipes");
}).RequireAuthorization();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode().AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(MadnessKitchen.Web.Client._Imports).Assembly);
app.Run();

public partial class Program;

internal sealed class RouteLocaleProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var first = httpContext.Request.Path.Value?.Split('/').ElementAtOrDefault(1);
        return Task.FromResult<ProviderCultureResult?>(first is "en" or "fr-CA" ? new(first) : null);
    }
}
