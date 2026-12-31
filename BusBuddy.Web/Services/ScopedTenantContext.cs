using BusBuddy.Core.MultiTenancy;

namespace BusBuddy.Web.Services;

/// <summary>Per-circuit tenant resolved from the signed-in user and route prefix.</summary>
public sealed class ScopedTenantContext : ITenantContext
{
    private Guid? _tenantId;

    public Guid? TenantId => _tenantId;

    public bool BypassTenantFilter => false;

    public void SetTenant(Guid tenantId) => _tenantId = tenantId;

    public void Clear() => _tenantId = null;
}