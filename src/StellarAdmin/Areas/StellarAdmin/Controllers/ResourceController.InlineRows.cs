using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Areas.StellarAdmin.ViewModels;
using StellarAdmin.Resources;
using StellarAdmin.UI.Toasts;

namespace StellarAdmin.Areas.StellarAdmin.Controllers;

internal sealed partial class ResourceController<TResource>
{
    [HttpGet]
    public async Task<IActionResult> CreateRow(
        [FromQuery] ResourceIndexQuery query,
        CancellationToken cancellationToken
    )
    {
        return
            _resourceOptions.Create is { } create
            && IndexTable?.InlineCreate is not null
            && _resourceOptions.KeySelector is not null
            ? await NewRowView(
                await create.CreateModelAsync(HttpContext.RequestServices, cancellationToken),
                query
            )
            : NotFound();
    }

    [HttpPost]
    [ActionName(nameof(CreateRow))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRowPost(
        [FromQuery] ResourceIndexQuery query,
        [FromQuery] bool another,
        [FromQuery] int added,
        CancellationToken cancellationToken
    )
    {
        if (
            _resourceOptions.Create is null
            || IndexTable?.InlineCreate is not { } inline
            || _resourceOptions.KeySelector is not { } keySelector
        )
        {
            return NotFound();
        }

        var (resource, result) = await SubmitCreateAsync(
            ModelNames.CreateIndexModelName(InlineRowsPrefix, NewRowKey),
            cancellationToken
        );
        if (result is { IsNotFound: true })
        {
            return NotFound();
        }

        // While adding another, a new row counts the rows added before it, and a rejected row keeps the count
        var addedBefore = _resourceOptions.Create.AddAnother is null ? 0 : Math.Max(added, 0);
        if (result is not { IsSuccess: true })
        {
            return await NewRowView(resource, query, addedBefore);
        }

        // A create model other than the resource has no key selector, so its handler returns the key
        var key = result.Key ?? (resource is TResource created ? keySelector(created) : null);
        var labels = CreateLabelContext();
        var message =
            _resourceOptions.Index.CreatedMessage ?? _labelOptions.Index.CreatedMessage(labels);
        if (another && _resourceOptions.Create.AddAnother is not null)
        {
            HttpContext.RequestServices.GetRequiredService<IToastNotifier>().Success(message);

            return await AddAnotherRowsView(key, query, addedBefore + 1, cancellationToken);
        }

        if (inline.AfterSave == InlineRowAfterSave.ReloadGrid)
        {
            return await ReloadedGridView(query, key, message, cancellationToken);
        }

        HttpContext.RequestServices.GetRequiredService<IToastNotifier>().Success(message);

        return await SavedRowView(key, cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> EditRow(
        [FromRoute] string id,
        [FromQuery] ResourceIndexQuery query,
        CancellationToken cancellationToken
    )
    {
        if (
            _resourceOptions.Edit is null
            || IndexTable?.InlineEditing is null
            || _resourceOptions.KeySelector is null
            || string.IsNullOrEmpty(id)
        )
        {
            return NotFound();
        }

        var resource = await LoadEditModelAsync(id, cancellationToken);

        return resource is null
            ? NotFound()
            : await EditRowView(id, resource, query, cancellationToken);
    }

    [HttpPost]
    [ActionName(nameof(EditRow))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRowPost(
        [FromRoute] string id,
        [FromQuery] ResourceIndexQuery query,
        CancellationToken cancellationToken
    )
    {
        if (
            _resourceOptions.Edit is not { } edit
            || IndexTable?.InlineEditing is not { } inline
            || _resourceOptions.KeySelector is null
            || string.IsNullOrEmpty(id)
        )
        {
            return NotFound();
        }

        var resource = await LoadEditModelAsync(id, cancellationToken);
        if (resource is null)
        {
            return NotFound();
        }

        var fields = GetEditFieldNames(resource);
        var prefix = ModelNames.CreateIndexModelName(InlineRowsPrefix, id);
        if (!await TryBindConfiguredFieldsAsync(resource, edit, fields, prefix))
        {
            return await EditRowView(id, resource, query, cancellationToken);
        }

        var result = await UpdateAsync(id, resource, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.IsSuccess)
        {
            AddValidationErrors(result, fields, [], prefix);
            return await EditRowView(id, resource, query, cancellationToken);
        }

        var key = result.Key ?? id;
        return inline.AfterSave == InlineRowAfterSave.ReloadGrid
            ? await ReloadedGridView(query, key, null, cancellationToken)
            : await SavedRowView(key, cancellationToken);
    }
}
