using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LostandFoundWEB.Data;
using LostandFoundWEB.Models;
using LostandFoundWEB.ViewModels;

namespace LostandFoundWEB.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            ActiveItems = await _db.Items.CountAsync(i => i.Status == ItemStatus.Approved),
            ReturnedItems = await _db.Items.CountAsync(i => i.Status == ItemStatus.Claimed)
        };

        // Item listings are only shown to signed-in users.
        if (User.Identity?.IsAuthenticated == true)
        {
            vm.Recent = await _db.Items.AsNoTracking().Include(i => i.Category)
                .Where(i => i.Status == ItemStatus.Approved)
                .OrderByDescending(i => i.CreatedAt).Take(6).ToListAsync();
        }
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
