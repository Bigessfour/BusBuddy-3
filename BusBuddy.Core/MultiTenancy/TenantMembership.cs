using BusBuddy.Core.Identity;
using System.ComponentModel.DataAnnotations;

namespace BusBuddy.Core.MultiTenancy;

public class TenantMembership
{
    public Guid Id { get; set; }

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }

    public Guid TenantId { get; set; }

    public Tenant? Tenant { get; set; }

    public TenantRole Role { get; set; }
}