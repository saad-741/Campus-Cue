using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CampusCue.Models.Enums;

namespace CampusCue.Models;

public class EventRegistration
{
    [Key]
    public int RegistrationId { get; set; }

    public int EventId { get; set; }

    [Required]
    public string StudentId { get; set; } = string.Empty;

    public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;

    public RegistrationStatus Status { get; set; } = RegistrationStatus.Registered;

    [ForeignKey(nameof(EventId))]
    public Event? Event { get; set; }

    [ForeignKey(nameof(StudentId))]
    public ApplicationUser? Student { get; set; }

    public Attendance? Attendance { get; set; }
}
