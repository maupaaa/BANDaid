using BANDaid.Data;
using BANDaid.Models;
using BANDaid.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BANDaid.Controllers;

public class ProfileController : Controller
{
    private const long MaxImageSize = 5 * 1024 * 1024;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;

    public ProfileController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment)
    {
        _db = db;
        _userManager = userManager;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string id)
    {
        var user = await _db.Users
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id,
                u.UserName,
                u.DisplayName,
                u.Bio,
                u.ProfileImagePath
            })
            .FirstOrDefaultAsync();

        if (user == null)
            return NotFound();

        var reviews = await _db.Reviews
            .Where(r => r.UserId == id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ProfileReviewItem
            {
                AlbumId = r.AlbumId,
                AlbumTitle = r.Album!.Title,
                ArtistName = r.Album.Artist!.Name,
                Rating = r.Rating,
                Text = r.Text,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return View(new ProfileViewModel
        {
            UserId = user.Id,
            DisplayName = string.IsNullOrWhiteSpace(user.DisplayName)
                ? user.UserName ?? "User"
                : user.DisplayName,
            Bio = user.Bio,
            ProfileImagePath = user.ProfileImagePath,
            IsOwnProfile = _userManager.GetUserId(User) == user.Id,
            Reviews = reviews
        });
    }

    [Authorize]
    [HttpGet]
    public IActionResult Mine()
    {
        var userId = _userManager.GetUserId(User);
        return userId == null ? Challenge() : RedirectToAction(nameof(Index), new { id = userId });
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        return View(new ProfileEditViewModel
        {
            DisplayName = user.DisplayName ?? user.UserName ?? string.Empty,
            Bio = user.Bio,
            CurrentImagePath = user.ProfileImagePath
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> Edit(ProfileEditViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        model.CurrentImagePath = user.ProfileImagePath;
        if (model.ProfileImage is { Length: > 0 } image && !IsSupportedImage(image))
            ModelState.AddModelError(nameof(model.ProfileImage), "Choose a JPG, PNG or WebP image up to 5 MB.");

        if (!ModelState.IsValid)
            return View(model);

        var oldImagePath = user.ProfileImagePath;
        if (model.ProfileImage is { Length: > 0 } uploadedImage)
            user.ProfileImagePath = await SaveProfileImageAsync(uploadedImage);

        user.DisplayName = model.DisplayName.Trim();
        user.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            if (user.ProfileImagePath != oldImagePath)
                DeleteProfileImage(user.ProfileImagePath);
            model.CurrentImagePath = oldImagePath;
            foreach (var error in updateResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        if (user.ProfileImagePath != oldImagePath)
            DeleteProfileImage(oldImagePath);

        TempData["SuccessMessage"] = "Profile updated.";
        return RedirectToAction(nameof(Index), new { id = user.Id });
    }

    private static bool IsSupportedImage(IFormFile image)
    {
        if (image.Length > MaxImageSize)
            return false;

        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var expectedContentType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };

        if (expectedContentType == null || image.ContentType != expectedContentType)
            return false;

        using var stream = image.OpenReadStream();
        Span<byte> header = stackalloc byte[12];
        var length = stream.Read(header);
        return extension switch
        {
            ".jpg" or ".jpeg" => length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => length >= 8 && header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8),
            _ => false
        };
    }

    private async Task<string> SaveProfileImageAsync(IFormFile image)
    {
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(_environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot"), "profile-images");
        Directory.CreateDirectory(directory);

        await using var target = System.IO.File.Create(Path.Combine(directory, fileName));
        await image.CopyToAsync(target);
        return $"/profile-images/{fileName}";
    }

    private void DeleteProfileImage(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !imagePath.StartsWith("/profile-images/", StringComparison.Ordinal))
            return;

        var fileName = Path.GetFileName(imagePath);
        var directory = Path.Combine(_environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot"), "profile-images");
        var path = Path.Combine(directory, fileName);
        if (System.IO.File.Exists(path))
            System.IO.File.Delete(path);
    }
}
