using System.ComponentModel.DataAnnotations;

namespace LostandFoundWEB.Models;

public class ClaimRequest
{
    public int Id { get; set; }

    public int ItemId { get; set; }
    public Item? Item { get; set; }

    public string ClaimantId { get; set; } = "";
    public ApplicationUser? Claimant { get; set; }

    [Required, StringLength(1000), Display(Name = "Proof of ownership")]
    public string ProofDescription { get; set; } = "";

    /// <summary>File name inside PrivateUploads/claims (not publicly served).</summary>
    public string? ProofPhotoPath { get; set; }

    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;

    [StringLength(500)]
    public string? AdminRemarks { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
}
