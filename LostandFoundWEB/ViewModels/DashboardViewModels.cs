using LostandFoundWEB.Models;

namespace LostandFoundWEB.ViewModels;

public class HomeViewModel
{
    public int ActiveItems { get; set; }
    public int ReturnedItems { get; set; }
    public List<Item> Recent { get; set; } = new();
}

public class UserDashboardViewModel
{
    public int TotalReports { get; set; }
    public int PendingReports { get; set; }
    public int ActiveReports { get; set; }
    public int ClaimedReports { get; set; }
    public int PendingClaims { get; set; }
    public int ApprovedClaims { get; set; }
    public List<Item> MyRecentReports { get; set; } = new();
    public List<Item> RecentFound { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalItems { get; set; }
    public int LostItems { get; set; }
    public int FoundItems { get; set; }
    public int PendingItems { get; set; }
    public int ApprovedItems { get; set; }
    public int ClaimedItems { get; set; }
    public int RejectedItems { get; set; }
    public int PendingClaims { get; set; }
    public double ReturnRate => TotalItems == 0 ? 0 : Math.Round(100.0 * ClaimedItems / TotalItems, 1);

    public List<Item> RecentPending { get; set; } = new();
    public List<ClaimRequest> RecentClaims { get; set; } = new();

    public List<string> CategoryLabels { get; set; } = new();
    public List<int> CategoryCounts { get; set; } = new();
    public List<string> MonthLabels { get; set; } = new();
    public List<int> LostByMonth { get; set; } = new();
    public List<int> FoundByMonth { get; set; } = new();
}
