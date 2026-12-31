using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BusBuddy.Core.MultiTenancy;

namespace BusBuddy.Core.Models;

/// <summary>
/// Represents individual stops along a bus route
/// Extended model for detailed route management with GPS coordinates and timing
/// </summary>
[Table("RouteStops")]
public class RouteStop : ITenantOwned
{
    /// <summary>District tenant scope (Blazor multi-tenancy).</summary>
    public Guid TenantId { get; set; }


    [Key]
    public int RouteStopId { get; set; }

    [Required]
    [ForeignKey("Route")]
    [Display(Name = "Route")]
    public int RouteId { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Stop Name")]
    public string StopName { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Stop Address")]
    public string StopAddress { get; set; } = string.Empty;

    [Column(TypeName = "decimal(10,8)")]
    [Display(Name = "Latitude")]
    public decimal? Latitude { get; set; }

    [Column(TypeName = "decimal(11,8)")]
    [Display(Name = "Longitude")]
    public decimal? Longitude { get; set; }

    /// <summary>
    /// True when this stop has a validated coordinate (not missing, not 0,0, not the US centroid).
    /// Unvalidated locations cannot be published waypoints.
    /// </summary>
    [NotMapped]
    public bool HasValidatedCoordinates => IsValidatedCoordinate(Latitude, Longitude);

    public static bool IsValidatedCoordinate(decimal? latitude, decimal? longitude) =>
        LocationCoordinate.IsValidated(latitude, longitude);

    public static bool IsValidatedCoordinate(double latitude, double longitude) =>
        LocationCoordinate.IsValidated(latitude, longitude);

    [Required]
    [Display(Name = "Stop Order")]
    public int StopOrder { get; set; } // Order of stop in the route

    [Required]
    [Display(Name = "Scheduled Arrival")]
    public TimeSpan ScheduledArrival { get; set; }

    [Required]
    [Display(Name = "Scheduled Departure")]
    public TimeSpan ScheduledDeparture { get; set; }

    /// <summary>Clerk-facing arrival. Empty clocks are an em dash, never midnight or UTC <see cref="EstimatedArrivalTime"/>.</summary>
    [NotMapped]
    public string PublishedArrivalText => FormatPublishedClock(ScheduledArrival);

    /// <summary>Clerk-facing departure. Same rules as <see cref="PublishedArrivalText"/>.</summary>
    [NotMapped]
    public string PublishedDepartureText => FormatPublishedClock(ScheduledDeparture);

    internal static string FormatPublishedClock(TimeSpan value) =>
        value == default
            ? "—"
            : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{(int)value.TotalHours:00}:{value.Minutes:00}");

    /// <summary>
    /// General scheduled time for the stop (typically the arrival time)
    /// Used by route duration calculations and stop reordering
    /// </summary>
    [Display(Name = "Scheduled Time")]
    public TimeSpan ScheduledTime => ScheduledArrival;

    [Range(0, 60)]
    [Display(Name = "Stop Duration (minutes)")]
    public int StopDuration { get; set; } // in minutes

    [StringLength(20)]
    [Display(Name = "Status")]
    public string Status { get; set; } = "Active"; // Active, Inactive, Temporary

    [StringLength(500)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    [Display(Name = "Created Date")]
    public DateTime CreatedDate { get; set; } // Remove dynamic default

    [Display(Name = "Updated Date")]
    public DateTime? UpdatedDate { get; set; }

    /// <summary>
    /// Estimated Arrival Time
    /// </summary>
    public DateTime EstimatedArrivalTime { get; set; }

    /// <summary>
    /// Estimated Departure Time
    /// </summary>
    public DateTime EstimatedDepartureTime { get; set; }

    // Navigation properties
    public virtual Route? Route { get; set; }
}
