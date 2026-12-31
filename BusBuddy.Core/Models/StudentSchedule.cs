using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusBuddy.Core.Models;

/// <summary>
/// Relationship between students and scheduled trips (legacy attendance / assignment rows).
/// Table retained for production data; roster assignment stays on Student Am/Pm route fields.
/// </summary>
[Table("StudentSchedules")]
public class StudentSchedule
{
    [Key]
    public int StudentScheduleId { get; set; }

    [Required]
    [ForeignKey("Student")]
    [Display(Name = "Student")]
    public int StudentId { get; set; }

    [ForeignKey("Schedule")]
    [Display(Name = "Schedule")]
    public int? ScheduleId { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "Assignment Type")]
    public string AssignmentType { get; set; } = "Regular";

    [StringLength(100)]
    [Display(Name = "Pickup Location")]
    public string? PickupLocation { get; set; }

    [StringLength(100)]
    [Display(Name = "Dropoff Location")]
    public string? DropoffLocation { get; set; }

    [Display(Name = "Confirmed")]
    public bool Confirmed { get; set; }

    [Display(Name = "Attended")]
    public bool Attended { get; set; }

    [StringLength(500)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    [Display(Name = "Created Date")]
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "Updated Date")]
    public DateTime? UpdatedDate { get; set; }

    [StringLength(100)]
    [Display(Name = "Created By")]
    public string? CreatedBy { get; set; }

    [StringLength(100)]
    [Display(Name = "Updated By")]
    public string? UpdatedBy { get; set; }

    public virtual Student Student { get; set; } = null!;
    public virtual Schedule? Schedule { get; set; }
}