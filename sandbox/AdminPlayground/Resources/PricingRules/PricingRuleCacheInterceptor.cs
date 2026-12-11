using AdminPlayground.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AdminPlayground.Resources.PricingRules;

public sealed class PricingRuleCacheInterceptor(ILogger<PricingRuleCacheInterceptor> logger)
    : SaveChangesInterceptor
{
    private bool _hasPricingRuleChanges;

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        TrackChanges(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        TrackChanges(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        InvalidateIfNeeded(result);
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default
    )
    {
        InvalidateIfNeeded(result);
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _hasPricingRuleChanges = false;
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        _hasPricingRuleChanges = false;
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void TrackChanges(DbContext? context)
    {
        _hasPricingRuleChanges =
            context?.ChangeTracker.Entries<PricingRule>().Any(entry =>
                entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
            ) == true;
    }

    private void InvalidateIfNeeded(int savedCount)
    {
        if (_hasPricingRuleChanges && savedCount > 0)
        {
            _hasPricingRuleChanges = false;
            logger.LogInformation(
                "Invalidated cache tag 'pricing-rules' after saving {SavedCount} change(s).",
                savedCount
            );
        }
    }
}
