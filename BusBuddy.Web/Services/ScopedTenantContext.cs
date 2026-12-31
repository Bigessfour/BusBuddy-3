using BusBuddy.Core.MultiTenancy;

namespace BusBuddy.Web.Services;

/// <summary>Per-circuit tenant resolved from the signed-in user and route prefix.</summary>
public sealed class ScopedTenantContext : ITenantContext
{
    private Guid? _tenantId;
    private int _bindGeneration;

    public Guid? TenantId => _tenantId;

    /// <summary>Increments whenever <see cref="SetTenant"/> or <see cref="Clear"/> runs (bind supersession).</summary>
    public int BindGeneration => Volatile.Read(ref _bindGeneration);

    public bool BypassTenantFilter => false;

    public void SetTenant(Guid tenantId)
    {
        _tenantId = tenantId;
        Interlocked.Increment(ref _bindGeneration);
    }

    public void Clear()
    {
        _tenantId = null;
        Interlocked.Increment(ref _bindGeneration);
    }
}