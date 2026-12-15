using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StellarAdmin.Areas.StellarAdmin.ViewModels;
using StellarAdmin.Areas.StellarAdmin.ViewModels.Internal;
using StellarAdmin.Infrastructure.Authorization;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;
using StellarAdmin.UI.Toasts;

namespace StellarAdmin.Areas.StellarAdmin.Controllers;

internal sealed partial class ResourceController<TResource>
{
    private const string ActionFailedMessage = "This action couldn't be completed. Try again.";
    private const string ActionFailedToastTitle = "This action couldn't be completed.";

    private Dictionary<ResourceActionOptions, bool>? _actionAuthorizationCache;

    [HttpGet]
    public async Task<IActionResult> Action(
        [FromRoute(Name = "id")] string? actionName,
        [FromQuery] string? key,
        [FromQuery] string? origin,
        [FromQuery] ResourceIndexQuery query,
        CancellationToken cancellationToken
    )
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var (action, guardResult) = await ResolveActionAsync(actionName, key, cancellationToken);
        if (guardResult is not null)
        {
            return guardResult;
        }

        if (action!.Form is not { } form)
        {
            return NotFound();
        }

        var model = form.CreateModel();
        try
        {
            if (action is StandaloneActionOptions { FormInitializer: { } initializeResource })
            {
                await initializeResource(
                    HttpContext.RequestServices,
                    model,
                    CreateResourceActionContext(),
                    cancellationToken
                );
            }
            else if (action is RecordActionOptions { FormInitializer: { } initializeRecord })
            {
                await initializeRecord(
                    HttpContext.RequestServices,
                    model,
                    CreateRecordActionContext(key!),
                    cancellationToken
                );
            }
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested
            )
        {
            logger.LogError(
                exception,
                "The form initializer for action {Action} on {Resource} failed.",
                action.Name,
                typeof(TResource).Name
            );
            ModelState.AddModelError(string.Empty, ActionFailedMessage);
        }

        return await ActionFormModalViewAsync(
            action,
            form,
            model,
            key,
            origin,
            query,
            cancellationToken
        );
    }

    [HttpPost]
    [ActionName(nameof(Action))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActionPost(
        [FromRoute(Name = "id")] string? actionName,
        [FromQuery] string? key,
        [FromQuery] string? origin,
        [FromQuery] ResourceIndexQuery query,
        CancellationToken cancellationToken
    )
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var (action, guardResult) = await ResolveActionAsync(actionName, key, cancellationToken);
        if (guardResult is not null)
        {
            return guardResult;
        }

        var effectiveOrigin = ResolveOrigin(origin);

        if (action!.Form is { } form)
        {
            return await ExecuteFormActionAsync(
                action,
                form,
                key,
                effectiveOrigin,
                query,
                cancellationToken
            );
        }

        return await ExecuteDirectActionAsync(
            action,
            key,
            effectiveOrigin,
            query,
            cancellationToken
        );
    }

    private async Task<PartialViewResult> ActionFormModalViewAsync(
        ResourceActionOptions action,
        ActionFormOptions form,
        object model,
        string? key,
        string? origin,
        ResourceIndexQuery query,
        CancellationToken cancellationToken
    )
    {
        var fields = form.Fields.ToArray();
        var editors = await PrepareEditorsAsync(fields, model, cancellationToken);
        var displayData = await PrepareDisplaysAsync(form.DisplayFields, model, cancellationToken);
        var postUrl = Url.Action(
            nameof(Action),
            new
            {
                id = action.Name,
                key,
                origin,
                layout = query.Layout,
                page = query.Page,
                pageSize = query.PageSize,
                search = query.Search,
                scope = query.Scope,
                sortBy = query.SortBy,
                sortDirection = query.SortDirection,
            }
        )!;

        return PartialView(
            "_ActionFormModalContent",
            new ActionFormModalViewModel
            {
                ActionName = action.Name,
                Title = form.Title ?? action.Label,
                Description = form.Description,
                SubmitLabel = form.SubmitLabel ?? action.Label,
                CancelLabel = form.CancelLabel ?? "Cancel",
                Destructive = action.Destructive,
                PostUrl = postUrl,
                Entity = model,
                Fields = fields,
                Items = form.Items.ToArray(),
                Columns = form.Columns,
                DisplayData = displayData,
                EditorData = editors.Data,
                EditorTemplates = editors.Templates,
                SectionLayout = form.SectionLayout,
            }
        );
    }

    private RecordActionContext CreateRecordActionContext(string key) =>
        new()
        {
            Key = key,
            User = User,
            Services = HttpContext.RequestServices,
        };

    private ResourceActionContext CreateResourceActionContext() =>
        new() { User = User, Services = HttpContext.RequestServices };

    private async Task<IActionResult> ExecuteDirectActionAsync(
        ResourceActionOptions action,
        string? key,
        string? origin,
        ResourceIndexQuery query,
        CancellationToken cancellationToken
    )
    {
        var result = await RunActionHandlerAsync(
            () =>
                action switch
                {
                    StandaloneActionOptions { Handler: { } handler } => handler(
                        HttpContext.RequestServices,
                        CreateResourceActionContext(),
                        cancellationToken
                    ),
                    RecordActionOptions { Handler: { } handler } => handler(
                        HttpContext.RequestServices,
                        CreateRecordActionContext(key!),
                        cancellationToken
                    ),
                    _ => Task.FromResult(ResourceActionResult.NotFound()),
                },
            action.Name,
            cancellationToken
        );

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (result.IsForbidden)
        {
            return Forbid();
        }

        if (!result.IsSuccess)
        {
            if (IsHtmxRequest())
            {
                return UnprocessableEntity(
                    new { errors = result.Errors.Select(error => error.Message).ToArray() }
                );
            }

            NotifyActionErrors(result.Errors);
            return Redirect(ResolveOriginUrl(origin, key, query));
        }

        return CompleteSuccessfulAction(result, origin, key, query);
    }

    private async Task<IActionResult> ExecuteFormActionAsync(
        ResourceActionOptions action,
        ActionFormOptions form,
        string? key,
        string? origin,
        ResourceIndexQuery query,
        CancellationToken cancellationToken
    )
    {
        var model = form.CreateModel();
        var fields = GetEditableFieldNames(form.Fields, model);

        if (
            !await TryBindConfiguredFieldsAsync(
                model,
                form,
                fields,
                ResourceFormPageViewModel.BindingPrefix
            )
        )
        {
            return await ActionFormModalViewAsync(
                action,
                form,
                model,
                key,
                origin,
                query,
                cancellationToken
            );
        }

        var result = await RunActionHandlerAsync(
            async () =>
            {
                if (
                    !form.ValidatesInHandler
                    && await ValidateFormAsync(
                        form,
                        model,
                        ResourceValidationOperation.Action,
                        cancellationToken
                    )
                        is { Count: > 0 } errors
                )
                {
                    return ResourceActionResult.ValidationFailed(errors);
                }

                return action switch
                {
                    StandaloneActionOptions { InputHandler: { } handler } => await handler(
                        HttpContext.RequestServices,
                        model,
                        CreateResourceActionContext(),
                        cancellationToken
                    ),
                    RecordActionOptions { InputHandler: { } handler } => await handler(
                        HttpContext.RequestServices,
                        model,
                        CreateRecordActionContext(key!),
                        cancellationToken
                    ),
                    _ => ResourceActionResult.NotFound(),
                };
            },
            action.Name,
            cancellationToken
        );

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (result.IsForbidden)
        {
            return Forbid();
        }

        if (!result.IsSuccess)
        {
            AddValidationErrors(
                result.Errors,
                fields,
                form.Fields,
                ResourceFormPageViewModel.BindingPrefix
            );
            return await ActionFormModalViewAsync(
                action,
                form,
                model,
                key,
                origin,
                query,
                cancellationToken
            );
        }

        return CompleteSuccessfulAction(result, origin, key, query);
    }

    private IActionResult CompleteSuccessfulAction(
        ResourceActionResult result,
        string? origin,
        string? key,
        ResourceIndexQuery query
    )
    {
        if (!string.IsNullOrWhiteSpace(result.Message))
        {
            HttpContext
                .RequestServices.GetRequiredService<IToastNotifier>()
                .Success(result.Message);
        }

        var targetUrl = ResolveSuccessUrl(result, origin, key, query);
        if (IsHtmxRequest())
        {
            return new HtmxRedirectResult(targetUrl);
        }

        return Redirect(targetUrl);
    }

    private ResourceActionOptions? FindAction(string? actionName) =>
        string.IsNullOrEmpty(actionName)
            ? null
            : _resourceOptions.Actions.FirstOrDefault(action =>
                string.Equals(action.Name, actionName, StringComparison.OrdinalIgnoreCase)
            );

    private bool IsHtmxRequest() => Request.Headers["HX-Request"] == "true";

    private void NotifyActionErrors(IReadOnlyList<ResourceValidationError> errors)
    {
        var messages = errors
            .Select(error => error.Message)
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Distinct()
            .ToArray();
        if (messages.Length == 0)
        {
            return;
        }

        var toasts = HttpContext.RequestServices.GetRequiredService<IToastNotifier>();
        if (messages.Length == 1)
        {
            toasts.Error(messages[0]);
        }
        else
        {
            toasts.Error(ActionFailedToastTitle, string.Join(" ", messages));
        }
    }

    private async Task<(
        ResourceActionOptions? Action,
        IActionResult? GuardResult
    )> ResolveActionAsync(string? actionName, string? key, CancellationToken cancellationToken)
    {
        var action = FindAction(actionName);
        if (action is null)
        {
            return (null, NotFound());
        }

        if (
            action is RecordActionOptions
            && (string.IsNullOrEmpty(key) || _resourceOptions.KeySelector is null)
        )
        {
            return (null, NotFound());
        }

        if (!await IsActionAuthorizedAsync(action))
        {
            return (null, User.Identity?.IsAuthenticated == true ? Forbid() : Challenge());
        }

        if (action is RecordActionOptions { VisibilityPredicate: { } isVisible })
        {
            if (dataSource is not IResourceViewHandler<TResource> viewHandler)
            {
                return (null, NotFound());
            }

            var record = await viewHandler.FindAsync(key!, cancellationToken);
            if (record is null || !isVisible(record))
            {
                return (null, NotFound());
            }
        }

        return (action, null);
    }

    private string? ResolveOrigin(string? queryOrigin) =>
        !string.IsNullOrEmpty(queryOrigin) ? queryOrigin
        : Request.HasFormContentType && Request.Form.TryGetValue("origin", out var formOrigin)
            ? formOrigin.ToString()
        : null;

    private string ResolveOriginUrl(string? origin, string? key, ResourceIndexQuery query) =>
        origin switch
        {
            "view" when !string.IsNullOrEmpty(key) => Url.Action(ViewActionName, new { id = key })!,
            "edit" when !string.IsNullOrEmpty(key) => Url.Action(nameof(Edit), new { id = key })!,
            "create" => Url.Action(nameof(Create), new { id = (string?)null })!,
            _ => Url.Action(
                nameof(Index),
                new
                {
                    id = (string?)null,
                    layout = query.Layout,
                    page = query.Page,
                    pageSize = query.PageSize,
                    search = query.Search,
                    scope = query.Scope,
                    sortBy = query.SortBy,
                    sortDirection = query.SortDirection,
                }
            )!,
        };

    private string ResolveSuccessUrl(
        ResourceActionResult result,
        string? origin,
        string? key,
        ResourceIndexQuery query
    )
    {
        if (result.RedirectUrl is { } url)
        {
            return url;
        }

        if (result.IsRedirectToIndex)
        {
            return Url.Action(
                nameof(Index),
                new
                {
                    id = (string?)null,
                    layout = query.Layout,
                    page = query.Page,
                    pageSize = query.PageSize,
                    search = query.Search,
                    scope = query.Scope,
                    sortBy = query.SortBy,
                    sortDirection = query.SortDirection,
                }
            )!;
        }

        return ResolveOriginUrl(origin, key, query);
    }

    private async Task<ResourceActionResult> RunActionHandlerAsync(
        Func<Task<ResourceActionResult>> handler,
        string actionName,
        CancellationToken cancellationToken
    )
    {
        try
        {
            return await handler();
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested
            )
        {
            logger.LogError(
                exception,
                "The {Action} action on {Resource} failed.",
                actionName,
                typeof(TResource).Name
            );

            return ResourceActionResult.ValidationFailed(null, ActionFailedMessage);
        }
    }

    private ResourceActionViewModel CreateActionViewModel(
        ResourceActionOptions action,
        string? key,
        string origin,
        ResourceIndexQuery? query
    )
    {
        var url = Url.Action(
            nameof(Action),
            new
            {
                id = action.Name,
                key,
                origin,
                layout = query?.Layout,
                page = query?.Page,
                pageSize = query?.PageSize,
                search = query?.Search,
                scope = query?.Scope,
                sortBy = query?.SortBy,
                sortDirection = query?.SortDirection,
            }
        )!;
        var confirmation = action.Confirmation is { } confirm
            ? new ResourceActionConfirmationViewModel(
                confirm.Title ?? action.Label,
                confirm.Message ?? $"Are you sure you want to {action.Label.ToLowerInvariant()}?",
                confirm.ConfirmLabel ?? action.Label,
                confirm.CancelLabel ?? "Cancel"
            )
            : null;

        return new ResourceActionViewModel(
            action.Name,
            action.Label,
            action.Icon,
            action.Destructive,
            action.Display,
            url,
            action.Form is not null,
            confirmation
        );
    }

    private async Task<bool> IsActionAuthorizedAsync(ResourceActionOptions action)
    {
        if (action.AuthorizationMetadata.Count == 0)
        {
            return true;
        }

        _actionAuthorizationCache ??= new Dictionary<ResourceActionOptions, bool>();
        if (_actionAuthorizationCache.TryGetValue(action, out var authorized))
        {
            return authorized;
        }

        authorized = await AuthorizationMetadata.AuthorizeAsync(
            action.AuthorizationMetadata,
            HttpContext
        );
        _actionAuthorizationCache[action] = authorized;
        return authorized;
    }

    private async Task<IReadOnlyList<ResourceActionViewModel>> ResolveHeaderActionsAsync(
        ResourceActionPlacement resourcePlacement,
        RecordActionPlacement? recordPlacement,
        string origin,
        object? record = null,
        string? key = null,
        ResourceIndexQuery? query = null,
        CancellationToken cancellationToken = default
    )
    {
        if (_resourceOptions.Actions.Count == 0)
        {
            return [];
        }

        var result = new List<ResourceActionViewModel>();
        TResource? loadedEntity = default;
        var entityLoaded = false;

        foreach (var action in _resourceOptions.Actions)
        {
            if (action is StandaloneActionOptions standalone)
            {
                if (
                    (standalone.Placement & resourcePlacement) == 0
                    || !await IsActionAuthorizedAsync(standalone)
                )
                {
                    continue;
                }

                result.Add(CreateActionViewModel(standalone, null, origin, query));
            }
            else if (
                action is RecordActionOptions recordAction
                && recordPlacement is { } placement
                && (recordAction.Placement & placement) != 0
                && !string.IsNullOrEmpty(key)
                && _resourceOptions.KeySelector is not null
            )
            {
                if (!await IsActionAuthorizedAsync(recordAction))
                {
                    continue;
                }

                if (recordAction.VisibilityPredicate is { } isVisible)
                {
                    if (!entityLoaded)
                    {
                        entityLoaded = true;
                        loadedEntity = record is not null
                            ? FindResource(record, _resourceOptions.Edit)
                            : default;
                        if (
                            loadedEntity is null
                            && dataSource is IResourceViewHandler<TResource> viewHandler
                        )
                        {
                            loadedEntity = await viewHandler.FindAsync(key, cancellationToken);
                        }
                    }

                    if (loadedEntity is null || !isVisible(loadedEntity))
                    {
                        continue;
                    }
                }

                result.Add(CreateActionViewModel(recordAction, key, origin, query));
            }
        }

        return result;
    }

    private async Task<IndexRecordActions> ResolveIndexRecordActionsAsync(
        ResourceRowActionsOptions? rowActions,
        ResourceIndexQuery query,
        Func<object, string?>? rowKey
    )
    {
        if (
            rowActions?.CustomActions != true
            || _resourceOptions.KeySelector is null
            || _resourceOptions.Actions.Count == 0
        )
        {
            return IndexRecordActions.Empty;
        }

        var authorized = new List<RecordActionOptions>();
        foreach (var action in _resourceOptions.Actions)
        {
            if (
                action is RecordActionOptions recordAction
                && (recordAction.Placement & RecordActionPlacement.Index) != 0
                && await IsActionAuthorizedAsync(recordAction)
            )
            {
                authorized.Add(recordAction);
            }
        }

        if (authorized.Count == 0)
        {
            return IndexRecordActions.Empty;
        }

        var keySelector = _resourceOptions.KeySelector;
        var hasConfirm = authorized.Any(action => action.Confirmation is not null);
        var hasForm = authorized.Any(action => action.Form is not null);

        return new IndexRecordActions(
            hasConfirm,
            hasForm,
            item =>
            {
                var key = rowKey is not null ? rowKey(item) : keySelector((TResource)item);
                if (string.IsNullOrEmpty(key))
                {
                    return [];
                }

                var visible = new List<ResourceActionViewModel>(authorized.Count);
                foreach (var action in authorized)
                {
                    if (
                        action.VisibilityPredicate is { } isVisible
                        && (item is not TResource || !isVisible(item))
                    )
                    {
                        continue;
                    }

                    visible.Add(CreateActionViewModel(action, key, "index", query));
                }

                return visible;
            }
        );
    }

    private readonly record struct IndexRecordActions(
        bool HasConfirmation,
        bool HasForm,
        Func<object, IReadOnlyList<ResourceActionViewModel>>? Resolver
    )
    {
        public static IndexRecordActions Empty => new(false, false, null);
    }

    // Sets HX-Redirect while keeping TempData (such as queued toasts) for the redirected page
    private sealed class HtmxRedirectResult(string url) : IActionResult, IKeepTempDataResult
    {
        public Task ExecuteResultAsync(ActionContext context)
        {
            context.HttpContext.Response.Headers["HX-Redirect"] = url;
            context.HttpContext.Response.StatusCode = StatusCodes.Status200OK;
            return Task.CompletedTask;
        }
    }
}
