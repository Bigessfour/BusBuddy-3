using BusBuddy.Core.Data;
using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using BusBuddy.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BusBuddy.Web.Tests;

public sealed class InviteFlowTests
{
    [Test]
    public async Task AcceptInvite_creates_user_and_membership()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<BusBuddyDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        BusBuddyDbContext.SkipGlobalSeedData = true;

        BusBuddyDbContext Factory() =>
            new(options, LegacyTenantContext.Instance);

        var services = new ServiceCollection();
        services.AddSingleton<Func<BusBuddyDbContext>>(Factory);
        services.AddDbContext<BusBuddyDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddDataProtection();
        services
            .AddIdentityCore<ApplicationUser>(options => options.Password.RequireDigit = false)
            .AddEntityFrameworkStores<BusBuddyDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        services.AddScoped<InviteService>();

        await using var sp = services.BuildServiceProvider();
        await using (var seed = Factory())
        {
            seed.Tenants.Add(new Tenant { Id = TenantIds.LamarRe2, Slug = "lamar-re2", Name = "Lamar" });
            await seed.SaveChangesAsync();
        }

        var invites = sp.GetRequiredService<InviteService>();
        var invite = await invites.CreateInviteAsync(
            "clerk@example.com",
            TenantIds.LamarRe2,
            TenantRole.TransportationClerk,
            createdByUserId: "admin");

        var accepted = await invites.AcceptInviteAsync(invite.Token, "Str0ngPass!");
        accepted.Should().NotBeNull();

        await using var verify = Factory();
        verify.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        var membership = await verify.TenantMemberships.SingleAsync();
        membership.TenantId.Should().Be(TenantIds.LamarRe2);
        membership.Role.Should().Be(TenantRole.TransportationClerk);
    }
}