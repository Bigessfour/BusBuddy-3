using System.Security.Claims;
using BusBuddy.Core.Data;
using BusBuddy.Core.Models;
using BusBuddy.Core.MultiTenancy;
using BusBuddy.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace BusBuddy.Web.Tests;

public sealed class TenantBindingServiceTests
{
    [Test]
    public async Task Mismatched_bound_slug_rebinds_when_user_is_member()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        const string userId = "test-user";
        var dbName = Guid.NewGuid().ToString();

        await using (var seed = CreateContext(dbName))
        {
            seed.Tenants.AddRange(
                ActiveTenant(tenantA, "district-a"),
                ActiveTenant(tenantB, "district-b"));
            seed.TenantMemberships.AddRange(
                Membership(userId, tenantA),
                Membership(userId, tenantB));
            await seed.SaveChangesAsync();
        }

        var tenantContext = new ScopedTenantContext();
        var auth = new TestAuthenticationStateProvider(userId);
        var service = CreateService(dbName, tenantContext, auth);

        (await service.TryBindAuthenticatedMemberAsync("district-a")).Should().BeTrue();
        tenantContext.TenantId.Should().Be(tenantA);

        (await service.TryBindAuthenticatedMemberAsync("district-b")).Should().BeTrue();
        tenantContext.TenantId.Should().Be(tenantB);
    }

    [Test]
    public async Task Mismatched_bound_slug_fails_closed_when_not_member()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        const string userId = "test-user";
        var dbName = Guid.NewGuid().ToString();

        await using (var seed = CreateContext(dbName))
        {
            seed.Tenants.AddRange(
                ActiveTenant(tenantA, "district-a"),
                ActiveTenant(tenantB, "district-b"));
            seed.TenantMemberships.Add(Membership(userId, tenantA));
            await seed.SaveChangesAsync();
        }

        var tenantContext = new ScopedTenantContext();
        var auth = new TestAuthenticationStateProvider(userId);
        var service = CreateService(dbName, tenantContext, auth);

        (await service.TryBindAuthenticatedMemberAsync("district-a")).Should().BeTrue();

        (await service.TryBindAuthenticatedMemberAsync("district-b")).Should().BeFalse();
        tenantContext.TenantId.Should().BeNull("fail closed clears tenant after mismatched slug without membership");
    }

    [Test]
    public void ResolveBlazorCircuitSlug_prefers_referer_over_cookie()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Referer = "https://app.example/t/district-b/students";
        http.Request.Headers.Cookie = $"{TenantBindingService.ActiveTenantSlugCookie}=district-a";

        TenantBindingService.ResolveBlazorCircuitSlug(http.Request).Should().Be("district-b");
    }

    [Test]
    public async Task Concurrent_binds_serialize_and_keep_latest_slug()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        const string userId = "test-user";
        var dbName = Guid.NewGuid().ToString();

        await using (var seed = CreateContext(dbName))
        {
            seed.Tenants.AddRange(
                ActiveTenant(tenantA, "district-a"),
                ActiveTenant(tenantB, "district-b"));
            seed.TenantMemberships.AddRange(
                Membership(userId, tenantA),
                Membership(userId, tenantB));
            await seed.SaveChangesAsync();
        }

        var tenantContext = new ScopedTenantContext();
        var auth = new TestAuthenticationStateProvider(userId);
        var service = CreateService(dbName, tenantContext, auth);

        var first = service.TryBindAuthenticatedMemberAsync("district-a");
        var second = service.TryBindAuthenticatedMemberAsync("district-b");
        (await first).Should().BeTrue();
        (await second).Should().BeTrue();
        tenantContext.TenantId.Should().Be(tenantB);
    }

    [Test]
    public async Task Two_tenant_member_queries_only_bound_tenant_rows()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        const string userId = "test-user";
        var dbName = Guid.NewGuid().ToString();

        await using (var seed = CreateContext(dbName))
        {
            seed.Tenants.AddRange(
                ActiveTenant(tenantA, "district-a"),
                ActiveTenant(tenantB, "district-b"));
            seed.TenantMemberships.AddRange(
                Membership(userId, tenantA),
                Membership(userId, tenantB));
            seed.Students.Add(new Student { TenantId = tenantA, StudentName = "A", StudentNumber = "A-1" });
            seed.Students.Add(new Student { TenantId = tenantB, StudentName = "B", StudentNumber = "B-1" });
            await seed.SaveChangesAsync();
        }

        var tenantContext = new ScopedTenantContext();
        var auth = new TestAuthenticationStateProvider(userId);
        var service = CreateService(dbName, tenantContext, auth);

        (await service.TryBindAuthenticatedMemberAsync("district-a")).Should().BeTrue();
        await using (var scopedDb = CreateContext(dbName, tenantContext))
        {
            var numbers = await scopedDb.Students.Select(s => s.StudentNumber).ToListAsync();
            numbers.Should().Equal("A-1");
        }

        (await service.TryBindAuthenticatedMemberAsync("district-b")).Should().BeTrue();
        await using (var scopedDb = CreateContext(dbName, tenantContext))
        {
            var numbers = await scopedDb.Students.Select(s => s.StudentNumber).ToListAsync();
            numbers.Should().Equal("B-1");
        }
    }

    private static TenantBindingService CreateService(
        string dbName,
        ScopedTenantContext tenantContext,
        TestAuthenticationStateProvider auth) =>
        new(
            tenantContext,
            () => CreateContext(dbName, tenantContext),
            new HttpContextAccessor(),
            auth);

    private static BusBuddyDbContext CreateContext(string dbName, ITenantContext? tenant = null)
    {
        BusBuddyDbContext.SkipGlobalSeedData = true;
        var options = new DbContextOptionsBuilder<BusBuddyDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new BusBuddyDbContext(options, tenant ?? LegacyTenantContext.Instance);
    }

    private static Tenant ActiveTenant(Guid id, string slug) => new()
    {
        Id = id,
        Slug = slug,
        Name = slug,
        Status = "Active",
    };

    private static TenantMembership Membership(string userId, Guid tenantId) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        TenantId = tenantId,
        Role = TenantRole.DistrictAdmin,
    };

    private sealed class TestAuthenticationStateProvider(string userId) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, userId)],
                authenticationType: "test");
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
        }
    }
}