using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace LostandFoundWEB.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [StringLength(30)]
    public string? SchoolId { get; set; }

    [StringLength(100)]
    public string? Department { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
