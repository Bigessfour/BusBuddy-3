using BusBuddy.Core.Data;
using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using BusBuddy.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BusBuddy.Web.Tests;

public sealed class BootstrapAdminTests
{
    [Test]
    public async Task TrySeed_creates_district_admin_when_tenant_has_no_members()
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
            .AddIdentityCore<ApplicationUser>(opt => opt.Password.RequireDigit = false)
            .AddEntityFrameworkStores<BusBuddyDbContext>()
            .AddDefaultTokenProviders();

        await using var sp = services.BuildServiceProvider();
        await using (var seed = Factory())
        {
            seed.Tenants.Add(new Tenant { Id = TenantIds.LamarRe2, Slug = "lamar-re2", Name = "Lamar", Status = "Active" });
            await seed.SaveChangesAsync();
        }

        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var result = await BootstrapAdminSeeder.TrySeedAsync(
            Factory,
            userManager,
            "admin@example.com",
            "Str0ngPass!",
            "lamar-re2");

        result.Should().Be(BootstrapAdminResult.Created);

        await using var verify = Factory();
        verify.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        var membership = await verify.TenantMemberships.SingleAsync();
        membership.Role.Should().Be(TenantRole.DistrictAdmin);
    }

    [Test]
    public async Task TrySeed_skips_when_tenant_already_has_members()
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
            .AddEntityFrameworkStores<BusBuddyDbContext>()
            .AddDefaultTokenProviders();

        await using var sp = services.BuildServiceProvider();
        await using (var seed = Factory())
        {
            seed.Tenants.Add(new Tenant { Id = TenantIds.LamarRe2, Slug = "lamar-re2", Name = "Lamar", Status = "Active" });
            seed.TenantMemberships.Add(new TenantMembership
            {
                Id = Guid.NewGuid(),
                TenantId = TenantIds.LamarRe2,
                UserId = "existing",
                Role = TenantRole.TransportationClerk,
            });
            await seed.SaveChangesAsync();
        }

        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var result = await BootstrapAdminSeeder.TrySeedAsync(
            Factory,
            userManager,
            "admin@example.com",
            "Str0ngPass!",
            "lamar-re2");

        result.Should().Be(BootstrapAdminResult.SkippedTenantHasMembers);
    }

    [Test]
    public async Task TrySeed_repairs_orphan_user_without_membership()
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
            .AddIdentityCore<ApplicationUser>(opt => opt.Password.RequireDigit = false)
            .AddEntityFrameworkStores<BusBuddyDbContext>()
            .AddDefaultTokenProviders();

        await using var sp = services.BuildServiceProvider();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        await using (var seed = Factory())
        {
            seed.Tenants.Add(new Tenant { Id = TenantIds.LamarRe2, Slug = "lamar-re2", Name = "Lamar", Status = "Active" });
            await seed.SaveChangesAsync();
        }

        var orphan = new ApplicationUser { UserName = "admin@example.com", Email = "admin@example.com", EmailConfirmed = true };
        await userManager.CreateAsync(orphan, "Str0ngPass!");

        var result = await BootstrapAdminSeeder.TrySeedAsync(
            Factory,
            userManager,
            "admin@example.com",
            "Str0ngPass!",
            "lamar-re2");

        result.Should().Be(BootstrapAdminResult.MembershipRepaired);

        await using var verify = Factory();
        var membership = await verify.TenantMemberships.SingleAsync();
        membership.UserId.Should().Be(orphan.Id);
        membership.Role.Should().Be(TenantRole.DistrictAdmin);
    }
}