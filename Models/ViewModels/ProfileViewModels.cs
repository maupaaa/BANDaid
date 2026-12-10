using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BANDaid.Models.ViewModels;

public class ProfileEditViewModel
{
    [Required, StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Bio { get; set; }

    public IFormFile? ProfileImage { get; set; }

    public string? CurrentImagePath { get; set; }
}

public class ProfileViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? ProfileImagePath { get; set; }
    public bool IsOwnProfile { get; set; }
    public List<ProfileReviewItem> Reviews { get; set; } = new();
}

public class ProfileReviewItem
{
    public int AlbumId { get; set; }
    public string AlbumTitle { get; set; } = string.Empty;
    public string ArtistName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAt { get; set; }
}
