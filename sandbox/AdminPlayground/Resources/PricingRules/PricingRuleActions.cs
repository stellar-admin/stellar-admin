using System.ComponentModel.DataAnnotations;
using AdminPlayground.Data;
using Microsoft.EntityFrameworkCore;
using StellarAdmin.Resources;

namespace AdminPlayground.Resources.PricingRules;

public sealed class ArchivePricingRuleInput
{
    [Required(ErrorMessage = "Please enter a reason for archiving this pricing rule.")]
    [MaxLength(500)]
    public string Notes { get; set; } = string.Empty;
}

public sealed class ArchivePricingRuleHandler(ApplicationDbContext db)
    : IRecordActionHandler<PricingRule, ArchivePricingRuleInput>
{
    public async Task<ResourceActionResult> ExecuteAsync(
        RecordActionContext<ArchivePricingRuleInput> context,
        CancellationToken cancellationToken = default
    )
    {
        var current = await PricingRuleActionHelpers.FindCurrentRuleAsync(
            db,
            context.Key,
            cancellationToken
        );
        if (current is null)
        {
            return ResourceActionResult.NotFound();
        }

        var notes = context.Input.Notes.Trim();
        if (string.IsNullOrWhiteSpace(notes))
        {
            return ResourceActionResult.ValidationFailed(
                nameof(ArchivePricingRuleInput.Notes),
                "Please enter a reason for archiving this pricing rule."
            );
        }

        current.IsArchive = true;
        db.PricingRules.Add(
            new PricingRule
            {
                Id = Guid.NewGuid(),
                RuleId = current.RuleId,
                Name = current.Name,
                Carriers = current.Carriers,
                Markets = current.Markets,
                Active = current.Active,
                Options = current.Options,
                IsArchive = false,
                IsDeleted = true,
                UserName = PricingRuleActionHelpers.GetUserName(context.User),
                DateChanged = DateTime.UtcNow,
                Notes = notes,
            }
        );

        await db.SaveChangesAsync(cancellationToken);

        return ResourceActionResult.RedirectToIndex("Pricing rule archived.");
    }
}

public sealed class DeactivatePricingRuleHandler(
    ApplicationDbContext db,
    LinkGenerator linkGenerator,
    IHttpContextAccessor httpContextAccessor
) : IRecordActionHandler<PricingRule>
{
    public Task<ResourceActionResult> ExecuteAsync(
        RecordActionContext context,
        CancellationToken cancellationToken = default
    ) =>
        PricingRuleActionHelpers.ToggleActiveAsync(
            db,
            linkGenerator,
            httpContextAccessor,
            context,
            active: false,
            notes: "Deactivated via admin panel.",
            message: "Pricing rule deactivated.",
            cancellationToken
        );
}

public sealed class ActivatePricingRuleHandler(
    ApplicationDbContext db,
    LinkGenerator linkGenerator,
    IHttpContextAccessor httpContextAccessor
) : IRecordActionHandler<PricingRule>
{
    public Task<ResourceActionResult> ExecuteAsync(
        RecordActionContext context,
        CancellationToken cancellationToken = default
    ) =>
        PricingRuleActionHelpers.ToggleActiveAsync(
            db,
            linkGenerator,
            httpContextAccessor,
            context,
            active: true,
            notes: "Activated via admin panel.",
            message: "Pricing rule activated.",
            cancellationToken
        );
}

public sealed class DuplicatePricingRuleHandler(
    ApplicationDbContext db,
    LinkGenerator linkGenerator
) : IRecordActionHandler<PricingRule>
{
    public async Task<ResourceActionResult> ExecuteAsync(
        RecordActionContext context,
        CancellationToken cancellationToken = default
    )
    {
        var current = await PricingRuleActionHelpers.FindCurrentRuleAsync(
            db,
            context.Key,
            cancellationToken
        );
        if (current is null)
        {
            return ResourceActionResult.NotFound();
        }

        var copyName = await PricingRuleActionHelpers.BuildUniqueCopyNameAsync(
            db,
            current.Name,
            cancellationToken
        );
        var copyId = Guid.NewGuid();
        var copy = new PricingRule
        {
            Id = copyId,
            RuleId = copyId,
            Name = copyName,
            Carriers = current.Carriers,
            Markets = current.Markets,
            Active = false,
            Options = current.Options,
            IsArchive = false,
            IsDeleted = false,
            UserName = PricingRuleActionHelpers.GetUserName(context.User),
            DateChanged = DateTime.UtcNow,
            Notes = $"Duplicated from \"{current.Name}\".",
        };

        db.PricingRules.Add(copy);
        await db.SaveChangesAsync(cancellationToken);

        var editUrl =
            linkGenerator.GetPathByAction(
                action: "Edit",
                controller: "pricing-rules",
                values: new { area = "StellarAdmin", id = copy.Id }
            ) ?? $"/stellaradmin/pricing-rules/edit/{copy.Id}";

        return ResourceActionResult.Redirect(editUrl, "Pricing rule duplicated.");
    }
}

public sealed class ClearPricingRuleCacheHandler(ILogger<ClearPricingRuleCacheHandler> logger)
    : IResourceActionHandler
{
    public Task<ResourceActionResult> ExecuteAsync(
        ResourceActionContext context,
        CancellationToken cancellationToken = default
    )
    {
        logger.LogInformation(
            "Cleared cache tag 'pricing-rules' on demand by {UserName}.",
            PricingRuleActionHelpers.GetUserName(context.User)
        );

        return Task.FromResult(ResourceActionResult.Success("Pricing rules cache cleared."));
    }
}

internal static class PricingRuleActionHelpers
{
    internal static async Task<PricingRule?> FindCurrentRuleAsync(
        ApplicationDbContext db,
        string key,
        CancellationToken cancellationToken
    )
    {
        if (!Guid.TryParse(key, out var id))
        {
            return null;
        }

        return await db.PricingRules.FirstOrDefaultAsync(
            rule => rule.Id == id && !rule.IsArchive && !rule.IsDeleted,
            cancellationToken
        );
    }

    internal static async Task<ResourceActionResult> ToggleActiveAsync(
        ApplicationDbContext db,
        LinkGenerator linkGenerator,
        IHttpContextAccessor httpContextAccessor,
        RecordActionContext context,
        bool active,
        string notes,
        string message,
        CancellationToken cancellationToken
    )
    {
        var current = await FindCurrentRuleAsync(db, context.Key, cancellationToken);
        if (current is null)
        {
            return ResourceActionResult.NotFound();
        }

        if (current.Active == active)
        {
            return ResourceActionResult.Success(message);
        }

        var next = new PricingRule
        {
            Id = Guid.NewGuid(),
            RuleId = current.RuleId,
            Name = current.Name,
            Carriers = current.Carriers,
            Markets = current.Markets,
            Active = active,
            Options = current.Options,
            IsArchive = false,
            IsDeleted = false,
            UserName = GetUserName(context.User),
            DateChanged = DateTime.UtcNow,
            Notes = notes,
        };

        current.IsArchive = true;
        db.PricingRules.Add(next);
        await db.SaveChangesAsync(cancellationToken);

        var request = httpContextAccessor.HttpContext?.Request;
        var origin = request?.Query["origin"].FirstOrDefault();
        if (string.IsNullOrEmpty(origin) && request?.HasFormContentType == true)
        {
            origin = request.Form["origin"].FirstOrDefault();
        }

        if (string.Equals(origin, "view", StringComparison.OrdinalIgnoreCase))
        {
            var viewUrl =
                linkGenerator.GetPathByAction(
                    action: "View",
                    controller: "pricing-rules",
                    values: new { area = "StellarAdmin", id = next.Id }
                ) ?? $"/stellaradmin/pricing-rules/view/{next.Id}";

            return ResourceActionResult.Redirect(viewUrl, message);
        }

        if (string.Equals(origin, "edit", StringComparison.OrdinalIgnoreCase))
        {
            var editUrl =
                linkGenerator.GetPathByAction(
                    action: "Edit",
                    controller: "pricing-rules",
                    values: new { area = "StellarAdmin", id = next.Id }
                ) ?? $"/stellaradmin/pricing-rules/edit/{next.Id}";

            return ResourceActionResult.Redirect(editUrl, message);
        }

        return ResourceActionResult.Success(message);
    }

    internal static async Task<string> BuildUniqueCopyNameAsync(
        ApplicationDbContext db,
        string sourceName,
        CancellationToken cancellationToken
    )
    {
        var baseName = sourceName.Trim();
        var existingNames = await db
            .PricingRules.AsNoTracking()
            .Where(rule => !rule.IsArchive && !rule.IsDeleted)
            .Select(rule => rule.Name)
            .ToListAsync(cancellationToken);

        var existingSet = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);

        var candidate = $"{baseName} (Copy)";
        if (!existingSet.Contains(candidate))
        {
            return candidate;
        }

        var suffix = 2;
        while (existingSet.Contains($"{baseName} (Copy {suffix})"))
        {
            suffix++;
        }

        return $"{baseName} (Copy {suffix})";
    }

    internal static string GetUserName(System.Security.Claims.ClaimsPrincipal? user) =>
        user?.Identity?.Name ?? "playground@voyager.test";
}
