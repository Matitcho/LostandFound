using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using LostandFoundWEB.Models;
using LostandFoundWEB.ViewModels;

namespace LostandFoundWEB.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
    {
        _users = users;
        _signIn = signIn;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel m)
    {
        // Self-registration is limited to Student and Staff. Admins promote users from User Management.
        if (m.Role != AppRoles.Student && m.Role != AppRoles.Staff)
            ModelState.AddModelError(nameof(m.Role), "Please select a valid role.");
        if (!ModelState.IsValid) return View(m);

        var user = new ApplicationUser
        {
            UserName = m.Email,
            Email = m.Email,
            FullName = m.FullName.Trim(),
            SchoolId = m.SchoolId.Trim(),
            Department = m.Department?.Trim()
        };
        var result = await _users.CreateAsync(user, m.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }

        await _users.AddToRoleAsync(user, m.Role);
        await _signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = "Welcome! Your account has been created.";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        var user = await _users.FindByEmailAsync(m.Email);
        if (user != null && !user.IsActive)
        {
            ModelState.AddModelError("", "This account has been deactivated. Please contact the administrator.");
            return View(m);
        }

        var result = user == null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await _signIn.PasswordSignInAsync(user, m.Password, m.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(m.ReturnUrl) && Url.IsLocalUrl(m.ReturnUrl)) return Redirect(m.ReturnUrl);
            return RedirectToAction("Index", "Dashboard");
        }

        ModelState.AddModelError("", result.IsLockedOut
            ? "Too many failed attempts. Please try again in a few minutes."
            : "Invalid email or password.");
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}
