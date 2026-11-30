using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LostandFoundWEB.Models;

namespace LostandFoundWEB.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var cfg = sp.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        foreach (var role in AppRoles.All)
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        var email = cfg["SeedAdmin:Email"] ?? "admin@school.edu";
        var password = cfg["SeedAdmin:Password"] ?? "Admin@12345";
        if (await users.FindByEmailAsync(email) == null)
        {
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "System Administrator"
            };
            var result = await users.CreateAsync(admin, password);
            if (result.Succeeded) await users.AddToRoleAsync(admin, AppRoles.Administrator);
        }

        if (!await db.Categories.AnyAsync())
        {
            var names = new[]
            {
                "Electronics", "Clothing & Uniforms", "Books & Stationery", "Bags & Backpacks",
                "Water Bottles & Lunchboxes", "ID Cards & Documents", "Keys", "Jewelry & Accessories",
                "Sports Equipment", "Other"
            };
            db.Categories.AddRange(names.Select(n => new Category { Name = n }));
            await db.SaveChangesAsync();
        }
    }
}
