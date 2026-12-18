using CampusCue.Constants;
using CampusCue.Models;
using CampusCue.Services;
using CampusCue.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusCue.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class CategoryController : Controller
{
    private readonly ICategoryService _categories;

    public CategoryController(ICategoryService categories)
    {
        _categories = categories;
    }

    // GET /Category
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var result = await _categories.SearchAsync(search, page, 10);
        var vm = new CategoryListViewModel
        {
            Categories = result,
            Search = search
        };
        return View(vm);
    }

    // GET /Category/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new CategoryFormViewModel());
    }

    // POST /Category/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var category = new EventCategory
        {
            Name = model.Name.Trim(),
            Description = model.Description?.Trim() ?? string.Empty,
            IsActive = true
        };

        var (succeeded, error) = await _categories.CreateAsync(category);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["Success"] = $"Category \"{model.Name}\" created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Category/Edit/{id}
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categories.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        var vm = new CategoryFormViewModel
        {
            CategoryId = category.CategoryId,
            Name = category.Name,
            Description = category.Description ?? string.Empty,
            IsActive = category.IsActive
        };
        return View(vm);
    }

    // POST /Category/Edit/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (id != model.CategoryId)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var category = new EventCategory
        {
            CategoryId = model.CategoryId,
            Name = model.Name.Trim(),
            Description = model.Description?.Trim() ?? string.Empty,
            IsActive = model.IsActive
        };

        var (succeeded, error) = await _categories.UpdateAsync(category);
        if (!succeeded)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["Success"] = $"Category \"{model.Name}\" updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Category/Delete/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (succeeded, message, deactivated) = await _categories.DeleteOrDeactivateAsync(id);
        if (!succeeded)
        {
            TempData["Error"] = message;
        }
        else if (deactivated)
        {
            TempData["Warning"] = message;
        }
        else
        {
            TempData["Success"] = "Category deleted successfully.";
        }
        return RedirectToAction(nameof(Index));
    }
}
