using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using LostandFoundWEB.Data;
using LostandFoundWEB.Models;
using LostandFoundWEB.Services;
using LostandFoundWEB.ViewModels;

namespace LostandFoundWEB.Controllers;

[Authorize]
public class ClaimsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IPhotoService _photos;
    private readonly INotificationService _notify;

    public ClaimsController(ApplicationDbContext db, UserManager<ApplicationUser> users,
        IPhotoService photos, INotificationService notify)
    {
        _db = db;
        _users = users;
        _photos = photos;
        _notify = notify;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int itemId)
    {
        var (item, error) = await LoadClaimable(itemId);
        if (item == null) return NotFound();
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Details", "Items", new { id = itemId });
        }
        return View(new ClaimFormViewModel { ItemId = item.Id, ItemName = item.Name, ItemPhoto = item.PhotoPath });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClaimFormViewModel m)
    {
        var (item, error) = await LoadClaimable(m.ItemId);
        if (item == null) return NotFound();
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Details", "Items", new { id = m.ItemId });
        }

        var photoErr = _photos.Validate(m.ProofPhoto);
        if (photoErr != null) ModelState.AddModelError(nameof(m.ProofPhoto), photoErr);
        if (!ModelState.IsValid)
        {
            m.ItemName = item.Name;
            m.ItemPhoto = item.PhotoPath;
            return View(m);
        }

        var claim = new ClaimRequest
        {
            ItemId = item.Id,
            ClaimantId = _users.GetUserId(User)!,
            ProofDescription = m.ProofDescription.Trim()
        };
        if (m.ProofPhoto is { Length: > 0 }) claim.ProofPhotoPath = await _photos.SaveProofAsync(m.ProofPhoto);

        _db.ClaimRequests.Add(claim);
        await _db.SaveChangesAsync();

        await _notify.NotifyAdminsAsync($"A new claim was submitted for \"{item.Name}\".",
            Url.Action("ClaimDetails", "Admin", new { id = claim.Id }));
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your claim request was submitted. You will be notified once it is reviewed.";
        return RedirectToAction(nameof(MyClaims));
    }

    public async Task<IActionResult> MyClaims()
    {
        var uid = _users.GetUserId(User)!;
        var claims = await _db.ClaimRequests.AsNoTracking().Include(c => c.Item)
            .Where(c => c.ClaimantId == uid).OrderByDescending(c => c.CreatedAt).ToListAsync();
        return View(claims);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var uid = _users.GetUserId(User);
        var claim = await _db.ClaimRequests
            .FirstOrDefaultAsync(c => c.Id == id && c.ClaimantId == uid && c.Status == ClaimStatus.Pending);
        if (claim == null) return NotFound();

        _photos.DeleteProof(claim.ProofPhotoPath);
        _db.ClaimRequests.Remove(claim);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Claim request cancelled.";
        return RedirectToAction(nameof(MyClaims));
    }

    /// <summary>Serves a proof photo only to the claimant and administrators.</summary>
    public async Task<IActionResult> Proof(int id)
    {
        var claim = await _db.ClaimRequests.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (claim == null || string.IsNullOrEmpty(claim.ProofPhotoPath)) return NotFound();
        if (!User.IsInRole(AppRoles.Administrator) && claim.ClaimantId != _users.GetUserId(User)) return Forbid();

        var path = _photos.GetProofPath(claim.ProofPhotoPath);
        if (path == null) return NotFound();
        new FileExtensionContentTypeProvider().TryGetContentType(path, out var type);
        return PhysicalFile(path, type ?? "application/octet-stream");
    }

    private async Task<(Item? item, string? error)> LoadClaimable(int itemId)
    {
        var item = await _db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == itemId);
        if (item == null) return (null, null);

        var uid = _users.GetUserId(User)!;
        if (User.IsInRole(AppRoles.Administrator)) return (item, "Administrators review claims; they cannot submit them.");
        if (item.ReportType != ReportType.Found) return (item, "Only found items can be claimed.");
        if (item.Status != ItemStatus.Approved) return (item, "This item is no longer available for claims.");
        if (item.ReportedById == uid) return (item, "You cannot claim an item you reported as found.");

        var existing = await _db.ClaimRequests.AnyAsync(c => c.ItemId == itemId && c.ClaimantId == uid
            && (c.Status == ClaimStatus.Pending || c.Status == ClaimStatus.Approved));
        if (existing) return (item, "You already have an active claim for this item.");
        return (item, null);
    }
}
