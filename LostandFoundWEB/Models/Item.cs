using System.ComponentModel.DataAnnotations;

namespace LostandFoundWEB.Models;

public class Item
{
    public int Id { get; set; }

    [Required, StringLength(100), Display(Name = "Item name")]
    public string Name { get; set; } = "";

    [Required, StringLength(1000)]
    public string Description { get; set; } = "";

    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Required, StringLength(150)]
    public string Location { get; set; } = "";

    [DataType(DataType.Date), Display(Name = "Date")]
    public DateTime DateOccurred { get; set; }

    [StringLength(150), Display(Name = "Currently kept at")]
    public string? StorageLocation { get; set; }

    public string? PhotoPath { get; set; }

    public ReportType ReportType { get; set; }
    public ItemStatus Status { get; set; } = ItemStatus.PendingReview;

    public string ReportedById { get; set; } = "";
    public ApplicationUser? ReportedBy { get; set; }

    [StringLength(500)]
    public string? AdminRemarks { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }

    public ICollection<ClaimRequest> Claims { get; set; } = new List<ClaimRequest>();
}
