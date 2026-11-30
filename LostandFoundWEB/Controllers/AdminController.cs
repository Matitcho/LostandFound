using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LostandFoundWEB.Data;
using LostandFoundWEB.Models;
using LostandFoundWEB.Services;
using LostandFoundWEB.ViewModels;

namespace LostandFoundWEB.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IPhotoService _photos;
    private readonly INotificationService _notify;

    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> users,
        IPhotoService photos, INotificationService notify)
    {
        _db = db;
        _users = users;
        _photos = photos;
        _notify = notify;
    }

    // ================= Dashboard =================
    public async Task<IActionResult> Index()
    {
        var items = _db.Items.AsNoTracking();
        var vm = new AdminDashboardViewModel
        {
            TotalUsers = await _users.Users.CountAsync(),
            TotalItems = await items.CountAsync(),
            LostItems = await items.CountAsync(i => i.ReportType == ReportType.Lost),
            FoundItems = await items.CountAsync(i => i.ReportType == ReportType.Found),
            PendingItems = await items.CountAsync(i => i.Status == ItemStatus.PendingReview),
            ApprovedItems = await items.CountAsync(i => i.Status == ItemStatus.Approved),
            ClaimedItems = await items.CountAsync(i => i.Status == ItemStatus.Claimed),
            RejectedItems = await items.CountAsync(i => i.Status == ItemStatus.Rejected),
            PendingClaims = await _db.ClaimRequests.CountAsync(c => c.Status == ClaimStatus.Pending),
            RecentPending = await items.Include(i => i.Category).Include(i => i.ReportedBy)
                .Where(i => i.Status == ItemStatus.PendingReview)
                .OrderByDescending(i => i.CreatedAt).Take(5).ToListAsync(),
            RecentClaims = await _db.ClaimRequests.AsNoTracking().Include(c => c.Item).Include(c => c.Claimant)
                .Where(c => c.Status == ClaimStatus.Pending)
                .OrderByDescending(c => c.CreatedAt).Take(5).ToListAsync()
        };

        var byCategory = await items.GroupBy(i => i.Category!.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync();
        vm.CategoryLabels = byCategory.Select(x => x.Name).ToList();
        vm.CategoryCounts = byCategory.Select(x => x.Count).ToList();

        var start = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(-5);
        var recent = await items.Where(i => i.CreatedAt >= start)
            .Select(i => new { i.CreatedAt, i.ReportType }).ToListAsync();
        for (var m = 0; m < 6; m++)
        {
            var from = start.AddMonths(m);
            var to = from.AddMonths(1);
            vm.MonthLabels.Add(from.ToString("MMM yyyy"));
            vm.LostByMonth.Add(recent.Count(r => r.ReportType == ReportType.Lost && r.CreatedAt >= from && r.CreatedAt < to));
            vm.FoundByMonth.Add(recent.Count(r => r.ReportType == ReportType.Found && r.CreatedAt >= from && r.CreatedAt < to));
        }
        return View(vm);
    }

    // ================= Item management =================
    public async Task<IActionResult> Items(AdminItemListViewModel f)
    {
        var q = _db.Items.AsNoTracking().Include(i => i.Category).Include(i => i.ReportedBy).AsQueryable();
        if (f.Status.HasValue) q = q.Where(i => i.Status == f.Status.Value);
        if (f.Type.HasValue) q = q.Where(i => i.ReportType == f.Type.Value);
        if (!string.IsNullOrWhiteSpace(f.Query))
        {
            var t = f.Query.Trim();
            q = q.Where(i => i.Name.Contains(t) || i.Location.Contains(t) || i.ReportedBy!.FullName.Contains(t));
        }

        var total = await q.CountAsync();
        f.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)AdminItemListViewModel.PageSize));
        f.Page = Math.Clamp(f.Page, 1, f.TotalPages);
        f.Items = await q.OrderBy(i => i.Status == ItemStatus.PendingReview ? 0 : 1)
            .ThenByDescending(i => i.CreatedAt)
            .Skip((f.Page - 1) * AdminItemListViewModel.PageSize).Take(AdminItemListViewModel.PageSize).ToListAsync();
        return View(f);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewItem(int id, bool approve, string? remarks)
    {
        var item = await _db.Items.FindAsync(id);
        if (item == null) return NotFound();

        if (item.Status != ItemStatus.PendingReview)
        {
            TempData["Error"] = "This report has already been reviewed.";
            return RedirectToAction("Details", "Items", new { id });
        }
        if (!approve && string.IsNullOrWhiteSpace(remarks))
        {
            TempData["Error"] = "Please provide a reason when rejecting a report.";
            return RedirectToAction("Details", "Items", new { id });
        }

        item.Status = approve ? ItemStatus.Approved : ItemStatus.Rejected;
        item.AdminRemarks = remarks?.Trim();
        item.ReviewedAt = DateTime.UtcNow;

        var link = Url.Action("Details", "Items", new { id });
        _notify.Notify(item.ReportedById,
            approve ? $"Your report \"{item.Name}\" was approved and is now visible to everyone."
                    : $"Your report \"{item.Name}\" was rejected. Reason: {item.AdminRemarks}", link);
        await _db.SaveChangesAsync();

        TempData["Success"] = approve ? "Report approved." : "Report rejected.";
        return RedirectToAction(nameof(Items), new { status = ItemStatus.PendingReview });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteItem(int id)
    {
        var item = await _db.Items.Include(i => i.Claims).FirstOrDefaultAsync(i => i.Id == id);
        if (item == null) return NotFound();

        foreach (var c in item.Claims) _photos.DeleteProof(c.ProofPhotoPath);
        _photos.DeleteItemPhoto(item.PhotoPath);
        _notify.Notify(item.ReportedById, $"Your report \"{item.Name}\" was removed by an administrator.");
        _db.Items.Remove(item);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Item deleted.";
        return RedirectToAction(nameof(Items));
    }

    // ================= Claims =================
    public async Task<IActionResult> Claims(ClaimStatus? status)
    {
        var q = _db.ClaimRequests.AsNoTracking().Include(c => c.Item).Include(c => c.Claimant).AsQueryable();
        if (status.HasValue) q = q.Where(c => c.Status == status.Value);
        return View(new AdminClaimListViewModel
        {
            Status = status,
            Claims = await q.OrderBy(c => c.Status == ClaimStatus.Pending ? 0 : 1)
                .ThenByDescending(c => c.CreatedAt).Take(200).ToListAsync()
        });
    }

    public async Task<IActionResult> ClaimDetails(int id)
    {
        var claim = await _db.ClaimRequests.Include(c => c.Item).ThenInclude(i => i!.Category)
            .Include(c => c.Item).ThenInclude(i => i!.ReportedBy)
            .Include(c => c.Claimant).FirstOrDefaultAsync(c => c.Id == id);
        return claim == null ? NotFound() : View(claim);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewClaim(int id, bool approve, string? remarks)
    {
        var claim = await _db.ClaimRequests.Include(c => c.Item).FirstOrDefaultAsync(c => c.Id == id);
        if (claim?.Item == null) return NotFound();

        if (claim.Status != ClaimStatus.Pending)
        {
            TempData["Error"] = "This claim has already been reviewed.";
            return RedirectToAction(nameof(ClaimDetails), new { id });
        }
        if (!approve && string.IsNullOrWhiteSpace(remarks))
        {
            TempData["Error"] = "Please provide a reason when rejecting a claim.";
            return RedirectToAction(nameof(ClaimDetails), new { id });
        }

        var item = claim.Item;
        var link = Url.Action("MyClaims", "Claims");
        claim.AdminRemarks = remarks?.Trim();
        claim.ReviewedAt = DateTime.UtcNow;

        if (approve)
        {
            if (item.Status != ItemStatus.Approved)
            {
                TempData["Error"] = "This item is no longer available (already claimed or removed).";
                return RedirectToAction(nameof(ClaimDetails), new { id });
            }

            claim.Status = ClaimStatus.Approved;
            item.Status = ItemStatus.Claimed;

            var others = await _db.ClaimRequests
                .Where(c => c.ItemId == item.Id && c.Id != id && c.Status == ClaimStatus.Pending).ToListAsync();
            foreach (var o in others)
            {
                o.Status = ClaimStatus.Rejected;
                o.ReviewedAt = DateTime.UtcNow;
                o.AdminRemarks = "The item was released to another verified claimant.";
                _notify.Notify(o.ClaimantId, $"Your claim for \"{item.Name}\" was not approved: the item was released to another claimant.", link);
            }

            var where = string.IsNullOrWhiteSpace(item.StorageLocation) ? "the Lost & Found office" : item.StorageLocation;
            _notify.Notify(claim.ClaimantId,
                $"Your claim for \"{item.Name}\" was approved. Please pick it up at {where} and bring your school ID.", link);
            _notify.Notify(item.ReportedById, $"The item you found, \"{item.Name}\", has been claimed by its owner. Thank you!",
                Url.Action("Details", "Items", new { id = item.Id }));
        }
        else
        {
            claim.Status = ClaimStatus.Rejected;
            _notify.Notify(claim.ClaimantId,
                $"Your claim for \"{item.Name}\" was rejected. Reason: {claim.AdminRemarks}", link);
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = approve ? "Claim approved. The item is now marked as claimed." : "Claim rejected.";
        return RedirectToAction(nameof(Claims), new { status = ClaimStatus.Pending });
    }

    // ================= Users =================
    public async Task<IActionResult> Users(string? q, string? role)
    {
        var query = _users.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim();
            query = query.Where(u => u.FullName.Contains(t) || u.Email!.Contains(t) || (u.SchoolId != null && u.SchoolId.Contains(t)));
        }

        var list = await query.OrderBy(u => u.FullName).Take(300).ToListAsync();
        var roleMap = (await (from ur in _db.UserRoles
                              join r in _db.Roles on ur.RoleId equals r.Id
                              select new { ur.UserId, r.Name }).ToListAsync())
            .ToDictionary(x => x.UserId, x => x.Name ?? "");
        var counts = (await _db.Items.GroupBy(i => i.ReportedById)
            .Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync())
            .ToDictionary(x => x.Id, x => x.N);

        var rows = list.Select(u => new UserRowViewModel
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? "",
            SchoolId = u.SchoolId,
            Role = roleMap.GetValueOrDefault(u.Id, "-"),
            IsActive = u.IsActive,
            ReportCount = counts.GetValueOrDefault(u.Id),
            CreatedAt = u.CreatedAt
        });
        if (!string.IsNullOrEmpty(role)) rows = rows.Where(r => r.Role == role);

        return View(new AdminUserListViewModel { Query = q, Role = role, Users = rows.ToList() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(string id)
    {
        if (id == _users.GetUserId(User))
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Users));
        }
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        user.IsActive = !user.IsActive;
        await _users.UpdateAsync(user);
        await _users.UpdateSecurityStampAsync(user); // forces sign-out of existing sessions
        TempData["Success"] = $"{user.FullName} was {(user.IsActive ? "activated" : "deactivated")}.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string id, string role)
    {
        if (!AppRoles.All.Contains(role)) return BadRequest();
        if (id == _users.GetUserId(User))
        {
            TempData["Error"] = "You cannot change your own role.";
            return RedirectToAction(nameof(Users));
        }
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        var current = await _users.GetRolesAsync(user);
        await _users.RemoveFromRolesAsync(user, current);
        await _users.AddToRoleAsync(user, role);
        await _users.UpdateSecurityStampAsync(user);
        TempData["Success"] = $"{user.FullName} is now a {role}.";
        return RedirectToAction(nameof(Users));
    }

    // ================= Categories =================
    public async Task<IActionResult> Categories()
    {
        var rows = await _db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new CategoryRowViewModel { Id = c.Id, Name = c.Name, ItemCount = c.Items.Count }).ToListAsync();
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length is 0 or > 60) TempData["Error"] = "Enter a category name (up to 60 characters).";
        else if (await _db.Categories.AnyAsync(c => c.Name == name)) TempData["Error"] = "That category already exists.";
        else
        {
            _db.Categories.Add(new Category { Name = name });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Category added.";
        }
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var cat = await _db.Categories.Include(c => c.Items).FirstOrDefaultAsync(c => c.Id == id);
        if (cat == null) return NotFound();
        if (cat.Items.Any()) TempData["Error"] = "Categories that are in use cannot be deleted.";
        else
        {
            _db.Categories.Remove(cat);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Category deleted.";
        }
        return RedirectToAction(nameof(Categories));
    }

    // ================= Reports & exports =================
    public async Task<IActionResult> Reports(ReportFilterViewModel f)
    {
        var q = FilterItems(f);
        f.TotalItems = await q.CountAsync();
        f.LostCount = await q.CountAsync(i => i.ReportType == ReportType.Lost);
        f.FoundCount = await q.CountAsync(i => i.ReportType == ReportType.Found);
        f.ClaimedCount = await q.CountAsync(i => i.Status == ItemStatus.Claimed);
        f.ClaimCount = await FilterClaims(f).CountAsync();
        f.Items = await q.Include(i => i.Category).Include(i => i.ReportedBy)
            .OrderByDescending(i => i.CreatedAt).Take(100).ToListAsync();
        return View(f);
    }

    public async Task<IActionResult> ExportItems(ReportFilterViewModel f)
    {
        var rows = await FilterItems(f).Include(i => i.Category).Include(i => i.ReportedBy)
            .OrderByDescending(i => i.CreatedAt).ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine(Csv("ID", "Type", "Item", "Category", "Description", "Location", "Date", "Kept At",
            "Status", "Reported By", "Reporter ID", "Submitted", "Reviewed", "Admin Remarks"));
        foreach (var i in rows)
            sb.AppendLine(Csv(i.Id, i.ReportType, i.Name, i.Category?.Name, i.Description, i.Location,
                i.DateOccurred.ToString("yyyy-MM-dd"), i.StorageLocation, i.Status, i.ReportedBy?.FullName,
                i.ReportedBy?.SchoolId, i.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                i.ReviewedAt?.ToString("yyyy-MM-dd HH:mm"), i.AdminRemarks));
        return CsvFile(sb, "items-report");
    }

    public async Task<IActionResult> ExportClaims(ReportFilterViewModel f)
    {
        var rows = await FilterClaims(f).Include(c => c.Item).Include(c => c.Claimant)
            .OrderByDescending(c => c.CreatedAt).ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine(Csv("Claim ID", "Item", "Item Type", "Claimant", "Claimant ID", "Proof", "Status",
            "Submitted", "Reviewed", "Admin Remarks"));
        foreach (var c in rows)
            sb.AppendLine(Csv(c.Id, c.Item?.Name, c.Item?.ReportType, c.Claimant?.FullName, c.Claimant?.SchoolId,
                c.ProofDescription, c.Status, c.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                c.ReviewedAt?.ToString("yyyy-MM-dd HH:mm"), c.AdminRemarks));
        return CsvFile(sb, "claims-report");
    }

    private IQueryable<Item> FilterItems(ReportFilterViewModel f)
    {
        var q = _db.Items.AsNoTracking().AsQueryable();
        if (f.From.HasValue) q = q.Where(i => i.CreatedAt >= f.From.Value.Date);
        if (f.To.HasValue) { var to = f.To.Value.Date.AddDays(1); q = q.Where(i => i.CreatedAt < to); }
        if (f.Type.HasValue) q = q.Where(i => i.ReportType == f.Type.Value);
        if (f.Status.HasValue) q = q.Where(i => i.Status == f.Status.Value);
        return q;
    }

    private IQueryable<ClaimRequest> FilterClaims(ReportFilterViewModel f)
    {
        var q = _db.ClaimRequests.AsNoTracking().AsQueryable();
        if (f.From.HasValue) q = q.Where(c => c.CreatedAt >= f.From.Value.Date);
        if (f.To.HasValue) { var to = f.To.Value.Date.AddDays(1); q = q.Where(c => c.CreatedAt < to); }
        return q;
    }

    private static string Csv(params object?[] cols) => string.Join(",", cols.Select(c =>
    {
        var s = c?.ToString() ?? "";
        if (s.Length > 0 && "=+-@\t\r".Contains(s[0])) s = "'" + s; // neutralise spreadsheet formulas
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }));

    private FileContentResult CsvFile(StringBuilder sb, string name)
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"{name}-{DateTime.Now:yyyyMMdd-HHmm}.csv");
    }
}
