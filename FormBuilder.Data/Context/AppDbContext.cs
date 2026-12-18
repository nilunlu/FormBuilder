using FormBuilder.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace FormBuilder.Data.Context;

public sealed class AppDbContext : IdentityDbContext<AppUser, IdentityRole<int>, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Form> Forms => Set<Form>();
    public DbSet<FormResponse> FormResponses => Set<FormResponse>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Form>().HasIndex(x => x.Slug).IsUnique();
        modelBuilder.Entity<Form>().Property(x => x.Title).HasMaxLength(160);
        modelBuilder.Entity<Form>().Property(x => x.Slug).HasMaxLength(80);
        modelBuilder.Entity<Form>().HasOne(x => x.CreatedBy).WithMany(x => x.Forms)
            .HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<FormResponse>().HasOne(x => x.Form).WithMany(x => x.Responses)
            .HasForeignKey(x => x.FormId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<FormResponse>().HasOne(x => x.User).WithMany(x => x.Responses)
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<FormResponse>().HasIndex(x => new { x.FormId, x.UserId });
    }
}
