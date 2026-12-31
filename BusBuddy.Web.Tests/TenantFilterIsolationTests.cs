using BusBuddy.Core.Data;
using BusBuddy.Core.Models;
using BusBuddy.Core.MultiTenancy;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BusBuddy.Web.Tests;

public sealed class TenantFilterIsolationTests
{
    [Test]
    public async Task Students_are_isolated_by_resolved_tenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var databaseName = Guid.NewGuid().ToString();

        await using (var seed = CreateContext(databaseName, LegacyTenantContext.Instance))
        {
            seed.Students.Add(new Student { StudentName = "Synthetic A", TenantId = tenantA, StudentNumber = "A1" });
            seed.Students.Add(new Student { StudentName = "Synthetic B", TenantId = tenantB, StudentNumber = "B1" });
            await seed.SaveChangesAsync();
        }

        await using var tenantAContext = CreateContext(databaseName, new FixedTenantContext(tenantA));
        var names = await tenantAContext.Students.Select(s => s.StudentNumber).ToListAsync();
        names.Should().Equal("A1");

        await using var tenantBContext = CreateContext(databaseName, new FixedTenantContext(tenantB));
        var bNames = await tenantBContext.Students.Select(s => s.StudentNumber).ToListAsync();
        bNames.Should().Equal("B1");
    }

    private static BusBuddyDbContext CreateContext(string dbName, ITenantContext tenant)
    {
        var options = new DbContextOptionsBuilder<BusBuddyDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        BusBuddyDbContext.SkipGlobalSeedData = true;
        return new BusBuddyDbContext(options, tenant);
    }

    private sealed class FixedTenantContext(Guid tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;

        public bool BypassTenantFilter => false;
    }
}