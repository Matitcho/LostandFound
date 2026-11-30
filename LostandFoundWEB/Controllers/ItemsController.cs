using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using LostandFoundWEB.Data;
using LostandFoundWEB.Models;
using LostandFoundWEB.Services;
using LostandFoundWEB.ViewModels;

namespace LostandFoundWEB.Controllers;

[Authorize]
public class ItemsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IPhotoService _photos;
    private readonly INotificationService _notify;

    public ItemsController(ApplicationDbContext db, UserManager<ApplicationUser> users,
        IPhotoService photos, INotificationService notify)
    {
        _db = db;
        _users = users;
        _photos = photos;
        _notify = notify;
    }

    // ---------- Browse & search ----------
    public async Task<IActionResult> Index(ItemSearchViewModel f)
    {
        var q = _db.Items.AsNoTracking().Include(i => i.Category)
            .Where(i => i.Status == ItemStatus.Approved || i.Status == ItemStatus.Claimed);

        if (!string.IsNullOrWhiteSpace(f.Query))
        {
            var t = f.Query.Trim();
            q = q.Where(i => i.Name.Contains(t) || i.Description.Contains(t));
        }
        if (f.CategoryId.HasValue) q = q.Where(i => i.CategoryId == f.CategoryId.Value);
        if (!string.IsNullOrWhiteSpace(f.Location))
        {
            var loc = f.Location.Trim();
            q = q.Where(i => i.Location.Contains(loc));
        }
        if (f.DateFrom.HasValue) q = q.Where(i => i.DateOccurred >= f.DateFrom.Value.Date);
        if (f.DateTo.HasValue)
        {
            var to = f.DateTo.Value.Date.AddDays(1);
            q = q.Where(i => i.DateOccurred < to);
        }
        if (f.ReportType.HasValue) q = q.Where(i => i.ReportType == f.ReportType.Value);
        if (f.Status.HasValue) q = q.Where(i => i.Status == f.Status.Value);

        f.TotalCount = await q.CountAsync();
        f.TotalPages = Math.Max(1, (int)Math.Ceiling(f.TotalCount / (double)ItemSearchViewModel.PageSize));
        f.Page = Math.Clamp(f.Page, 1, f.TotalPages);
        f.Results = await q.OrderByDescending(i => i.CreatedAt)
            .Skip((f.Page - 1) * ItemSearchViewModel.PageSize).Take(ItemSearchViewModel.PageSize).ToListAsync();
        f.Categories = await CategoryList(f.CategoryId);
        return View(f);
    }

    // ---------- Details & status tracking ----------
    public async Task<IActionResult> Details(int id)
    {
        var item = await _db.Items.Include(i => i.Category).Include(i => i.ReportedBy)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (item == null) return NotFound();

        var uid = _users.GetUserId(User)!;
        var admin = User.IsInRole(AppRoles.Administrator);
        var owner = item.ReportedById == uid;
        var visible = item.Status == ItemStatus.Approved || item.Status == ItemStatus.Claimed;
        if (!visible && !admin && !owner) return NotFound();

        var vm = new ItemDetailsViewModel { Item = item, IsOwner = owner, IsAdmin = admin };
        vm.MyClaim = await _db.ClaimRequests.Where(c => c.ItemId == id && c.ClaimantId == uid)
            .OrderByDescending(c => c.CreatedAt).FirstOrDefaultAsync();
        vm.CanClaim = item.ReportType == ReportType.Found && item.Status == ItemStatus.Approved
            && !owner && !admin && (vm.MyClaim == null || vm.MyClaim.Status == ClaimStatus.Rejected);
        if (admin)
            vm.AllClaims = await _db.ClaimRequests.Include(c => c.Claimant)
                .Where(c => c.ItemId == id).OrderByDescending(c => c.CreatedAt).ToListAsync();
        return View(vm);
    }

    // ---------- Report lost / found ----------
    [HttpGet]
    public async Task<IActionResult> ReportLost() => View("Report", await NewForm(ReportType.Lost));

    [HttpGet]
    public async Task<IActionResult> ReportFound() => View("Report", await NewForm(ReportType.Found));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Report(ItemFormViewModel m)
    {
        var err = _photos.Validate(m.Photo);
        if (err != null) ModelState.AddModelError(nameof(m.Photo), err);
        if (m.DateOccurred.Date > DateTime.Today)
            ModelState.AddModelError(nameof(m.DateOccurred), "The date cannot be in the future.");
        if (!await _db.Categories.AnyAsync(c => c.Id == m.CategoryId))
            ModelState.AddModelError(nameof(m.CategoryId), "Please select a category.");

        if (!ModelState.IsValid)
        {
            m.Categories = await CategoryList(m.CategoryId);
            return View("Report", m);
        }

        var item = new Item
        {
            Name = m.Name.Trim(),
            Description = m.Description.Trim(),
            CategoryId = m.CategoryId,
            Location = m.Location.Trim(),
            DateOccurred = m.DateOccurred.Date,
            StorageLocation = m.ReportType == ReportType.Found ? m.StorageLocation?.Trim() : null,
            ReportType = m.ReportType,
            Status = ItemStatus.PendingReview,
            ReportedById = _users.GetUserId(User)!
        };
        if (m.Photo is { Length: > 0 }) item.PhotoPath = await _photos.SaveItemPhotoAsync(m.Photo);

        _db.Items.Add(item);
        await _db.SaveChangesAsync();

        await _notify.NotifyAdminsAsync(
            $"New {item.ReportType.ToString().ToLower()} report \"{item.Name}\" is awaiting review.",
            Url.Action("Details", "Items", new { id = item.Id }));
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your report was submitted and is awaiting administrator approval.";
        return RedirectToAction(nameof(MyReports));
    }

    // ---------- My reports ----------
    public async Task<IActionResult> MyReports(ItemStatus? status)
    {
        var uid = _users.GetUserId(User)!;
        var q = _db.Items.AsNoTracking().Include(i => i.Category).Where(i => i.ReportedById == uid);
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        return View(new MyReportsViewModel
        {
            Status = status,
            Items = await q.OrderByDescending(i => i.CreatedAt).ToListAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var uid = _users.GetUserId(User);
        var item = await _db.Items.Include(i => i.Claims)
            .FirstOrDefaultAsync(i => i.Id == id && i.ReportedById == uid);
        if (item == null) return NotFound();

        if (item.Status == ItemStatus.Claimed || item.Claims.Any())
        {
            TempData["Error"] = "This report already has claim activity and cannot be deleted.";
            return RedirectToAction(nameof(MyReports));
        }

        _photos.DeleteItemPhoto(item.PhotoPath);
        _db.Items.Remove(item);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Report deleted.";
        return RedirectToAction(nameof(MyReports));
    }

    // ---------- helpers ----------
    private async Task<ItemFormViewModel> NewForm(ReportType type) => new()
    {
        ReportType = type,
        Categories = await CategoryList(null)
    };

    private async Task<IEnumerable<SelectListItem>> CategoryList(int? selected)
    {
        var cats = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return cats.Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == selected));
    }
}
