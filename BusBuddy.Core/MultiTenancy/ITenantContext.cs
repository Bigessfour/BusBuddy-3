namespace BusBuddy.Core.MultiTenancy;

public interface ITenantContext
{
    /// <summary>Resolved tenant for the current request/circuit, if any.</summary>
    Guid? TenantId { get; }

    /// <summary>When true, global tenant query filters are not applied (legacy WPF / migrations).</summary>
    bool BypassTenantFilter { get; }
}