using System.Diagnostics;
using CampusCue.Models;
using CampusCue.Models.Enums;
using CampusCue.Services;
using CampusCue.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CampusCue.Controllers;

public class HomeController : Controller
{
    private readonly IEventService _events;
    private readonly ICategoryService _categories;

    public HomeController(IEventService events, ICategoryService categories)
    {
        _events = events;
        _categories = categories;
    }

    public async Task<IActionResult> Index()
    {
        var featured = await _events.GetUpcomingPublishedAsync(6);
        var cats = await _categories.GetActiveAsync();

        var vm = new HomeIndexViewModel
        {
            FeaturedEvents = featured.Select(e => new EventListItemViewModel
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
                Status = e.Status
            }).ToList(),
            Categories = cats.ToList()
        };
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
