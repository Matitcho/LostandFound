using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using LostandFoundWEB.Models;

namespace LostandFoundWEB.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<ClaimRequest> ClaimRequests => Set<ClaimRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Category>().HasIndex(c => c.Name).IsUnique();

        b.Entity<Item>(e =>
        {
            e.HasOne(i => i.Category).WithMany(c => c.Items)
                .HasForeignKey(i => i.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(i => i.ReportedBy).WithMany()
                .HasForeignKey(i => i.ReportedById).OnDelete(DeleteBehavior.Restrict);
            e.Property(i => i.ReportType).HasConversion<string>().HasMaxLength(10);
            e.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(i => new { i.Status, i.ReportType });
        });

        b.Entity<ClaimRequest>(e =>
        {
            e.HasOne(c => c.Item).WithMany(i => i.Claims)
                .HasForeignKey(c => c.ItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Claimant).WithMany()
                .HasForeignKey(c => c.ClaimantId).OnDelete(DeleteBehavior.Restrict);
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Notification>(e =>
        {
            e.HasOne(n => n.User).WithMany()
                .HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(n => new { n.UserId, n.IsRead });
        });
    }
}
