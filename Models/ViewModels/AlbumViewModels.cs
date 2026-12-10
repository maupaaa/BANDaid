using System.ComponentModel.DataAnnotations;

namespace BANDaid.Models.ViewModels;

public class AlbumCreateViewModel
{
    [Required(ErrorMessage = "Enter an artist name.")]
    [StringLength(200)]
    public string ArtistName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an album title.")]
    [StringLength(300)]
    public string Title { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime ReleaseDate { get; set; } = DateTime.Today;
}

public class AlbumIndexViewModel
{
    public string SearchTerm { get; set; } = string.Empty;
    public List<AlbumListItem> Albums { get; set; } = new();
}

public class AlbumListItem
{
    public int AlbumId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ArtistName { get; set; } = string.Empty;
    public DateTime ReleaseDate { get; set; }
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public class AlbumDetailsViewModel : AlbumListItem
{
    public bool HasReviewed { get; set; }
    public List<AlbumReviewItem> Reviews { get; set; } = new();
}

public class AlbumReviewItem
{
    public string UserId { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAt { get; set; }
}
