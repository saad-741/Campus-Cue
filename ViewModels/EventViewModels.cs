using System.ComponentModel.DataAnnotations;
using CampusCue.Common;
using CampusCue.Models;
using CampusCue.Models.Enums;

namespace CampusCue.ViewModels;

public class EventFormViewModel
{
    public int EventId { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Event Date")]
    public DateOnly EventDate { get; set; }

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Start Time")]
    public TimeOnly StartTime { get; set; }

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "End Time")]
    public TimeOnly EndTime { get; set; }

    [Required]
    [StringLength(200)]
    public string Venue { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Capacity must be at least 1.")]
    public int Capacity { get; set; } = 50;

    [Required]
    [Display(Name = "Registration Deadline")]
    public DateTime RegistrationDeadline { get; set; }

    public IEnumerable<EventCategory> Categories { get; set; } = [];
}

public class EventListViewModel
{
    public PagedResult<EventListItemViewModel> Events { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public bool UpcomingOnly { get; set; }
    public EventStatus? Status { get; set; }
    public IEnumerable<EventCategory> Categories { get; set; } = [];
}

public class EventListItemViewModel
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string Venue { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int ActiveRegistrations { get; set; }
    public EventStatus Status { get; set; }
    public string? OrganizerName { get; set; }

    public int AvailableSeats => Math.Max(0, Capacity - ActiveRegistrations);
}

public class EventDetailsViewModel
{
    public Event Event { get; set; } = null!;
    public int ActiveRegistrations { get; set; }
    public int AvailableSeats { get; set; }
    public bool CanRegister { get; set; }
    public string? RegisterBlockReason { get; set; }
    public RegistrationStatus? MyRegistrationStatus { get; set; }
    public AttendanceStatus? MyAttendanceStatus { get; set; }
    public int? MyRegistrationId { get; set; }
    public bool IsStudent { get; set; }
}

public class HomeIndexViewModel
{
    public IReadOnlyList<EventListItemViewModel> FeaturedEvents { get; set; } = [];
    public IReadOnlyList<EventCategory> Categories { get; set; } = [];
}
