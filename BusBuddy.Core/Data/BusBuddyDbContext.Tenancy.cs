using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusBuddy.Core.Data;

public partial class BusBuddyDbContext
{
    private bool TenantFilterBypass => _tenantContext?.BypassTenantFilter == true;

    private Guid? FilterTenantId => _tenantContext?.TenantId;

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
        HasTenantRowFilter<Models.Student>(modelBuilder);
        HasTenantRowFilter<Models.Bus>(modelBuilder);
        HasTenantRowFilter<Models.ActivityLog>(modelBuilder);
        HasTenantRowFilter<Models.Driver>(modelBuilder);
        HasTenantRowFilter<Models.Route>(modelBuilder);
        HasTenantRowFilter<Models.Fuel>(modelBuilder);
        HasTenantRowFilter<Models.Maintenance>(modelBuilder);
        HasTenantRowFilter<Models.DutyEvent>(modelBuilder);
        HasTenantRowFilter<Models.StudentDeletionLog>(modelBuilder);
        HasTenantRowFilter<Models.Family>(modelBuilder);
        HasTenantRowFilter<Models.Guardian>(modelBuilder);
        HasTenantRowFilter<Models.Schedule>(modelBuilder);
        HasTenantRowFilter<Models.Trips.TripEvent>(modelBuilder);
        HasTenantRowFilter<Models.RouteStop>(modelBuilder);
        HasTenantRowFilter<Models.RouteRiderException>(modelBuilder);
        HasTenantRowFilter<Models.SchoolCalendar>(modelBuilder);
        HasTenantRowFilter<Models.Destination>(modelBuilder);
        HasTenantRowFilter<Models.PickupStop>(modelBuilder);
        HasTenantRowFilter<Models.StudentSchoolTransfer>(modelBuilder);
        HasTenantRowFilter<Models.DriverTrainingRecord>(modelBuilder);
        HasTenantRowFilter<Models.RouteAssignment>(modelBuilder);
        HasTenantRowFilter<Models.AIInsight>(modelBuilder);
    }

    /// <summary>Inline expression so EF can translate tenant filters to SQL (no custom method calls).</summary>
    private void HasTenantRowFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantOwned
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e =>
            _tenantContext == null
            || TenantFilterBypass
            || (FilterTenantId != null && e.TenantId == FilterTenantId));
    }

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