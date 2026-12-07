namespace StellarAdmin.Resources.Editors;

/// <summary>
///     Displays a field as a lookup select and resolves the initially selected items.
/// </summary>
/// <param name="editor">The editor's configuration.</param>
/// <param name="services">The request's service provider.</param>
public sealed class LookupSelectEditorHandler(LookupSelectEditor editor, IServiceProvider services)
    : FieldEditorHandler<LookupSelectEditor>(editor)
{
    /// <inheritdoc />
    public override async Task<object?> PrepareAsync(
        FieldEditorContext context,
        CancellationToken cancellationToken
    )
    {
        if (Editor.ResolveItems(services) is not { } items)
        {
            return new LookupSelectEditorData([], false, null, null);
        }

        var selected = await items.FindAsync(services, context, cancellationToken);
        var createController = Editor.CreateEnabled
            ? await LookupCreateResource.FindControllerAsync(
                services,
                nameof(LookupSelectEditor),
                context.FieldName,
                items,
                Editor.CreateResourceType,
                Editor.CreateSource
            )
            : null;

        return new LookupSelectEditorData(
            selected,
            items.HasDescription,
            items.MediaType,
            createController
        );
    }
}
