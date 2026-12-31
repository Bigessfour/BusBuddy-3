namespace BusBuddy.Core.MultiTenancy;

/// <summary>WPF and design-time: no tenant filter so existing desktop flows keep working.</summary>
public sealed class LegacyTenantContext : ITenantContext
{
    public static readonly LegacyTenantContext Instance = new();

    public Guid? TenantId => null;

    public bool BypassTenantFilter => true;

    private LegacyTenantContext() { }
}