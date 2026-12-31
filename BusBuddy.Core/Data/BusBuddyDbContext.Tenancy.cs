using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusBuddy.Core.Data;

public partial class BusBuddyDbContext
{
    private void ApplyTenantOwnedIndexes(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(ITenantOwned).IsAssignableFrom(t.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(ITenantOwned.TenantId)).IsRequired();
            modelBuilder.Entity(entityType.ClrType).HasIndex(nameof(ITenantOwned.TenantId));
        }
    }

    private void ApplyTenantOwnedQueryFilters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Models.Student>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Bus>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.ActivityLog>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Driver>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Route>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Fuel>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Maintenance>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.DutyEvent>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.StudentDeletionLog>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Family>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Guardian>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Schedule>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Trips.TripEvent>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.RouteStop>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.RouteRiderException>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.SchoolCalendar>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.Destination>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.PickupStop>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.StudentSchoolTransfer>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.DriverTrainingRecord>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.RouteAssignment>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
        modelBuilder.Entity<Models.AIInsight>().HasQueryFilter(e => TenantRowVisible(e.TenantId));
    }

    private bool TenantRowVisible(Guid tenantId) =>
        _tenantContext == null
        || _tenantContext.BypassTenantFilter
        || (_tenantContext.TenantId.HasValue && tenantId == _tenantContext.TenantId.Value);

    private void ApplyTenantIdOnInsert()
    {
        var tenantId = _tenantContext?.TenantId;
        if (tenantId is null || _tenantContext?.BypassTenantFilter == true)
        {
            return;
        }

        foreach (var entry in ChangeTracker.Entries<ITenantOwned>().Where(e => e.State == EntityState.Added))
        {
            if (entry.Entity.TenantId == Guid.Empty)
            {
                entry.Entity.TenantId = tenantId.Value;
            }
            else if (entry.Entity.TenantId != tenantId.Value)
            {
                throw new InvalidOperationException("Cross-tenant writes are not allowed.");
            }
        }
    }
}