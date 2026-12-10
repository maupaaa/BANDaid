using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BANDaid.Models.ViewModels;

public class ReviewCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose an album.")]
    public int AlbumId { get; set; }

    public List<SelectListItem> Albums { get; set; } = new();

    [Range(0, 10, ErrorMessage = "Rating must be between 0 and 10.")]
    public int Rating { get; set; } = 5;

    [StringLength(2000)]
    public string? Text { get; set; }
}
