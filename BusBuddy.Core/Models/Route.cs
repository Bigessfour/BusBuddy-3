using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using BusBuddy.Core.MultiTenancy;

namespace BusBuddy.Core.Models;

/// <summary>
/// Published daily run (one session). Not a trip — never add IsTrip (or equivalent).
/// Core keys AM and PM as two rows when generated; leftover AM/PM vehicle columns
/// are default pairings, not a second session structure.
/// </summary>
[Table("Routes")]
public partial class Route : INotifyPropertyChanged, ITenantOwned
{
    private DateTime _date = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
    private string _routeName = string.Empty;
    private string? _description;
    private bool _isActive = true;
    private bool _isSpecialNeedsRoute;
    private string? _aideName;
    private int? _studentCount;
    private int? _stopCount;
    private string? _school;

    [Key]
    public int RouteId { get; set; }

    /// <summary>District tenant scope (Blazor multi-tenancy).</summary>
    public Guid TenantId { get; set; }

    [Required]
    [Display(Name = "Date")]
    public DateTime Date
    {
        get => _date;
        set
        {
            var newValue = NormalizeRouteDate(value);
            if (_date != newValue)
            {
                _date = newValue;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Calendar route date stored as UTC midnight for Postgres timestamptz.</summary>
    internal static DateTime NormalizeRouteDate(DateTime value)
    {
        if (value == default)
        {
            return DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        }

        // Keep the calendar face date. Converting Local to UTC here shifted the day backwards
        // for any zone east of UTC, and a Syncfusion SfDatePicker hands back Kind=Local.
        var calendarDate = value.Date;

        var maxDate = DateTime.UtcNow.Date.AddYears(1);
        if (calendarDate > maxDate)
        {
            calendarDate = DateTime.UtcNow.Date;
        }

        return DateTime.SpecifyKind(calendarDate, DateTimeKind.Utc);
    }

    [Required]
    [StringLength(50)]
    [Display(Name = "Route Name")]
    public string RouteName
    {
        get => _routeName;
        set
        {
            var newValue = string.IsNullOrWhiteSpace(value) ? $"Route-{RouteId}" : value.Trim();
            if (_routeName != newValue)
            {
                _routeName = newValue;
                OnPropertyChanged();
            }
        }
    }

    [StringLength(500)]
    [Display(Name = "Description")]
    public string? Description
    {
        get => _description;
        set
        {
            if (_description != value)
            {
                _description = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
                OnPropertyChanged();
            }
        }
    }

    [Display(Name = "Is Active")]
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive != value)
            {
                _isActive = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>When true, only students flagged for special-needs transport should be assigned here.</summary>
    [Display(Name = "Special Needs Route")]
    public bool IsSpecialNeedsRoute
    {
        get => _isSpecialNeedsRoute;
        set
        {
            if (_isSpecialNeedsRoute != value)
            {
                _isSpecialNeedsRoute = value;
                OnPropertyChanged();
                if (value)
                {
                    Session = RouteSession.SpecialNeeds;
                }
                else
                {
                    AideName = null;
                }
            }
        }
    }

    /// <summary>
    /// Aide / assistant name for a special-needs run (#118). Not a CDL driver record.
    /// Clerk-entered only; Generate Routes does not invent an aide.
    /// </summary>
    [StringLength(100)]
    [Display(Name = "Aide Name")]
    public string? AideName
    {
        get => _aideName;
        set
        {
            var next = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (_aideName != next)
            {
                _aideName = next;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Explicit session for this row: AM, PM, Transfer, or SpecialNeeds.
    /// Generated fleets already persist two rows (name and name-PM).
    /// </summary>
    [Required]
    [StringLength(20)]
    [Display(Name = "Session")]
    public string Session { get; set; } = RouteSession.AM;

    // AM Route Information
    [ForeignKey("AMVehicle")]
    [Display(Name = "AM Vehicle")]
    public int? AMVehicleId { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "AM Begin Miles")]
    public decimal? AMBeginMiles { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "AM End Miles")]
    public decimal? AMEndMiles { get; set; }

    [Range(0, 100)]
    [Display(Name = "AM Riders")]
    public int? AMRiders { get; set; }

    [ForeignKey("AMDriver")]
    [Display(Name = "AM Driver")]
    public int? AMDriverId { get; set; }

    // PM Route Information
    [ForeignKey("PMVehicle")]
    [Display(Name = "PM Vehicle")]
    public int? PMVehicleId { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "PM Begin Miles")]
    public decimal? PMBeginMiles { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "PM End Miles")]
    public decimal? PMEndMiles { get; set; }

    [Range(0, 100)]
    [Display(Name = "PM Riders")]
    public int? PMRiders { get; set; }

    [ForeignKey("PMDriver")]
    [Display(Name = "PM Driver")]
    public int? PMDriverId { get; set; }

    // Additional properties for route analysis and optimization
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Distance (Miles)")]
    public decimal? Distance { get; set; }

    [Display(Name = "Estimated Duration (Minutes)")]
    public int? EstimatedDuration { get; set; }

    [Display(Name = "Student Count")]
    public int? StudentCount
    {
        get => _studentCount;
        set
        {
            if (_studentCount != value)
            {
                _studentCount = value;
                OnPropertyChanged();
            }
        }
    }

    [Display(Name = "Stop Count")]
    public int? StopCount
    {
        get => _stopCount;
        set
        {
            if (_stopCount != value)
            {
                _stopCount = value;
                OnPropertyChanged();
            }
        }
    }

    [Display(Name = "AM Begin Time")]
    public TimeSpan? AMBeginTime { get; set; }

    [Display(Name = "PM Begin Time")]
    public TimeSpan? PMBeginTime { get; set; }

    [StringLength(100)]
    [Display(Name = "Driver Name")]
    public string? DriverName { get; set; }

    [StringLength(20)]
    [Display(Name = "Bus Number")]
    public string? BusNumber
    {
        get => _busNumber;
        set
        {
            if (_busNumber != value)
            {
                _busNumber = value;
                OnPropertyChanged();
            }
        }
    }

    private string? _busNumber;

    // Navigation properties
    public virtual Bus? AMVehicle { get; set; }
    public virtual Bus? PMVehicle { get; set; }
    public virtual Driver? AMDriver { get; set; }
    public virtual Driver? PMDriver { get; set; }
    public virtual ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();

    [StringLength(100)]
    [Display(Name = "School")]
    public string? School
    {
        get => _school;
        set
        {
            if (_school != value)
            {
                _school = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
                OnPropertyChanged();
            }
        }
    }

    [StringLength(200)]
    [Display(Name = "Route Description")]
    public string? RouteDescription { get; set; }

    [StringLength(200)]
    [Display(Name = "Boundaries")]
    public string? Boundaries { get; set; }

    [StringLength(300)]
    [Display(Name = "Path")]
    public string? Path { get; set; }

    // Geo JSON for waypoints polyline (encoded path + stop list; unbounded)
    [Display(Name = "Waypoints GeoJSON")]
    public string? WaypointsJson { get; set; }

    // INotifyPropertyChanged implementation

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
