using CampusCue.Constants;
using CampusCue.Models;
using CampusCue.Models.Enums;
using CampusCue.Services;
using CampusCue.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusCue.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly IDashboardService _dashboard;
    private readonly IUserService _users;
    private readonly IEventService _events;
    private readonly ICategoryService _categories;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(
        IDashboardService dashboard,
        IUserService users,
        IEventService events,
        ICategoryService categories,
        UserManager<ApplicationUser> userManager)
    {
        _dashboard = dashboard;
        _users = users;
        _events = events;
        _categories = categories;
        _userManager = userManager;
    }

    // GET /Admin
    public async Task<IActionResult> Index()
    {
        var vm = await _dashboard.GetAdminDashboardAsync();
        return View(vm);
    }

    // GET /Admin/Users
    public async Task<IActionResult> Users(string? search, int page = 1)
    {
        var result = await _users.SearchUsersAsync(search, null, page, 10);
        var vm = new UserListViewModel
        {
            Users = result,
            Search = search,
            Title = "All Users"
        };
        return View(vm);
    }

    // GET /Admin/Students
    public async Task<IActionResult> Students(string? search, int page = 1)
    {
        var result = await _users.SearchUsersAsync(search, AppRoles.Student, page, 10);
        var vm = new UserListViewModel
        {
            Users = result,
            Search = search,
            Role = AppRoles.Student,
            Title = "Students"
        };
        return View("Users", vm);
    }

    // GET /Admin/Organizers
    public async Task<IActionResult> Organizers(string? search, int page = 1)
    {
        var result = await _users.SearchUsersAsync(search, AppRoles.Organizer, page, 10);
        var vm = new UserListViewModel
        {
            Users = result,
            Search = search,
            Role = AppRoles.Organizer,
            Title = "Organizers"
        };
        return View("Users", vm);
    }

    // GET /Admin/UserDetails/{id}
    public async Task<IActionResult> UserDetails(string id)
    {
        var vm = await _users.GetDetailsAsync(id);
        if (vm is null)
        {
            return NotFound();
        }
        return View(vm);
    }

    // GET /Admin/CreateOrganizer
    [HttpGet]
    public IActionResult CreateOrganizer()
    {
        return View(new CreateOrganizerViewModel());
    }

    // POST /Admin/CreateOrganizer
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrganizer(CreateOrganizerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (succeeded, error) = await _users.CreateOrganizerAsync(model);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["Success"] = $"Organizer account created for {model.Email}.";
        return RedirectToAction(nameof(Organizers));
    }

    // POST /Admin/SetActive
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(string userId, bool isActive)
    {
        var currentUserId = _userManager.GetUserId(User)!;
        var (succeeded, error) = await _users.SetActiveAsync(userId, isActive, currentUserId);
        if (succeeded)
        {
            TempData["Success"] = isActive ? "Account activated." : "Account deactivated.";
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(UserDetails), new { id = userId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignOrganizer(string userId)
    {
        var (succeeded, error) = await _users.AssignOrganizerAsync(userId);
        if (succeeded)
        {
            TempData["Success"] = "Organizer role assigned.";
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(UserDetails), new { id = userId });
    }

    // GET /Admin/Events
    public async Task<IActionResult> Events(string? search, EventStatus? status, int? categoryId, int page = 1)
    {
        var eventsResult = await _events.GetAdminEventsAsync(search, status, categoryId, page, 10);
        var cats = await _categories.GetActiveAsync();
        var vm = new AdminEventListViewModel
        {
            Events = eventsResult,
            Search = search,
            Status = status,
            CategoryId = categoryId,
            Categories = cats
        };
        return View(vm);
    }

    // GET /Admin/CreateEvent
    [HttpGet]
    public async Task<IActionResult> CreateEvent()
    {
        var categories = await _categories.GetForEventFormAsync();
        var model = new EventFormViewModel
        {
            Categories = categories,
            EventDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
            RegistrationDeadline = DateTime.Today.AddDays(5),
            Capacity = 50
        };

        return View(model);
    }

    // POST /Admin/CreateEvent
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEvent(EventFormViewModel model)
    {
        model.Categories = await _categories.GetForEventFormAsync();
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
            OrganizerId = _userManager.GetUserId(User)!
        };

        var (succeeded, error, created) = await _events.CreateAsync(ev);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["Success"] = "Event created as a draft. Review it and publish when ready.";
        return RedirectToAction(nameof(EventDetails), new { id = created!.EventId });
    }

    // POST /Admin/PublishEvent/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PublishEvent(int id)
    {
        var (succeeded, error) = await _events.PublishAsync(
            id,
            _userManager.GetUserId(User)!,
            isAdmin: true);

        if (succeeded)
        {
            TempData["Success"] = "Event published and visible to students.";
        }
        else
        {
            TempData["Error"] = error;
        }

        return RedirectToAction(nameof(EventDetails), new { id });
    }

    // GET /Admin/EventDetails/{id}
    public async Task<IActionResult> EventDetails(int id)
    {
        var ev = await _events.GetByIdAsync(id);
        if (ev is null)
        {
            return NotFound();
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
}
