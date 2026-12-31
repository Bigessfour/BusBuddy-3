using BusBuddy.Core.Authentication;
using BusBuddy.Core.Data;
using BusBuddy.Core.Utilities;
using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using BusBuddy.Web.Components;
using BusBuddy.Web.Endpoints;
using BusBuddy.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Serilog;
using Syncfusion.Blazor;
using Syncfusion.Licensing;

var builder = WebApplication.CreateBuilder(args);

var syncfusionLicense = builder.Configuration["SYNCFUSION_BUS_BUDDY"]
    ?? Environment.GetEnvironmentVariable("SYNCFUSION_BUS_BUDDY");
if (string.IsNullOrWhiteSpace(syncfusionLicense))
{
    throw new InvalidOperationException("SYNCFUSION_BUS_BUDDY is required.");
}

SyncfusionLicenseProvider.RegisterLicense(syncfusionLicense);

builder.Host.UseSerilog((ctx, cfg) =>
{
    cfg.ReadFrom.Configuration(ctx.Configuration)
        .Filter.With<StudentNameLogFilter>()
        .Enrich.FromLogContext();
    if (!ctx.Configuration.GetSection("Serilog:WriteTo").Exists())
    {
        cfg.WriteTo.Console();
    }
});

var dataProtectionKeysPath = Environment.GetEnvironmentVariable("BUSBUDDY_DATA_PROTECTION_KEYS_PATH")
    ?? builder.Configuration["BusBuddy:DataProtectionKeysPath"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".aspnet", "DataProtection-Keys");
try
{
    Directory.CreateDirectory(dataProtectionKeysPath);
}
catch (UnauthorizedAccessException) when (dataProtectionKeysPath == "/keys")
{
    throw new InvalidOperationException(
        "Cannot create /keys for Data Protection. Set BUSBUDDY_DATA_PROTECTION_KEYS_PATH or mount a writable volume.");
}
// Keys are persisted unencrypted at rest; add IDataProtectionBuilder.ProtectKeysWith* in production.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath))
    .SetApplicationName("BusBuddy.Web");

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ScopedTenantContext>();
builder.Services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<ScopedTenantContext>());
builder.Services.AddScoped<TenantBindingService>();
builder.Services.AddScoped<IBusBuddyAuthentication, IdentityBusBuddyAuthentication>();
builder.Services.AddScoped<InviteService>();
builder.Services.AddScoped<TenantAuthorizationService>();
builder.Services.AddHostedService<BootstrapAdminHostedService>();

builder.Services.Configure<IdentityOptions>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
});

var connectionString = builder.Configuration.GetConnectionString("BusBuddy")
    ?? Environment.GetEnvironmentVariable("BUSBUDDY_CONNECTION")
    ?? throw new InvalidOperationException("Database connection string BusBuddy or BUSBUDDY_CONNECTION is required.");

builder.Services.AddSingleton(new BusBuddyConnectionString(connectionString));

builder.Services.AddScoped<Func<BusBuddyDbContext>>(sp => () =>
{
    var cs = sp.GetRequiredService<BusBuddyConnectionString>();
    var optionsBuilder = new DbContextOptionsBuilder<BusBuddyDbContext>();
    optionsBuilder.UseBusBuddyPostgres(cs.Value);
    return new BusBuddyDbContext(optionsBuilder.Options, LegacyTenantContext.Instance);
});

builder.Services.AddScoped<BusBuddyDbContext>(sp =>
{
    var tenant = sp.GetRequiredService<ScopedTenantContext>();
    var cs = sp.GetRequiredService<BusBuddyConnectionString>();
    var optionsBuilder = new DbContextOptionsBuilder<BusBuddyDbContext>();
    optionsBuilder.UseBusBuddyPostgres(cs.Value);
    return new BusBuddyDbContext(optionsBuilder.Options, tenant);
});

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options => { })
    .AddEntityFrameworkStores<BusBuddyDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/signin";
    options.AccessDeniedPath = "/account/access-denied";
});

builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, ServerAuthenticationStateProvider>();

builder.Services.AddSingleton<IChatClient, DisabledChatClient>();
builder.Services.AddSyncfusionBlazor();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddAntiforgery();

var app = builder.Build();

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode}";
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseForwardedHeaders();

var useHttpsRedirection = builder.Configuration.GetValue("BusBuddy:UseHttpsRedirection", true);
if (useHttpsRedirection)
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseMiddleware<TenantRouteGuardMiddleware>();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAccountEndpoints();

if (app.Configuration.GetValue("BusBuddy:ExposeTestEndpoints", false))
{
    app.MapGet("/test/tenant-students-sample", async (
        TenantBindingService tenantBinding,
        BusBuddyDbContext db,
        HttpContext http) =>
    {
        if (http.User.Identity?.IsAuthenticated != true)
        {
            return Results.Unauthorized();
        }

        var slug = TenantBindingService.ReadSlugCookie(http.Request)
            ?? TenantBindingService.ReadSlugFromReferer(http.Request);
        if (string.IsNullOrWhiteSpace(slug)
            || !await tenantBinding.TryBindAuthenticatedMemberAsync(slug, http.RequestAborted))
        {
            return Results.Ok(Array.Empty<string>());
        }

        var numbers = await db.Students.AsNoTracking()
            .OrderBy(s => s.StudentNumber)
            .Take(5)
            .Select(s => s.StudentNumber ?? string.Empty)
            .ToListAsync(http.RequestAborted);
        return Results.Ok(numbers);
    });
}

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;