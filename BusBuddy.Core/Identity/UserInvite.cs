using BusBuddy.Core.MultiTenancy;
using System.ComponentModel.DataAnnotations;

namespace BusBuddy.Core.Identity;

/// <summary>Invite-only account creation; no open registration.</summary>
public class UserInvite
{
    public Guid Id { get; set; }

    [Required, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    public Guid TenantId { get; set; }

    public Tenant? Tenant { get; set; }

    public TenantRole Role { get; set; }

    [Required, MaxLength(128)]
    public string Token { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? AcceptedAt { get; set; }

    [MaxLength(450)]
    public string? CreatedByUserId { get; set; }
}