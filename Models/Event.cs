using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CampusCue.Models.Enums;

namespace CampusCue.Models;

public class Event
{
    [Key]
    public int EventId { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateOnly EventDate { get; set; }

    [Required]
    [DataType(DataType.Time)]
    public TimeOnly StartTime { get; set; }

    [Required]
    [DataType(DataType.Time)]
    public TimeOnly EndTime { get; set; }

    [Required]
    [StringLength(200)]
    public string Venue { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Capacity must be at least 1.")]
    public int Capacity { get; set; }

    [Required]
    public DateTime RegistrationDeadline { get; set; }

    public EventStatus Status { get; set; } = EventStatus.Draft;

    public int CategoryId { get; set; }

    [Required]
    public string OrganizerId { get; set; } = string.Empty;

    [ForeignKey(nameof(CategoryId))]
    public EventCategory? Category { get; set; }

    [ForeignKey(nameof(OrganizerId))]
    public ApplicationUser? Organizer { get; set; }

    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();
}
