using System.Collections;
using System.Globalization;
using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Editors;

// The items of fields that refer to a resource, loaded through its data source: selected records by their keys, and
// searches and choice lists in the order of the index's default sort. Each request carries the title, description and
// media expressions the items read. A data source applies no filters.
internal sealed class DataSourceReferenceItems<TResource> : ResourceReferenceItems
{
    private readonly Func<TResource, string?>? _description;
    private readonly IReadOnlyList<LambdaExpression> _fields;
    private readonly Func<TResource, string> _key;
    private readonly Func<TResource, ItemMedia?>? _media;
    private readonly ResourceOptions<TResource> _options;
    private readonly Func<TResource, object?> _rawKey;
    private readonly Func<TResource, string> _title;

    public DataSourceReferenceItems(
        ResourceOptions<TResource> options,
        Func<TResource, string> title
    )
    {
        var keyProperty = typeof(TResource).GetProperty(options.KeyPropertyName!)!;
        var description = options.Reference.Description?.Compile();
        var media = options.Reference.Media?.Compile();
        var mediaType = options.Reference.MediaType;

        _options = options;
        _fields =
        [
            .. new LambdaExpression?[]
            {
                options.Title,
                options.Reference.Description,
                options.Reference.Media,
            }.OfType<LambdaExpression>(),
        ];
        _key = options.KeySelector!;
        _rawKey = ResourcePropertyPath.CompileGetter<TResource>(keyProperty);
        _title = title;
        _description = description;
        _media =
            media is null || mediaType is null
                ? null
                : record => ItemMediaFactory.Create(mediaType, media(record));
    }

    public override bool HasDescription => _description is not null;

    public override Type ItemType => typeof(TResource);

    public override Type? MediaType => _media is null ? null : _options.Reference.MediaType;

    public override async Task<IReadOnlyList<ChoiceItem>> FindAsync(
        IServiceProvider services,
        FieldEditorContext context,
        CancellationToken cancellationToken
    )
    {
        var values = ReadValues(context.Value);
        if (values.Count == 0)
        {
            return [];
        }

        var keys = values
            .Select(value => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "")
            .ToArray();
        var result = await GetDataSource(services)
            .ListAsync(
                new ResourceListRequest { Fields = _fields, Keys = keys },
                cancellationToken
            );

        // A value the data source no longer has is still displayed, so the selection stays visible. A value type's
        // default, such as a new record's key of 0, is no selection
        return values
            .Select(
                (value, index) =>
                    result.Items.FirstOrDefault(record => _key(record) == keys[index]) is { } record
                        ? CreateItem(record)
                    : IsUnset(value) ? null
                    : new ChoiceItem(FormatValue(value), keys[index])
            )
            .OfType<ChoiceItem>()
            .ToArray();
    }

    public override async Task<IReadOnlyList<ChoiceItem>> ListAsync(
        IServiceProvider services,
        object? model,
        CancellationToken cancellationToken
    )
    {
        var result = await GetDataSource(services)
            .ListAsync(
                new ResourceListRequest { Fields = _fields, Sort = FindDefaultSort() },
                cancellationToken
            );

        return result.Items.Select(CreateItem).ToArray();
    }

    public override async Task<LookupResults> SearchAsync(
        IServiceProvider services,
        LookupQuery query,
        CancellationToken cancellationToken
    )
    {
        // The lookup asks for the next page from the number of items it has
        var take = Math.Max(query.Take, 1);
        var result = await GetDataSource(services)
            .ListAsync(
                new ResourceListRequest
                {
                    Fields = _fields,
                    Paging = new ResourcePaging(query.Skip / take + 1, take),
                    Search = query.Term,
                    Sort = FindDefaultSort(),
                },
                cancellationToken
            );

        return new LookupResults(
            result.Items.Select(CreateItem).ToArray(),
            result.TotalCount > query.Skip + result.Items.Count
        );
    }

    private static IResourceDataSource<TResource> GetDataSource(IServiceProvider services) =>
        services.GetRequiredService<IResourceDataSource<TResource>>();

    // Selected values are posted with the form, which binds them in the current culture
    private static string FormatValue(object? value) =>
        Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";

    private static bool IsUnset(object value) =>
        value.GetType().IsValueType && value.Equals(Activator.CreateInstance(value.GetType()));

    private static IReadOnlyList<object> ReadValues(object? value) =>
        value switch
        {
            null => [],
            string text => [text],
            IEnumerable values => values.Cast<object?>().OfType<object>().Distinct().ToArray(),
            _ => [value],
        };

    private ChoiceItem CreateItem(TResource record) =>
        new(FormatValue(_rawKey(record)), _title(record))
        {
            Description = _description?.Invoke(record),
            Media = _media?.Invoke(record),
        };

    private ResourceSort? FindDefaultSort() =>
        _options.Index.RecordTables.FirstOrDefault()?.FindDefaultSort();
}
