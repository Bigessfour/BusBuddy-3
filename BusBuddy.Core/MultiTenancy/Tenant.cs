using System.ComponentModel.DataAnnotations;

namespace BusBuddy.Core.MultiTenancy;

public class Tenant
{
    public Guid Id { get; set; }

    [Required, MaxLength(64)]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(32)]
    public string Status { get; set; } = "Active";

    [MaxLength(64)]
    public string TimeZoneId { get; set; } = "America/Denver";

    public double MapCenterLatitude { get; set; } = 38.085;

    public double MapCenterLongitude { get; set; } = -102.621;

    public int MapZoom { get; set; } = 12;

    public ICollection<TenantMembership> Memberships { get; set; } = new List<TenantMembership>();
}