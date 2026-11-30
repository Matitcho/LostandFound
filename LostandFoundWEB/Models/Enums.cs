namespace LostandFoundWEB.Models;

public static class AppRoles
{
    public const string Student = "Student";
    public const string Staff = "Staff";
    public const string Administrator = "Administrator";
    public static readonly string[] All = { Student, Staff, Administrator };
}

public enum ReportType { Lost, Found }

public enum ItemStatus { PendingReview, Approved, Claimed, Rejected }

public enum ClaimStatus { Pending, Approved, Rejected }
