using Microsoft.AspNetCore.Identity;

namespace BusBuddy.Core.Identity;

public class ApplicationUser : IdentityUser
{
    [PersonalData]
    public string? DisplayName { get; set; }

    public DateTimeOffset? InviteAcceptedAt { get; set; }
}