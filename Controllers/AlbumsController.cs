using System.Security.Claims;
using BANDaid.Data;
using BANDaid.Models;
using BANDaid.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BANDaid.Controllers;

public class AlbumsController : Controller
{
    private readonly ApplicationDbContext _db;

    public AlbumsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var albumsQuery = _db.Albums.AsQueryable();
        var searchTerm = search?.Trim() ?? string.Empty;
        if (searchTerm.Length > 0)
        {
            var normalizedSearch = searchTerm.ToLower();
            albumsQuery = albumsQuery.Where(a =>
                a.Title.ToLower().Contains(normalizedSearch) ||
                a.Artist!.Name.ToLower().Contains(normalizedSearch));
        }

        var albums = await albumsQuery
            .OrderBy(a => a.Artist!.Name)
            .ThenBy(a => a.Title)
            .Select(a => new AlbumListItem
            {
                AlbumId = a.Id,
                Title = a.Title,
                ArtistName = a.Artist!.Name,
                ReleaseDate = a.ReleaseDate,
                AverageRating = a.Reviews.Select(r => (double?)r.Rating).Average(),
                ReviewCount = a.Reviews.Count
            })
            .ToListAsync();

        return View(new AlbumIndexViewModel { SearchTerm = searchTerm, Albums = albums });
    }

    public async Task<IActionResult> Details(int id)
    {
        var album = await _db.Albums
            .Include(a => a.Artist)
            .Include(a => a.Reviews)
                .ThenInclude(r => r.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (album == null)
            return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return View(new AlbumDetailsViewModel
        {
            AlbumId = album.Id,
            Title = album.Title,
            ArtistName = album.Artist?.Name ?? "Unknown artist",
            ReleaseDate = album.ReleaseDate,
            AverageRating = album.Reviews.Count == 0 ? null : album.Reviews.Average(r => (double)r.Rating),
            ReviewCount = album.Reviews.Count,
            HasReviewed = userId != null && album.Reviews.Any(r => r.UserId == userId),
            Reviews = album.Reviews
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new AlbumReviewItem
                {
                    UserId = r.UserId,
                    Author = r.User?.DisplayName ?? r.User?.UserName ?? "unknown",
                    Rating = r.Rating,
                    Text = r.Text,
                    CreatedAt = r.CreatedAt
                })
                .ToList()
        });
    }

    [Authorize]
    [HttpGet]
    public IActionResult Create()
    {
        return View(new AlbumCreateViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AlbumCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var artistName = model.ArtistName.Trim();
        var title = model.Title.Trim();
        if (artistName.Length == 0 || title.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Enter both an artist name and an album title.");
            return View(model);
        }

        var artist = await _db.Artists
            .FirstOrDefaultAsync(a => a.Name.ToLower() == artistName.ToLower());
        if (artist != null && await _db.Albums.AnyAsync(a =>
            a.ArtistId == artist.Id && a.Title.ToLower() == title.ToLower()))
        {
            ModelState.AddModelError(string.Empty, "This album has already been submitted.");
            return View(model);
        }

        var album = new Album
        {
            Title = title,
            ReleaseDate = model.ReleaseDate,
            Artist = artist ?? new Artist { Name = artistName }
        };
        _db.Albums.Add(album);

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "The album has been added.";
        return RedirectToAction(nameof(Details), new { id = album.Id });
    }
}
