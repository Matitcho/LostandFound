using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using LostandFoundWEB.Models;

namespace LostandFoundWEB.ViewModels;

public record PagerViewModel(int Page, int TotalPages, Func<int, string?> UrlFor);

public class ItemFormViewModel
{
    public ReportType ReportType { get; set; }

    [Required, StringLength(100), Display(Name = "Item name")]
    public string Name { get; set; } = "";

    [Required, StringLength(1000)]
    public string Description { get; set; } = "";

    [Display(Name = "Category"), Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    public int CategoryId { get; set; }

    [Required, StringLength(150)]
    public string Location { get; set; } = "";

    [Required, DataType(DataType.Date)]
    public DateTime DateOccurred { get; set; } = DateTime.Today;

    [StringLength(150), Display(Name = "Currently kept at")]
    public string? StorageLocation { get; set; }

    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }

    [ValidateNever]
    public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
}

public class ItemSearchViewModel
{
    public const int PageSize = 9;

    public string? Query { get; set; }
    public int? CategoryId { get; set; }
    public string? Location { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public ReportType? ReportType { get; set; }
    public ItemStatus? Status { get; set; }
    public int Page { get; set; } = 1;

    [ValidateNever] public int TotalPages { get; set; }
    [ValidateNever] public int TotalCount { get; set; }
    [ValidateNever] public List<Item> Results { get; set; } = new();
    [ValidateNever] public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
}

public class ItemDetailsViewModel
{
    public Item Item { get; set; } = null!;
    public bool IsOwner { get; set; }
    public bool IsAdmin { get; set; }
    public bool CanClaim { get; set; }
    public ClaimRequest? MyClaim { get; set; }
    public List<ClaimRequest> AllClaims { get; set; } = new();
}

public class MyReportsViewModel
{
    public ItemStatus? Status { get; set; }
    public List<Item> Items { get; set; } = new();
}

public class ClaimFormViewModel
{
    public int ItemId { get; set; }

    [ValidateNever] public string ItemName { get; set; } = "";
    [ValidateNever] public string? ItemPhoto { get; set; }

    [Required, StringLength(1000, MinimumLength = 20,
        ErrorMessage = "Please describe your proof of ownership in at least 20 characters.")]
    [Display(Name = "Proof of ownership")]
    public string ProofDescription { get; set; } = "";

    [Display(Name = "Proof photo (optional)")]
    public IFormFile? ProofPhoto { get; set; }
}
