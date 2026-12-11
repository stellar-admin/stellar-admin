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

    public DbSet<PricingRule> PricingRules => Set<PricingRule>();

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

        builder.Entity<PricingRule>(rule =>
        {
            rule.Property(value => value.Name).IsRequired().HasMaxLength(200);
            rule.Property(value => value.Carriers).IsRequired().HasMaxLength(500);
            rule.Property(value => value.Markets).IsRequired().HasMaxLength(500);
            rule.Property(value => value.Options).IsRequired();
            rule.Property(value => value.UserName).IsRequired().HasMaxLength(200);
            rule.Property(value => value.Notes).IsRequired().HasMaxLength(1000);

            rule.HasIndex(value => value.RuleId);
            rule.HasIndex(value => value.DateChanged);
            rule.HasIndex(value => new { value.IsArchive, value.IsDeleted });

            rule.HasData(CreateSeedPricingRules());
        });
    }

    private static PricingRule[] CreateSeedPricingRules()
    {
        var transTasmanRuleId = new Guid("11111111-1111-1111-1111-111111111101");
        var transPacificRuleId = new Guid("11111111-1111-1111-1111-111111111102");
        var europeBaggageRuleId = new Guid("11111111-1111-1111-1111-111111111103");
        var domesticPromoRuleId = new Guid("11111111-1111-1111-1111-111111111104");
        var asiaSportsRuleId = new Guid("11111111-1111-1111-1111-111111111105");
        var retiredWinterRuleId = new Guid("11111111-1111-1111-1111-111111111106");

        return
        [
            // Trans-Tasman Checked Bag (3 versions: 2 archived, 1 active current)
            new PricingRule
            {
                Id = transTasmanRuleId,
                RuleId = transTasmanRuleId,
                Name = "Trans-Tasman Checked Bag",
                Carriers = "NZ QF",
                Markets = "AU NZ",
                Active = true,
                Options =
                    """[{"pieces":1,"weight":23,"amount":45.00,"currency":"AUD","name":"Checked bag"}]""",
                IsArchive = true,
                IsDeleted = false,
                UserName = "alice@voyager.test",
                DateChanged = new DateTime(2026, 1, 10, 9, 0, 0, DateTimeKind.Utc),
                Notes = "Initial launch pricing for Trans-Tasman routes.",
            },
            new PricingRule
            {
                Id = new Guid("22222222-2222-2222-2222-222222222201"),
                RuleId = transTasmanRuleId,
                Name = "Trans-Tasman Checked Bag",
                Carriers = "JQ NZ QF",
                Markets = "AU NZ",
                Active = true,
                Options =
                    """[{"pieces":1,"weight":23,"amount":50.00,"currency":"AUD","name":"Checked bag"},{"pieces":2,"weight":46,"amount":90.00,"currency":"AUD","name":null}]""",
                IsArchive = true,
                IsDeleted = false,
                UserName = "bob@voyager.test",
                DateChanged = new DateTime(2026, 2, 14, 14, 30, 0, DateTimeKind.Utc),
                Notes = "Added JQ and second-bag tier after Q1 carrier review.",
            },
            new PricingRule
            {
                Id = new Guid("33333333-3333-3333-3333-333333333301"),
                RuleId = transTasmanRuleId,
                Name = "Trans-Tasman Checked Bag",
                Carriers = "JQ NZ QF VA",
                Markets = "AU FJ NZ",
                Active = true,
                Options =
                    """[{"pieces":1,"weight":23,"amount":55.00,"currency":"AUD","name":"Checked bag"},{"pieces":2,"weight":46,"amount":95.00,"currency":"AUD","name":"Extra bag"}]""",
                IsArchive = false,
                IsDeleted = false,
                UserName = "alice@voyager.test",
                DateChanged = new DateTime(2026, 3, 2, 8, 15, 0, DateTimeKind.Utc),
                Notes = "Included VA and Fiji market; adjusted peak season tariff.",
            },
            // Trans-Pacific Long-Haul Baggage (2 versions: 1 archived, 1 active current)
            new PricingRule
            {
                Id = transPacificRuleId,
                RuleId = transPacificRuleId,
                Name = "Trans-Pacific Long-Haul Baggage",
                Carriers = "AA QF",
                Markets = "AU US",
                Active = true,
                Options =
                    """[{"pieces":1,"weight":23,"amount":75.00,"currency":"USD","name":"First checked bag"}]""",
                IsArchive = true,
                IsDeleted = false,
                UserName = "carol@voyager.test",
                DateChanged = new DateTime(2026, 1, 20, 11, 0, 0, DateTimeKind.Utc),
                Notes = "Baseline long-haul baggage table.",
            },
            new PricingRule
            {
                Id = new Guid("22222222-2222-2222-2222-222222222202"),
                RuleId = transPacificRuleId,
                Name = "Trans-Pacific Long-Haul Baggage",
                Carriers = "AA QF UA",
                Markets = "AU CA US",
                Active = true,
                Options =
                    """[{"pieces":1,"weight":23,"amount":80.00,"currency":"USD","name":"First checked bag"},{"pieces":2,"weight":46,"amount":150.00,"currency":"USD","name":"Second checked bag"}]""",
                IsArchive = false,
                IsDeleted = false,
                UserName = "carol@voyager.test",
                DateChanged = new DateTime(2026, 3, 5, 16, 45, 0, DateTimeKind.Utc),
                Notes = "Added UA and Canada market with 2-piece option.",
            },
            // Europe Premium Baggage (1 active version)
            new PricingRule
            {
                Id = europeBaggageRuleId,
                RuleId = europeBaggageRuleId,
                Name = "Europe Premium Baggage",
                Carriers = "BA LH QF",
                Markets = "DE FR GB",
                Active = true,
                Options =
                    """[{"pieces":1,"weight":32,"amount":110.00,"currency":"EUR","name":"Heavy bag (32 kg)"}]""",
                IsArchive = false,
                IsDeleted = false,
                UserName = "alice@voyager.test",
                DateChanged = new DateTime(2026, 2, 28, 10, 20, 0, DateTimeKind.Utc),
                Notes = "Initial European heavy-bag rule.",
            },
            // Domestic Winter Promo (2 versions: 1 archived, 1 inactive current)
            new PricingRule
            {
                Id = domesticPromoRuleId,
                RuleId = domesticPromoRuleId,
                Name = "Domestic Winter Baggage Promo",
                Carriers = "JQ QF VA",
                Markets = "AU",
                Active = true,
                Options =
                    """[{"pieces":1,"weight":20,"amount":25.00,"currency":"AUD","name":"Promo bag"}]""",
                IsArchive = true,
                IsDeleted = false,
                UserName = "bob@voyager.test",
                DateChanged = new DateTime(2026, 1, 5, 7, 0, 0, DateTimeKind.Utc),
                Notes = "Launched domestic promo tariff.",
            },
            new PricingRule
            {
                Id = new Guid("22222222-2222-2222-2222-222222222204"),
                RuleId = domesticPromoRuleId,
                Name = "Domestic Winter Baggage Promo",
                Carriers = "JQ QF VA",
                Markets = "AU",
                Active = false,
                Options =
                    """[{"pieces":1,"weight":20,"amount":25.00,"currency":"AUD","name":"Promo bag"}]""",
                IsArchive = false,
                IsDeleted = false,
                UserName = "bob@voyager.test",
                DateChanged = new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc),
                Notes = "Paused promo after campaign end date.",
            },
            // Asia Sports Equipment (1 inactive current version)
            new PricingRule
            {
                Id = asiaSportsRuleId,
                RuleId = asiaSportsRuleId,
                Name = "Asia Sports Equipment",
                Carriers = "JL QF SQ",
                Markets = "JP SG",
                Active = false,
                Options =
                    """[{"pieces":1,"weight":30,"amount":120.00,"currency":"AUD","name":"Ski or surf bag"}]""",
                IsArchive = false,
                IsDeleted = false,
                UserName = "carol@voyager.test",
                DateChanged = new DateTime(2026, 2, 18, 13, 10, 0, DateTimeKind.Utc),
                Notes = "Drafted pending partner sign-off.",
            },
            // Retired Winter Charter (2 versions: 1 archived + 1 deleted tombstone)
            new PricingRule
            {
                Id = retiredWinterRuleId,
                RuleId = retiredWinterRuleId,
                Name = "Retired Charter Baggage",
                Carriers = "QF",
                Markets = "AU NZ",
                Active = true,
                Options =
                    """[{"pieces":1,"weight":23,"amount":40.00,"currency":"AUD","name":"Charter bag"}]""",
                IsArchive = true,
                IsDeleted = false,
                UserName = "alice@voyager.test",
                DateChanged = new DateTime(2026, 1, 12, 8, 0, 0, DateTimeKind.Utc),
                Notes = "Created for seasonal charter program.",
            },
            new PricingRule
            {
                Id = new Guid("22222222-2222-2222-2222-222222222206"),
                RuleId = retiredWinterRuleId,
                Name = "Retired Charter Baggage",
                Carriers = "QF",
                Markets = "AU NZ",
                Active = false,
                Options =
                    """[{"pieces":1,"weight":23,"amount":40.00,"currency":"AUD","name":"Charter bag"}]""",
                IsArchive = false,
                IsDeleted = true,
                UserName = "alice@voyager.test",
                DateChanged = new DateTime(2026, 2, 1, 17, 0, 0, DateTimeKind.Utc),
                Notes = "Charter program discontinued.",
            },
        ];
    }
}
