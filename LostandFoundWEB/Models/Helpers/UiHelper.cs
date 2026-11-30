using LostandFoundWEB.Models;

namespace LostandFoundWEB.Helpers;

public static class UiHelper
{
    public static string Badge(ItemStatus s) => s switch
    {
        ItemStatus.PendingReview => "bg-warning text-dark",
        ItemStatus.Approved => "bg-success",
        ItemStatus.Claimed => "bg-primary",
        ItemStatus.Rejected => "bg-danger",
        _ => "bg-secondary"
    };

    public static string Label(ItemStatus s) => s switch
    {
        ItemStatus.PendingReview => "Pending Review",
        ItemStatus.Approved => "Active",
        ItemStatus.Claimed => "Claimed",
        ItemStatus.Rejected => "Rejected",
        _ => s.ToString()
    };

    public static string Badge(ClaimStatus s) => s switch
    {
        ClaimStatus.Pending => "bg-warning text-dark",
        ClaimStatus.Approved => "bg-success",
        ClaimStatus.Rejected => "bg-danger",
        _ => "bg-secondary"
    };

    public static string TypeBadge(ReportType t) => t == ReportType.Lost ? "bg-danger" : "bg-info text-dark";

    public static string When(DateTime utc) => utc.ToLocalTime().ToString("MMM d, yyyy h:mm tt");
}
