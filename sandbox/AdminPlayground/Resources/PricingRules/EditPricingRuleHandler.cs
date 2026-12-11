using AdminPlayground.Data;
using Microsoft.EntityFrameworkCore;
using StellarAdmin.Resources;

namespace AdminPlayground.Resources.PricingRules;

public sealed class EditPricingRuleHandler(
    ApplicationDbContext db,
    IHttpContextAccessor httpContextAccessor
) : IResourceEditHandler<EditPricingRuleModel>
{
    public async Task<EditPricingRuleModel?> FindAsync(
        string id,
        CancellationToken cancellationToken
    )
    {
        if (!Guid.TryParse(id, out var ruleVersionId))
        {
            return null;
        }

        var current = await db
            .PricingRules.AsNoTracking()
            .SingleOrDefaultAsync(
                rule => rule.Id == ruleVersionId && !rule.IsArchive && !rule.IsDeleted,
                cancellationToken
            );

        if (current is null)
        {
            return null;
        }

        // Leave Notes empty so the editor never shows the previous version's note.
        return new EditPricingRuleModel
        {
            Id = current.Id,
            RuleId = current.RuleId,
            Name = current.Name,
            Carriers = current.Carriers,
            Markets = current.Markets,
            Active = current.Active,
            Options = current.Options,
            Notes = "",
        };
    }

    public async Task<ResourceOperationResult> UpdateAsync(
        string id,
        EditPricingRuleModel model,
        CancellationToken cancellationToken
    )
    {
        if (!Guid.TryParse(id, out var ruleVersionId))
        {
            return ResourceOperationResult.NotFound();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var current = await db.PricingRules.SingleOrDefaultAsync(
            rule => rule.Id == ruleVersionId && !rule.IsArchive && !rule.IsDeleted,
            cancellationToken
        );

        if (current is null)
        {
            return ResourceOperationResult.ValidationFailed([
                new(
                    "",
                    "This pricing rule version is no longer current. Reload and try again."
                ),
            ]);
        }

        var now = DateTime.UtcNow;
        var userName = httpContextAccessor.HttpContext?.User?.Identity?.Name ?? "playground@voyager.test";

        current.IsArchive = true;

        var replacement = new PricingRule
        {
            Id = Guid.NewGuid(),
            RuleId = current.RuleId,
            Name = model.Name.Trim(),
            Carriers = PricingRuleFormatting.NormalizeCodes(model.Carriers),
            Markets = PricingRuleFormatting.NormalizeCodes(model.Markets),
            Active = model.Active,
            Options = model.Options,
            IsArchive = false,
            IsDeleted = false,
            UserName = userName,
            DateChanged = now,
            Notes = model.Notes.Trim(),
        };

        db.PricingRules.Add(replacement);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ResourceOperationResult.Success(replacement.Id.ToString());
    }
}
