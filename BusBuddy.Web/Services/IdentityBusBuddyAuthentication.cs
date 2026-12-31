using BusBuddy.Core.Authentication;
using BusBuddy.Core.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace BusBuddy.Web.Services;

public sealed class IdentityBusBuddyAuthentication(IHttpContextAccessor httpContextAccessor) : IBusBuddyAuthentication
{
    public Task<ClaimsPrincipal?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var user = httpContextAccessor.HttpContext?.User;
        return Task.FromResult(user?.Identity?.IsAuthenticated == true ? user : null);
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        var http = httpContextAccessor.HttpContext;
        if (http is null)
        {
            return;
        }

        await http.SignOutAsync();
    }
}