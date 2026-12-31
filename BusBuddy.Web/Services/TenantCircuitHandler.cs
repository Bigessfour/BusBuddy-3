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

        var slug = TenantBindingService.ResolveBlazorCircuitSlug(http.Request);
        if (!string.IsNullOrWhiteSpace(slug))
        {
            await tenantBinding.TryBindAuthenticatedMemberAsync(slug, cancellationToken);
        }
    }
}