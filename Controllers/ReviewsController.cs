using BANDaid.Data;
using BANDaid.Models;
using BANDaid.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BANDaid.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReviewsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? albumId)
    {
        var model = new ReviewCreateViewModel { AlbumId = albumId ?? 0 };
        await PopulateAlbumsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewCreateViewModel model)
    {
        if (!ModelState.IsValid || !await _db.Albums.AnyAsync(a => a.Id == model.AlbumId))
        {
            if (ModelState.IsValid)
                ModelState.AddModelError(nameof(model.AlbumId), "Choose a valid album.");
            await PopulateAlbumsAsync(model);
            return View(model);
        }

        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        if (await _db.Reviews.AnyAsync(r => r.AlbumId == model.AlbumId && r.UserId == userId))
        {
            ModelState.AddModelError(string.Empty, "You have already reviewed this album.");
            await PopulateAlbumsAsync(model);
            return View(model);
        }

        _db.Reviews.Add(new Review
        {
            AlbumId = model.AlbumId,
            UserId = userId,
            Rating = model.Rating,
            Text = string.IsNullOrWhiteSpace(model.Text) ? null : model.Text.Trim()
        });

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Your review has been added.";
        return RedirectToAction("Details", "Albums", new { id = model.AlbumId });
    }

    private async Task PopulateAlbumsAsync(ReviewCreateViewModel model)
    {
        model.Albums = await _db.Albums
            .OrderBy(a => a.Artist!.Name)
            .ThenBy(a => a.Title)
            .Select(a => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = a.Id.ToString(),
                Text = a.Artist!.Name + " — " + a.Title,
                Selected = a.Id == model.AlbumId
            })
            .ToListAsync();
    }
}
