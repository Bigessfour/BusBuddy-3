using Microsoft.AspNetCore.Components.Server.Circuits;

namespace BusBuddy.Web.Services;

/// <summary>
/// Binds <see cref="ScopedTenantContext"/> when the Blazor circuit connects (circuit-scoped DI).
/// </summary>
public sealed class TenantCircuitHandler(
    IHttpContextAccessor httpContextAccessor,
    TenantBindingService tenantBinding) : CircuitHandler
{
    public override async Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        if (http is null)
        {
            return;
        }

        var slug = TenantBindingService.ReadSlugCookie(http.Request)
            ?? TenantBindingService.ReadSlugFromReferer(http.Request);

        if (string.IsNullOrWhiteSpace(slug))
        {
            var path = http.Request.Path.Value ?? string.Empty;
            if (TenantPathParser.TryGetSlugFromPath(path.AsSpan(), out var pathSlug))
            {
                slug = pathSlug;
            }
        }

        if (!string.IsNullOrWhiteSpace(slug))
        {
            await tenantBinding.TryBindAuthenticatedMemberAsync(slug, cancellationToken);
        }
    }
}