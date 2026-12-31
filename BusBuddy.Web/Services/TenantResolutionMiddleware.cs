using BusBuddy.Core.Data;
using BusBuddy.Core.Utilities;
using BusBuddy.Core.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BusBuddy.Web.Services;

/// <summary>Resolves <c>/t/{slug}/</c> into <see cref="ScopedTenantContext"/>.</summary>
public sealed class TenantResolutionMiddleware(
    RequestDelegate next,
    BusBuddyConnectionString connectionString)
{
    public async Task InvokeAsync(HttpContext http, ScopedTenantContext tenantContext)
    {
        var path = http.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/t/", StringComparison.OrdinalIgnoreCase))
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length >= 2)
            {
                var slug = segments[1];
                http.Items[TenantResolutionHttpItems.SlugKey] = slug;

                try
                {
                    var optionsBuilder = new DbContextOptionsBuilder<BusBuddyDbContext>();
                    optionsBuilder.UseBusBuddyPostgres(connectionString.Value);
                    await using var db = new BusBuddyDbContext(optionsBuilder.Options, LegacyTenantContext.Instance);
                    db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
                    var tenant = await db.Tenants.AsNoTracking()
                        .FirstOrDefaultAsync(t => t.Slug == slug, http.RequestAborted);
                    if (tenant is not null && string.Equals(tenant.Status, "Active", StringComparison.OrdinalIgnoreCase))
                    {
                        tenantContext.SetTenant(tenant.Id);
                        http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.Resolved;
                    }
                    else
                    {
                        http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.Unavailable;
                    }
                }
                catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
                {
                    http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
                }
                catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedColumn)
                {
                    http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
                }
                catch (PostgresException)
                {
                    http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
                }
                catch (NpgsqlException)
                {
                    http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
                }
                catch (Exception)
                {
                    http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
                }
            }
        }

        await next(http);
    }
}