using System.ComponentModel.DataAnnotations;
using BusBuddy.Core.MultiTenancy;

namespace BusBuddy.Core.Models
{
    public class ActivityLog : ITenantOwned
{
    /// <summary>District tenant scope (Blazor multi-tenancy).</summary>
    public Guid TenantId { get; set; }


        public int Id { get; set; }

        public DateTime Timestamp { get; set; }

        [Required]
        [StringLength(200)]
        public string Action { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string User { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Details { get; set; }
    }
}
