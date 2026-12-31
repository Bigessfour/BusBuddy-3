namespace BusBuddy.Core.MultiTenancy;

/// <summary>Tenant-scoped authorization roles (not global ASP.NET Identity roles).</summary>
public enum TenantRole
{
    PlatformAdmin = 0,
    DistrictAdmin = 1,
    TransportationClerk = 2,
    FleetMaintenance = 3,
    Driver = 4,
    ReadOnly = 5,
}