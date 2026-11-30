using LostandFoundWEB.Models;

namespace LostandFoundWEB.ViewModels;

public class AdminItemListViewModel
{
    public const int PageSize = 15;
    public string? Query { get; set; }
    public ItemStatus? Status { get; set; }
    public ReportType? Type { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public List<Item> Items { get; set; } = new();
}

public class AdminClaimListViewModel
{
    public ClaimStatus? Status { get; set; }
    public List<ClaimRequest> Claims { get; set; } = new();
}

public class UserRowViewModel
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? SchoolId { get; set; }
    public string Role { get; set; } = "";
    public bool IsActive { get; set; }
    public int ReportCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminUserListViewModel
{
    public string? Query { get; set; }
    public string? Role { get; set; }
    public List<UserRowViewModel> Users { get; set; } = new();
}

public class CategoryRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int ItemCount { get; set; }
}

public class ReportFilterViewModel
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public ReportType? Type { get; set; }
    public ItemStatus? Status { get; set; }

    public int TotalItems { get; set; }
    public int LostCount { get; set; }
    public int FoundCount { get; set; }
    public int ClaimedCount { get; set; }
    public int ClaimCount { get; set; }
    public List<Item> Items { get; set; } = new();
}
