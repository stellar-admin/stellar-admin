using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AdminPlayground.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<AncillariesSetting> AncillariesSettings => Set<AncillariesSetting>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Tag> Tags => Set<Tag>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AncillariesSetting>(setting =>
        {
            setting.Property(value => value.Provider).IsRequired().HasMaxLength(100);
            setting.Property(value => value.Domain).IsRequired().HasMaxLength(200);
            setting.HasData(
                new AncillariesSetting
                {
                    Id = 1,
                    Provider = "Alpha",
                    Domain = "AU NZ",
                },
                new AncillariesSetting
                {
                    Id = 2,
                    Provider = "Beta",
                    Domain = "US CA",
                },
                new AncillariesSetting
                {
                    Id = 3,
                    Provider = "Alpha",
                    Domain = "JP",
                }
            );
        });

        builder.Entity<Department>(department =>
        {
            department.Property(value => value.Name).IsRequired().HasMaxLength(200);
        });

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(value => value.FirstName).IsRequired().HasMaxLength(100);
            user.Property(value => value.LastName).IsRequired().HasMaxLength(100);
            user.Property(value => value.PreferredLanguage).HasMaxLength(35);
            user.Property(value => value.TimeZoneId).HasMaxLength(35);

            user.HasOne(value => value.Department)
                .WithMany(department => department.Users)
                .HasForeignKey(value => value.DepartmentId);

            // The same join table and foreign keys Identity maps, so the database doesn't change
            user.HasMany(value => value.Roles)
                .WithMany()
                .UsingEntity<IdentityUserRole<string>>(
                    userRole =>
                        userRole
                            .HasOne<ApplicationRole>()
                            .WithMany()
                            .HasForeignKey(value => value.RoleId),
                    userRole =>
                        userRole
                            .HasOne<ApplicationUser>()
                            .WithMany()
                            .HasForeignKey(value => value.UserId)
                );
        });

        builder.Entity<ApplicationRole>(role =>
        {
            role.Property(value => value.Description).HasMaxLength(200);
        });

        builder.Entity<Tag>(tag =>
        {
            tag.Property(value => value.Name).IsRequired().HasMaxLength(50);
            tag.HasIndex(value => value.Name).IsUnique();
            tag.HasData(
                new Tag { Id = 1, Name = "New" },
                new Tag { Id = 2, Name = "Bestseller" },
                new Tag { Id = 3, Name = "Clearance" },
                new Tag { Id = 4, Name = "Eco-friendly" }
            );
        });

        builder.Entity<Product>().OwnsOne(product => product.Details);

        // Store this demo's two-decimal prices as cents so SQLite can order them exactly.
        builder
            .Entity<Product>()
            .Property(product => product.Price)
            .HasConversion(price => (long)(price * 100m), cents => cents / 100m);
    }
}
