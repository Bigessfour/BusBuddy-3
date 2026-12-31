using BusBuddy.Core.Identity;
using BusBuddy.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BusBuddy.Web.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this WebApplication app)
    {
        app.MapPost("/account/signin", SignInAsync);
        app.MapPost("/account/signout", SignOutAsync);
        app.MapPost("/account/accept-invite", AcceptInviteAsync);
    }

    private static async Task<IResult> SignInAsync(
        HttpContext http,
        IAntiforgery antiforgery,
        SignInManager<ApplicationUser> signInManager,
        [FromForm] string email,
        [FromForm] string password,
        [FromForm] string? returnUrl)
    {
        await antiforgery.ValidateRequestAsync(http);

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return Results.Redirect("/account/signin?error=invalid");
        }

        var result = await signInManager.PasswordSignInAsync(
            email.Trim(),
            password,
            isPersistent: true,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var target = IsLocalUrl(returnUrl) ? returnUrl! : "/t/lamar-re2/dashboard";
            return Results.Redirect(target);
        }

        var query = result.IsLockedOut ? "locked" : "invalid";
        var back = string.IsNullOrWhiteSpace(returnUrl)
            ? $"/account/signin?error={query}"
            : $"/account/signin?error={query}&returnUrl={Uri.EscapeDataString(returnUrl)}";
        return Results.Redirect(back);
    }

    private static async Task<IResult> SignOutAsync(
        HttpContext http,
        IAntiforgery antiforgery,
        SignInManager<ApplicationUser> signInManager)
    {
        await antiforgery.ValidateRequestAsync(http);
        await signInManager.SignOutAsync();
        return Results.Redirect("/account/signin");
    }

    private static async Task<IResult> AcceptInviteAsync(
        HttpContext http,
        IAntiforgery antiforgery,
        InviteService invites,
        SignInManager<ApplicationUser> signInManager,
        [FromForm] string token,
        [FromForm] string password,
        [FromForm] string? confirm)
    {
        await antiforgery.ValidateRequestAsync(http);

        if (string.IsNullOrWhiteSpace(token)
            || string.IsNullOrWhiteSpace(password)
            || password != confirm)
        {
            return Results.Redirect($"/account/accept-invite?token={Uri.EscapeDataString(token ?? string.Empty)}&error=invalid");
        }

        var accepted = await invites.AcceptInviteAsync(token, password);
        if (accepted is null)
        {
            return Results.Redirect($"/account/accept-invite?token={Uri.EscapeDataString(token)}&error=expired");
        }

        await signInManager.SignInAsync(accepted.Value.User, isPersistent: true);
        return Results.Redirect("/t/lamar-re2/dashboard");
    }

    private static bool IsLocalUrl(string? url) =>
        !string.IsNullOrWhiteSpace(url)
        && url.StartsWith('/')
        && !url.StartsWith("//", StringComparison.Ordinal);
}