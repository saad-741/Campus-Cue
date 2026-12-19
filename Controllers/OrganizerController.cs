using CampusCue.Constants;
using CampusCue.Models;
using CampusCue.Models.Enums;
using CampusCue.Services;
using CampusCue.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusCue.Controllers;

[Authorize(Roles = AppRoles.Organizer)]
public class OrganizerController : Controller
{
    private readonly IDashboardService _dashboard;
    private readonly IEventService _events;
    private readonly IRegistrationService _registrations;
    private readonly ICategoryService _categories;
    private readonly UserManager<ApplicationUser> _userManager;

    public OrganizerController(
        IDashboardService dashboard,
        IEventService events,
        IRegistrationService registrations,
        ICategoryService categories,
        UserManager<ApplicationUser> userManager)
    {
        _dashboard = dashboard;
        _events = events;
        _registrations = registrations;
        _categories = categories;
        _userManager = userManager;
    }

    private string OrganizerUserId => _userManager.GetUserId(User)!;

    // GET /Organizer
    public async Task<IActionResult> Index()
    {
        var vm = await _dashboard.GetOrganizerDashboardAsync(OrganizerUserId);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> AttendanceReports()
    {
        var vm = await _dashboard.GetOrganizerDashboardAsync(OrganizerUserId);
        return View(vm);
    }

    // GET /Organizer/MyEvents
    public async Task<IActionResult> MyEvents(string? search, EventStatus? status, int page = 1)
    {
        var result = await _events.GetOrganizerEventsAsync(OrganizerUserId, search, status, page, 10);
        var vm = new EventListViewModel
        {
            Events = new Common.PagedResult<EventListItemViewModel>
            {
                Items = result.Items.Select(MapToListItem).ToList(),
                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            },
            Search = search,
            Status = status
        };
        return View(vm);
    }

    // GET /Organizer/CreateEvent
    [HttpGet]
    public async Task<IActionResult> CreateEvent()
    {
        var cats = await _categories.GetForEventFormAsync();
        var vm = new EventFormViewModel
        {
            Categories = cats,
            EventDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
            RegistrationDeadline = DateTime.Today.AddDays(5),
            Capacity = 50
        };
        return View(vm);
    }

    // POST /Organizer/CreateEvent
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEvent(EventFormViewModel model)
    {
        var cats = await _categories.GetForEventFormAsync();
        model.Categories = cats;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ev = new Event
        {
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            CategoryId = model.CategoryId,
            EventDate = model.EventDate,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            Venue = model.Venue.Trim(),
            Capacity = model.Capacity,
            RegistrationDeadline = model.RegistrationDeadline,
            OrganizerId = OrganizerUserId
        };

        var (succeeded, error, created) = await _events.CreateAsync(ev);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["Success"] = "Event created successfully.";
        return RedirectToAction(nameof(EventDetails), new { id = created!.EventId });
    }

    // GET /Organizer/EditEvent/{id}
    [HttpGet]
    public async Task<IActionResult> EditEvent(int id)
    {
        var ev = await _events.GetByIdAsync(id);
        if (ev is null)
        {
            return NotFound();
        }
        if (ev.OrganizerId != OrganizerUserId)
        {
            return Forbid();
        }
        if (ev.Status is EventStatus.Completed or EventStatus.Cancelled)
        {
            TempData["Error"] = "Completed or cancelled events cannot be edited.";
            return RedirectToAction(nameof(MyEvents));
        }

        var cats = await _categories.GetForEventFormAsync(ev.CategoryId);
        var vm = new EventFormViewModel
        {
            EventId = ev.EventId,
            Title = ev.Title,
            Description = ev.Description,
            CategoryId = ev.CategoryId,
            EventDate = ev.EventDate,
            StartTime = ev.StartTime,
            EndTime = ev.EndTime,
            Venue = ev.Venue,
            Capacity = ev.Capacity,
            RegistrationDeadline = ev.RegistrationDeadline,
            Categories = cats
        };
        return View(vm);
    }

    // POST /Organizer/EditEvent/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditEvent(int id, EventFormViewModel model)
    {
        var cats = await _categories.GetForEventFormAsync(model.CategoryId);
        model.Categories = cats;

        if (id != model.EventId)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ev = new Event
        {
            EventId = model.EventId,
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            CategoryId = model.CategoryId,
            EventDate = model.EventDate,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            Venue = model.Venue.Trim(),
            Capacity = model.Capacity,
            RegistrationDeadline = model.RegistrationDeadline
        };

        var (succeeded, error) = await _events.UpdateAsync(ev, OrganizerUserId, false);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["Success"] = "Event updated successfully.";
        return RedirectToAction(nameof(EventDetails), new { id });
    }

    // GET /Organizer/EventDetails/{id}
    public async Task<IActionResult> EventDetails(int id)
    {
        var ev = await _events.GetByIdAsync(id);
        if (ev is null)
        {
            return NotFound();
        }
        if (ev.OrganizerId != OrganizerUserId)
        {
            return Forbid();
        }

        var activeRegistrations = await _events.CountActiveRegistrationsAsync(id);
        var vm = new EventDetailsViewModel
        {
            Event = ev,
            ActiveRegistrations = activeRegistrations,
            AvailableSeats = Math.Max(0, ev.Capacity - activeRegistrations)
        };
        return View(vm);
    }

    // POST /Organizer/Publish/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id)
    {
        var (succeeded, error) = await _events.PublishAsync(id, OrganizerUserId, false);
        if (succeeded)
        {
            TempData["Success"] = "Event published successfully.";
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(EventDetails), new { id });
    }

    // POST /Organizer/Unpublish/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unpublish(int id)
    {
        var (succeeded, error) = await _events.UnpublishAsync(id, OrganizerUserId, false);
        if (succeeded)
        {
            TempData["Success"] = "Event unpublished and returned to draft.";
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(EventDetails), new { id });
    }

    // POST /Organizer/Cancel/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var (succeeded, error) = await _events.CancelAsync(id, OrganizerUserId, false);
        if (succeeded)
        {
            TempData["Success"] = "Event cancelled.";
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(EventDetails), new { id });
    }

    // POST /Organizer/Complete/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var (succeeded, error) = await _events.CompleteAsync(id, OrganizerUserId, false);
        if (succeeded)
        {
            TempData["Success"] = "Event marked as completed.";
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(EventDetails), new { id });
    }

    // POST /Organizer/DeleteEvent/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        var (succeeded, error) = await _events.DeleteDraftAsync(id, OrganizerUserId, false);
        if (succeeded)
        {
            TempData["Success"] = "Draft event deleted.";
            return RedirectToAction(nameof(MyEvents));
        }
        TempData["Error"] = error;
        return RedirectToAction(nameof(EventDetails), new { id });
    }

    // GET /Organizer/Registrations/{id}
    public async Task<IActionResult> Registrations(int id, int page = 1)
    {
        var ev = await _events.GetByIdAsync(id);
        if (ev is null)
        {
            return NotFound();
        }
        if (ev.OrganizerId != OrganizerUserId)
        {
            return Forbid();
        }

        var registrations = await _registrations.GetEventRegistrationsAsync(
            id, OrganizerUserId, false, page, 10);

        var vm = new RegistrationListViewModel
        {
            EventId = id,
            EventTitle = ev.Title,
            Registrations = registrations
        };
        return View(vm);
    }

    // GET /Organizer/Attendance/{id}
    public async Task<IActionResult> Attendance(int id, int page = 1)
    {
        var ev = await _events.GetByIdAsync(id);
        if (ev is null)
        {
            return NotFound();
        }
        if (ev.OrganizerId != OrganizerUserId)
        {
            return Forbid();
        }

        var registrations = await _registrations.GetEventRegistrationsAsync(
            id, OrganizerUserId, false, page, 50);

        //var now = DateTime.Now;
        //var eventEnd = ev.EventDate.ToDateTime(ev.EndTime);
        //var canFinalize = now >= eventEnd;

        var now = DateTime.Now;
        var eventStart = ev.EventDate.ToDateTime(ev.StartTime);
        var canFinalize = now >= eventStart;

        var summary = await _registrations.GetAttendanceSummaryAsync(id);

        var rows = registrations.Items
            .Where(r => r.Status == RegistrationStatus.Registered)
            .Select(r => new AttendanceRowViewModel
            {
                RegistrationId = r.RegistrationId,
                StudentName = r.Student?.FullName ?? "Unknown",
                StudentCampusId = r.Student?.StudentId,
                AttendanceStatus = r.Attendance?.Status.ToString() ?? "NotMarked"
            }).ToList();

        var vm = new AttendancePageViewModel
        {
            EventId = id,
            EventTitle = ev.Title,
            EventDate = ev.EventDate,
            EndTime = ev.EndTime,
            CanFinalize = canFinalize,
            PageNumber = registrations.PageNumber,
            TotalPages = registrations.TotalPages,
            Summary = summary,
            Rows = rows
        };
        return View(vm);
    }

    // POST /Organizer/SaveAttendance
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAttendance(int eventId, Dictionary<int, string> attendance, int page = 1)
    {
        var ev = await _events.GetByIdAsync(eventId);
        if (ev is null)
        {
            return NotFound();
        }
        if (ev.OrganizerId != OrganizerUserId)
        {
            return Forbid();
        }

        var items = attendance
            .Select(kvp =>
            {
                Enum.TryParse<AttendanceStatus>(kvp.Value, out var status);
                return (RegistrationId: kvp.Key, Status: status);
            })
            .ToList();

        var (succeeded, error) = await _registrations.MarkAttendanceBatchAsync(
            eventId, items, OrganizerUserId, false);

        if (succeeded)
        {
            TempData["Success"] = "Attendance saved successfully.";
        }
        else
        {
            TempData["Error"] = error;
        }

        return RedirectToAction(nameof(Attendance), new { id = eventId, page });
    }

    private static EventListItemViewModel MapToListItem(Event ev) =>
        new()
        {
            EventId = ev.EventId,
            Title = ev.Title,
            Description = ev.Description,
            CategoryName = ev.Category?.Name ?? string.Empty,
            EventDate = ev.EventDate,
            StartTime = ev.StartTime,
            EndTime = ev.EndTime,
            Venue = ev.Venue,
            Capacity = ev.Capacity,
            ActiveRegistrations = ev.Registrations.Count(r => r.Status == RegistrationStatus.Registered),
            Status = ev.Status
        };
}
