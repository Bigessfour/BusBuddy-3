using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BusBuddy.Core.MultiTenancy;

namespace BusBuddy.Core.Models;

/// <summary>
/// Represents a school bus driver
/// Based on Drivers Table from BusBuddy Tables schema
/// Matches requirements: Driver Name, Driver Phone, Driver Email, Address, City, State, Zip, Drivers Licence Type, Training Complete
/// Enhanced for Syncfusion data binding with INotifyPropertyChanged support
/// </summary>
[Table("Drivers")]
public class Driver : INotifyPropertyChanged, ITenantOwned
{
    /// <summary>District tenant scope (Blazor multi-tenancy).</summary>
    public Guid TenantId { get; set; }


    private string _driverName = string.Empty;
    private string? _driverPhone;
    private string? _driverEmail;
    private string? _address;
    private string? _city;
    private string? _state;
    private string? _zip;
    private string _driversLicenceType = string.Empty;
    private bool _trainingComplete;
    private string _status = "Active";
    private decimal? _homeLatitude;
    private decimal? _homeLongitude;

    [Key]
    public int DriverId { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Driver Name")]
    public string DriverName
    {
        get => _driverName;
        set
        {
            var newValue = string.IsNullOrWhiteSpace(value) ? $"Driver-{DriverId}" : value.Trim();
            if (_driverName != newValue)
            {
                _driverName = newValue;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FullName));
            }
        }
    }

    [StringLength(20)]
    [Display(Name = "Driver Phone")]
    public string? DriverPhone
    {
        get => _driverPhone;
        set
        {
            if (_driverPhone != value)
            {
                _driverPhone = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Phone));
            }
        }
    }

    [StringLength(100)]
    [EmailAddress]
    [Display(Name = "Driver Email")]
    public string? DriverEmail
    {
        get => _driverEmail;
        set
        {
            if (_driverEmail != value)
            {
                _driverEmail = value;
                OnPropertyChanged();
            }
        }
    }

    [StringLength(200)]
    [Display(Name = "Address")]
    public string? Address
    {
        get => _address;
        set
        {
            if (_address != value)
            {
                _address = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FullAddress));
            }
        }
    }

    [StringLength(50)]
    [Display(Name = "City")]
    public string? City
    {
        get => _city;
        set
        {
            if (_city != value)
            {
                _city = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FullAddress));
            }
        }
    }

    [StringLength(2)]
    [Display(Name = "State")]
    public string? State
    {
        get => _state;
        set
        {
            if (_state != value)
            {
                _state = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FullAddress));
            }
        }
    }

    [StringLength(10)]
    [Display(Name = "Zip")]
    public string? Zip
    {
        get => _zip;
        set
        {
            if (_zip != value)
            {
                _zip = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FullAddress));
            }
        }
    }

    [Required]
    [StringLength(20)]
    [Display(Name = "Drivers Licence Type")]
    public string DriversLicenceType
    {
        get => _driversLicenceType;
        set
        {
            if (_driversLicenceType != value)
            {
                _driversLicenceType = value ?? string.Empty;
                OnPropertyChanged();
            }
        }
    }

    [Display(Name = "Training Complete?")]
    public bool TrainingComplete
    {
        get => _trainingComplete;
        set
        {
            if (_trainingComplete != value)
            {
                _trainingComplete = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(QualificationStatus));
            }
        }
    }

    [StringLength(20)]
    [Display(Name = "Status")]
    public string Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value ?? "Active";
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsAvailable));
                OnPropertyChanged(nameof(IsActive));
            }
        }
    }

    // Geo home location for route planning
    [Column(TypeName = "decimal(10,8)")]
    [Display(Name = "Home Latitude")]
    public decimal? HomeLatitude
    {
        get => _homeLatitude;
        set
        {
            if (_homeLatitude != value)
            {
                _homeLatitude = value;
                OnPropertyChanged();
            }
        }
    }

    [Column(TypeName = "decimal(11,8)")]
    [Display(Name = "Home Longitude")]
    public decimal? HomeLongitude
    {
        get => _homeLongitude;
        set
        {
            if (_homeLongitude != value)
            {
                _homeLongitude = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Compatibility property for Id access
    /// </summary>
    [NotMapped]
    public int Id => DriverId;

    /// <summary>
    /// Compatibility property for Name access
    /// </summary>
    [NotMapped]
    public string Name => DriverName;

    /// <summary>
    /// Indicates if the driver is active
    /// </summary>
    [NotMapped]
    public bool IsActive => Status == "Active";

    // Additional properties for enhanced functionality
    private string? _firstName;
    private string? _lastName;
    private string? _licenseNumber;
    private string? _licenseClass;

    [StringLength(50)]
    [Display(Name = "First Name")]
    public string? FirstName
    {
        get => _firstName;
        set
        {
            if (_firstName != value)
            {
                _firstName = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FullName));
            }
        }
    }

    [StringLength(50)]
    [Display(Name = "Last Name")]
    public string? LastName
    {
        get => _lastName;
        set
        {
            if (_lastName != value)
            {
                _lastName = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FullName));
            }
        }
    }

    [StringLength(20)]
    [Display(Name = "License Number")]
    public string? LicenseNumber
    {
        get => _licenseNumber;
        set
        {
            if (_licenseNumber != value)
            {
                _licenseNumber = value;
                OnPropertyChanged();
            }
        }
    }

    [StringLength(10)]
    [Display(Name = "License Class")]
    public string? LicenseClass
    {
        get => _licenseClass;
        set
        {
            if (_licenseClass != value)
            {
                _licenseClass = value;
                OnPropertyChanged();
            }
        }
    }

    [Display(Name = "License Issue Date")]
    public DateTime? LicenseIssueDate { get; set; }

    [Display(Name = "License Expiry Date")]
    public DateTime? LicenseExpiryDate { get; set; }

    [StringLength(100)]
    [Display(Name = "Endorsements")]
    public string? Endorsements { get; set; }

    /// <summary>
    /// School-bus (S) endorsement required for student-carrying route and trip assignment (#114).
    /// Free-text <see cref="Endorsements"/> stays for P/N/other; assignment reads this flag.
    /// </summary>
    [Display(Name = "School-Bus Endorsement")]
    public bool SchoolBusEndorsement { get; set; }

    [Display(Name = "Hire Date")]
    public DateTime? HireDate { get; set; }

    /// <summary>School / LEA employer name (district-specific employment).</summary>
    [StringLength(150)]
    [Display(Name = "Employing School / District")]
    public string? EmployingDistrict { get; set; }

    [Display(Name = "Employment End Date")]
    public DateTime? EmploymentEndDate { get; set; }

    /// <summary><see cref="DriverDutyCategories"/> — Route or Activity.</summary>
    [StringLength(20)]
    [Display(Name = "Duty Category")]
    public string? DutyCategory { get; set; }

    /// <summary><see cref="DriverVehicleCategories"/> — CDE matrix vehicle column.</summary>
    [StringLength(60)]
    [Display(Name = "Vehicle Category")]
    public string? VehicleCategory { get; set; }

    /// <summary>CDL restriction codes (e.g. M air-brake restriction from CDE matrix).</summary>
    [StringLength(50)]
    [Display(Name = "CDL Restrictions")]
    public string? CdlRestrictions { get; set; }

    /// <summary>USDOT Physical or STU-17 per CDE matrix medical form row.</summary>
    [StringLength(40)]
    [Display(Name = "Medical Form Type")]
    public string? MedicalFormType { get; set; }

    [Display(Name = "Created Date")]
    public DateTime CreatedDate { get; set; } // Remove dynamic default, handle in application logic

    [Display(Name = "Updated Date")]
    public DateTime? UpdatedDate { get; set; }

    // Extended properties for maximum flexibility
    [StringLength(100)]
    [Display(Name = "Emergency Contact Name")]
    public string? EmergencyContactName { get; set; }

    [StringLength(20)]
    [Display(Name = "Emergency Contact Phone")]
    public string? EmergencyContactPhone { get; set; }

    [StringLength(100)]
    [Display(Name = "Medical Restrictions")]
    public string? MedicalRestrictions { get; set; }

    [Display(Name = "Background Check Date")]
    public DateTime? BackgroundCheckDate { get; set; }

    [Display(Name = "Background Check Expiry")]
    public DateTime? BackgroundCheckExpiry { get; set; }

    [Display(Name = "Drug Test Date")]
    public DateTime? DrugTestDate { get; set; }

    [Display(Name = "Drug Test Expiry")]
    public DateTime? DrugTestExpiry { get; set; }

    [Display(Name = "Physical Exam Date")]
    public DateTime? PhysicalExamDate { get; set; }

    [Display(Name = "Physical Exam Expiry")]
    public DateTime? PhysicalExamExpiry { get; set; }

    [StringLength(1000)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    [StringLength(100)]
    [Display(Name = "Created By")]
    public string? CreatedBy { get; set; }

    [StringLength(100)]
    [Display(Name = "Updated By")]
    public string? UpdatedBy { get; set; }

    // Computed properties for UI and reporting
    [NotMapped]
    [Display(Name = "Full Name")]
    public string FullName
    {
        get
        {
            if (!string.IsNullOrEmpty(FirstName) && !string.IsNullOrEmpty(LastName))
            {

                return $"{FirstName} {LastName}";
            }


            return DriverName;
        }
    }

    [NotMapped]
    [Display(Name = "Full Address")]
    public string FullAddress
    {
        get
        {
            var parts = new[] { Address, City, State, Zip }.Where(p => !string.IsNullOrEmpty(p));
            return string.Join(", ", parts);
        }
    }

    [NotMapped]
    [Display(Name = "Qualification Status")]
    public string QualificationStatus
    {
        get
        {
            if (!TrainingComplete)
            {
                return "Training Required";
            }


            if (LicenseExpiryDate.HasValue && LicenseExpiryDate.Value < DateTime.Now)
            {
                return "License Expired";
            }


            if (LicenseExpiryDate.HasValue && LicenseExpiryDate.Value < DateTime.Now.AddDays(30))
            {
                return "License Expiring";
            }


            return "Qualified";
        }
    }

    [NotMapped]
    [Display(Name = "License Status")]
    public string LicenseStatus
    {
        get
        {
            if (!LicenseExpiryDate.HasValue)
            {
                return "Unknown";
            }


            var daysUntilExpiry = (LicenseExpiryDate.Value - DateTime.Now).Days;
            return daysUntilExpiry switch
            {
                < 0 => "Expired",
                < 30 => "Expiring Soon",
                _ => "Current"
            };
        }
    }

    [NotMapped]
    [Display(Name = "Is Available")]
    public bool IsAvailable => Status == "Active" && TrainingComplete && LicenseStatus != "Expired";

    [NotMapped]
    [Display(Name = "Needs Attention")]
    public bool NeedsAttention => !TrainingComplete || LicenseStatus == "Expired" || LicenseStatus == "Expiring Soon"
        || !DriverStudentRouteEligibility.MeetsAssignmentEligibility(this);

    /// <summary>
    /// Set by the drivers list when this driver is a home AM/PM on an active route but
    /// no longer meets assignment credentials. Never clears the route FK.
    /// </summary>
    [NotMapped]
    [Display(Name = "Home Route Warning")]
    public string? HomeRouteEligibilityWarning { get; set; }

    [NotMapped]
    public bool MeetsStudentRouteAssignmentEligibility =>
        DriverStudentRouteEligibility.MeetsAssignmentEligibility(this);

    [NotMapped]
    [Display(Name = "Contact Phone")]
    public string? ContactPhone
    {
        get => DriverPhone;
        set
        {
            if (DriverPhone != value)
            {
                DriverPhone = value;
                OnPropertyChanged();
            }
        }
    }

    [NotMapped]
    [Display(Name = "Contact Email")]
    public string? ContactEmail
    {
        get => DriverEmail;
        set
        {
            if (DriverEmail != value)
            {
                DriverEmail = value;
                OnPropertyChanged();
            }
        }
    }

    // Compatibility properties
    [NotMapped]
    public string? Phone => DriverPhone;

    // Navigation properties
    public virtual ICollection<DriverTrainingRecord> TrainingRecords { get; set; } = new List<DriverTrainingRecord>();
    public virtual ICollection<Route> AMRoutes { get; set; } = new List<Route>();
    public virtual ICollection<Route> PMRoutes { get; set; } = new List<Route>();
    public virtual ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
    public virtual ICollection<DutyEvent> DutyEvents { get; set; } = new List<DutyEvent>();

    // INotifyPropertyChanged implementation for Syncfusion data binding
    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
