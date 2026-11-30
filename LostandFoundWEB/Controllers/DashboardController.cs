using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LostandFoundWEB.Data;
using LostandFoundWEB.Models;
using LostandFoundWEB.ViewModels;

namespace LostandFoundWEB.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(AppRoles.Administrator)) return RedirectToAction("Index", "Admin");

        var uid = _users.GetUserId(User)!;
        var mine = _db.Items.AsNoTracking().Where(i => i.ReportedById == uid);
        var claims = _db.ClaimRequests.AsNoTracking().Where(c => c.ClaimantId == uid);

        var vm = new UserDashboardViewModel
        {
            TotalReports = await mine.CountAsync(),
            PendingReports = await mine.CountAsync(i => i.Status == ItemStatus.PendingReview),
            ActiveReports = await mine.CountAsync(i => i.Status == ItemStatus.Approved),
            ClaimedReports = await mine.CountAsync(i => i.Status == ItemStatus.Claimed),
            PendingClaims = await claims.CountAsync(c => c.Status == ClaimStatus.Pending),
            ApprovedClaims = await claims.CountAsync(c => c.Status == ClaimStatus.Approved),
            MyRecentReports = await mine.Include(i => i.Category)
                .OrderByDescending(i => i.CreatedAt).Take(5).ToListAsync(),
            RecentFound = await _db.Items.AsNoTracking().Include(i => i.Category)
                .Where(i => i.Status == ItemStatus.Approved && i.ReportType == ReportType.Found && i.ReportedById != uid)
                .OrderByDescending(i => i.CreatedAt).Take(6).ToListAsync(),
            Notifications = await _db.Notifications.AsNoTracking().Where(n => n.UserId == uid)
                .OrderByDescending(n => n.CreatedAt).Take(5).ToListAsync()
        };

        return View(User.IsInRole(AppRoles.Staff) ? "Staff" : "Student", vm);
    }
}
