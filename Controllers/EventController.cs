using CampusCue.Models.Enums;
using CampusCue.Services;
using CampusCue.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CampusCue.Controllers;

[Route("Events")]
public class EventController : Controller
{
    private readonly IEventService _events;
    private readonly ICategoryService _categories;

    public EventController(IEventService events, ICategoryService categories)
    {
        _events = events;
        _categories = categories;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int? categoryId, bool upcomingOnly = false, int page = 1)
    {
        var result = await _events.SearchPublishedAsync(search, categoryId, upcomingOnly, page, 10);
        var model = new EventListViewModel
        {
            Events = new CampusCue.Common.PagedResult<EventListItemViewModel>
            {
                Items = result.Items.Select(e => new EventListItemViewModel
                {
                    EventId = e.EventId,
                    Title = e.Title,
                    Description = e.Description,
                    CategoryName = e.Category?.Name ?? string.Empty,
                    EventDate = e.EventDate,
                    StartTime = e.StartTime,
                    EndTime = e.EndTime,
                    Venue = e.Venue,
                    Capacity = e.Capacity,
                    ActiveRegistrations = e.Registrations.Count(r => r.Status == RegistrationStatus.Registered),
                    Status = e.Status,
                    OrganizerName = e.Organizer?.FullName
                }).ToList(),
                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            },
            Search = search,
            CategoryId = categoryId,
            UpcomingOnly = upcomingOnly,
            Categories = await _categories.GetActiveAsync()
        };
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            ViewData["DetailsAction"] = "Details";
            return PartialView("_EventResults", model);
        }

        return View(model);
    }

    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var ev = await _events.GetByIdAsync(id);
        if (ev is null || ev.Status != EventStatus.Published)
        {
            return NotFound();
        }

        var active = await _events.CountActiveRegistrationsAsync(id);
        return View(new EventDetailsViewModel
        {
            Event = ev,
            ActiveRegistrations = active,
            AvailableSeats = Math.Max(0, ev.Capacity - active),
            IsStudent = User.IsInRole("Student")
        });
    }
}

