using System.Security.Claims;

namespace BusBuddy.Core.Authentication;

/// <summary>
/// OIDC-ready authentication surface. Local Identity is the first implementation; Cognito maps the same claims later.
/// </summary>
public interface IBusBuddyAuthentication
{
    Task<ClaimsPrincipal?> GetCurrentUserAsync(CancellationToken cancellationToken = default);

    Task SignOutAsync(CancellationToken cancellationToken = default);
}