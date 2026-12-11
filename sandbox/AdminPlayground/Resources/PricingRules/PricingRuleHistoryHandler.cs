using AdminPlayground.Data;
using Microsoft.EntityFrameworkCore;
using StellarAdmin.Widgets;

namespace AdminPlayground.Resources.PricingRules;

public sealed record PricingRuleHistoryParameters(Guid RuleId, Guid CurrentId);

public sealed record PricingRuleHistoryEntry(
    Guid Id,
    DateTime DateChanged,
    string UserName,
    string Notes,
    bool IsArchive,
    bool IsDeleted,
    bool IsCurrent
);

public sealed class PricingRuleHistoryHandler(ApplicationDbContext db)
    : IWidgetHandler<PricingRuleHistoryParameters, IReadOnlyList<PricingRuleHistoryEntry>>
{
    public async Task<IReadOnlyList<PricingRuleHistoryEntry>?> LoadAsync(
        PricingRuleHistoryParameters parameters,
        WidgetLoadContext context,
        CancellationToken cancellationToken
    )
    {
        var entries = await db
            .PricingRules.AsNoTracking()
            .Where(rule => rule.RuleId == parameters.RuleId)
            .OrderByDescending(rule => rule.DateChanged)
            .Select(rule => new PricingRuleHistoryEntry(
                rule.Id,
                rule.DateChanged,
                rule.UserName,
                rule.Notes,
                rule.IsArchive,
                rule.IsDeleted,
                rule.Id == parameters.CurrentId
            ))
            .ToListAsync(cancellationToken);

        return entries;
    }
}
