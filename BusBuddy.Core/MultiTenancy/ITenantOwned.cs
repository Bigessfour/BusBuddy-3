namespace BusBuddy.Core.MultiTenancy;

/// <summary>Marker for district-owned rows that carry a <see cref="TenantId"/> column.</summary>
public interface ITenantOwned
{
    Guid TenantId { get; set; }
}