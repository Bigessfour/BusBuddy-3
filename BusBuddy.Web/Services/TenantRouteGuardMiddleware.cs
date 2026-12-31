namespace BusBuddy.Web.Services;

/// <summary>Redirects unresolved <c>/t/{slug}</c> requests before tenant-scoped pages hit the database.</summary>
public sealed class TenantRouteGuardMiddleware(RequestDelegate next)
{
  public async Task InvokeAsync(HttpContext http, ScopedTenantContext tenantContext)
  {
    var path = http.Request.Path.Value ?? string.Empty;
    if (path.StartsWith("/t/", StringComparison.OrdinalIgnoreCase) && tenantContext.TenantId is null)
    {
      var status = TenantResolutionStatus.Unavailable;
      if (http.Items.TryGetValue(TenantResolutionHttpItems.StatusKey, out var raw)
          && raw is TenantResolutionStatus typed)
      {
        status = typed;
      }

      var slug = http.Items.TryGetValue(TenantResolutionHttpItems.SlugKey, out var slugRaw)
        ? slugRaw as string
        : null;

      var query = string.IsNullOrWhiteSpace(slug)
        ? string.Empty
        : $"?slug={Uri.EscapeDataString(slug)}";

      var target = status == TenantResolutionStatus.DatabaseNotReady
        ? "/tenant-setup-required"
        : "/tenant-not-found";

      http.Response.Redirect(target + query);
      return;
    }

    await next(http);
  }
}