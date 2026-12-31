using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BusBuddy.Core.MultiTenancy;

namespace BusBuddy.Core.Models;

/// <summary>
/// Represents assignment of a vehicle to a route
/// </summary>
[Table("RouteAssignments")]
public class RouteAssignment : ITenantOwned
{
    /// <summary>District tenant scope (Blazor multi-tenancy).</summary>
    public Guid TenantId { get; set; }


    [Key]
    public int RouteAssignmentId { get; set; }

    [Required]
    public int RouteId { get; set; }
    [ForeignKey("RouteId")]
    public Route? Route { get; set; }

    [Required]
    public int VehicleId { get; set; }
    [ForeignKey("VehicleId")]
    public Bus? Vehicle { get; set; }

    [Required]
    public DateTime AssignmentDate { get; set; } = DateTime.Today;

    public int? GuardianId { get; set; }
    public Guardian? Guardian { get; set; }
}
