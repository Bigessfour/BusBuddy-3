using BusBuddy.Core.Data;
using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using BusBuddy.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BusBuddy.Web.Tests;

public sealed class InviteListRevokeTests
{
    [Test]
    public async Task Revoke_removes_pending_invite()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<BusBuddyDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        BusBuddyDbContext.SkipGlobalSeedData = true;

        BusBuddyDbContext Factory() => new(options, LegacyTenantContext.Instance);

        var services = new ServiceCollection();
        services.AddSingleton<Func<BusBuddyDbContext>>(Factory);
        services.AddDbContext<BusBuddyDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddDataProtection();
        services
            .AddIdentityCore<ApplicationUser>()
            .AddEntityFrameworkStores<BusBuddyDbContext>();
        services.AddScoped<InviteService>();

        await using var sp = services.BuildServiceProvider();
        await using (var seed = Factory())
        {
            seed.Tenants.Add(new Tenant { Id = TenantIds.LamarRe2, Slug = "lamar-re2", Name = "Lamar" });
            await seed.SaveChangesAsync();
        }

        var invites = sp.GetRequiredService<InviteService>();
        var created = await invites.CreateInviteAsync(
            "clerk@example.com",
            TenantIds.LamarRe2,
            TenantRole.TransportationClerk,
            "admin");

        var list = await invites.ListInvitesForTenantAsync(TenantIds.LamarRe2);
        list.Should().ContainSingle(i => i.Id == created.Id);

        var revoked = await invites.RevokeInviteAsync(created.Id, TenantIds.LamarRe2);
        revoked.Should().BeTrue();

        list = await invites.ListInvitesForTenantAsync(TenantIds.LamarRe2);
        list.Should().BeEmpty();
    }
}