using Microsoft.AspNetCore.Mvc;
using StellarAdmin.Mcp.Areas.StellarAdmin.ViewModels;
using StellarAdmin.UI.Toasts;

namespace StellarAdmin.Mcp.Areas.StellarAdmin.Controllers;

[Area("StellarAdmin")]
internal sealed class ApprovalsController(
    IMcpApprovalStore store,
    IEnumerable<IMcpResourceAdapter> adapters,
    IToastNotifier toasts
) : Controller
{
    private readonly IReadOnlyList<IMcpResourceAdapter> _adapters = [.. adapters];

    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] string? status = "pending",
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default
    )
    {
        var now = DateTimeOffset.UtcNow;
        var all = await store.ListAsync(cancellationToken: cancellationToken);
        var pendingCount = all.Count(r => r.GetEffectiveStatus(now) == McpApprovalStatus.Pending);

        var filter = string.IsNullOrWhiteSpace(status)
            ? "pending"
            : status.Trim().ToLowerInvariant();

        IEnumerable<McpChangeRequest> filtered = filter switch
        {
            "all" => all,
            "pending" => all.Where(r => r.GetEffectiveStatus(now) == McpApprovalStatus.Pending),
            "approved" => all.Where(r => r.GetEffectiveStatus(now) == McpApprovalStatus.Approved),
            "declined" => all.Where(r => r.GetEffectiveStatus(now) == McpApprovalStatus.Declined),
            "cancelled" => all.Where(r => r.GetEffectiveStatus(now) == McpApprovalStatus.Cancelled),
            "expired" => all.Where(r => r.GetEffectiveStatus(now) == McpApprovalStatus.Expired),
            _ => all.Where(r => r.GetEffectiveStatus(now) == McpApprovalStatus.Pending),
        };

        var trimmedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (trimmedSearch is not null)
        {
            filtered = filtered.Where(r =>
                r.Id.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)
                || r.Summary.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)
                || r.ResourceSingularLabel.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)
                || (r.Reason?.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.RequestedBy?.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.ClientName?.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ?? false)
            );
        }

        var items = filtered
            .Select(r => new ApprovalListItemViewModel(
                r.Id,
                r.Resource,
                r.ResourceSingularLabel,
                r.Operation,
                r.GetEffectiveStatus(now),
                r.Summary,
                r.RecordKey,
                r.RecordTitle,
                r.Reason,
                r.RequestedBy,
                r.ClientName,
                r.CreatedAt,
                r.ExpiresAt,
                r.FieldDiffs.Count
            ))
            .ToArray();

        return View(new ApprovalsIndexViewModel(filter, trimmedSearch, pendingCount, all.Count, items));
    }

    [HttpGet]
    public async Task<IActionResult> Review(
        [FromRoute] string id,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var request = await store.GetAsync(id, cancellationToken);
        if (request is null)
        {
            return NotFound();
        }

        return View(await BuildReviewModelAsync(request, null, [], cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(
        [FromRoute] string id,
        [FromForm] string? comment,
        CancellationToken cancellationToken = default
    )
    {
        var request = await store.GetAsync(id, cancellationToken);
        if (request is null)
        {
            return NotFound();
        }

        var now = DateTimeOffset.UtcNow;
        var effectiveStatus = request.GetEffectiveStatus(now);
        if (effectiveStatus != McpApprovalStatus.Pending)
        {
            toasts.Error(
                "Cannot approve",
                $"This change request is already {effectiveStatus.ToString().ToLowerInvariant()}."
            );
            return RedirectToAction(nameof(Review), new { id });
        }

        var adapter = FindAdapter(request.Resource);
        if (adapter is null)
        {
            return View(
                nameof(Review),
                await BuildReviewModelAsync(
                    request,
                    $"Resource '{request.Resource}' is no longer registered for MCP.",
                    [],
                    cancellationToken
                )
            );
        }

        var outcome = await adapter.ApplyApprovedAsync(request, cancellationToken);
        if (!outcome.IsSuccess)
        {
            var error = outcome.Error!;
            return View(
                nameof(Review),
                await BuildReviewModelAsync(
                    request,
                    error.Message,
                    error.ValidationErrors ?? [],
                    cancellationToken
                )
            );
        }

        var reviewer = GetReviewerName();
        var updated = request with
        {
            Status = McpApprovalStatus.Approved,
            ReviewedAt = DateTimeOffset.UtcNow,
            ReviewedBy = reviewer,
            ReviewComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            AppliedRecordKey = outcome.Value?.Key ?? request.RecordKey,
        };
        await store.UpdateAsync(updated, cancellationToken);

        toasts.Success("Change approved", request.Summary);
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decline(
        [FromRoute] string id,
        [FromForm] string? comment,
        CancellationToken cancellationToken = default
    )
    {
        var request = await store.GetAsync(id, cancellationToken);
        if (request is null)
        {
            return NotFound();
        }

        var now = DateTimeOffset.UtcNow;
        var effectiveStatus = request.GetEffectiveStatus(now);
        if (effectiveStatus != McpApprovalStatus.Pending)
        {
            toasts.Error(
                "Cannot decline",
                $"This change request is already {effectiveStatus.ToString().ToLowerInvariant()}."
            );
            return RedirectToAction(nameof(Review), new { id });
        }

        var updated = request with
        {
            Status = McpApprovalStatus.Declined,
            ReviewedAt = DateTimeOffset.UtcNow,
            ReviewedBy = GetReviewerName(),
            ReviewComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
        };
        await store.UpdateAsync(updated, cancellationToken);

        toasts.Info("Change declined", request.Summary);
        return RedirectToAction(nameof(Index));
    }

    private async Task<ApprovalReviewViewModel> BuildReviewModelAsync(
        McpChangeRequest request,
        string? errorMessage,
        IReadOnlyList<McpValidationError> validationErrors,
        CancellationToken cancellationToken
    )
    {
        var now = DateTimeOffset.UtcNow;
        var effectiveStatus = request.GetEffectiveStatus(now);
        var staleCheck = new McpStaleCheckResult(false, false, []);

        if (effectiveStatus == McpApprovalStatus.Pending)
        {
            var adapter = FindAdapter(request.Resource);
            if (adapter is not null)
            {
                staleCheck = await adapter.CheckStaleAsync(request, cancellationToken);
            }
        }

        return new(request, effectiveStatus, staleCheck, errorMessage, validationErrors);
    }

    private IMcpResourceAdapter? FindAdapter(string slug) =>
        _adapters.FirstOrDefault(a =>
            string.Equals(a.Slug, slug, StringComparison.OrdinalIgnoreCase)
        );

    private string GetReviewerName() =>
        User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(User.Identity.Name)
            ? User.Identity.Name
            : "Admin";
}
