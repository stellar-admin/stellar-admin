using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.IntegrationTests.Fixtures;

public enum WidgetStatus
{
    Draft,
    Active,
    Archived,
}

public sealed class Widget
{
    public int Id { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    [Range(0.01, 10000)]
    public decimal Price { get; set; }

    public WidgetStatus Status { get; set; } = WidgetStatus.Active;

    public string? Notes { get; set; }

    public string SecretCode { get; set; } = "TOP-SECRET";

    public Widget Clone() =>
        new()
        {
            Id = Id,
            Name = Name,
            Category = Category,
            Price = Price,
            Status = Status,
            Notes = Notes,
            SecretCode = SecretCode,
        };
}

public sealed class InMemoryWidgetStore
{
    private readonly List<Widget> _items;
    private int _nextId;

    public InMemoryWidgetStore()
    {
        _items =
        [
            new Widget
            {
                Id = 1,
                Name = "Sprocket",
                Category = "Hardware",
                Price = 12.50m,
                Status = WidgetStatus.Active,
                Notes = "Standard sprocket",
                SecretCode = "SEC-1",
            },
            new Widget
            {
                Id = 2,
                Name = "Cogwheel",
                Category = "Hardware",
                Price = 45.00m,
                Status = WidgetStatus.Active,
                Notes = null,
                SecretCode = "SEC-2",
            },
            new Widget
            {
                Id = 3,
                Name = "Flux Capacitor",
                Category = "Quantum",
                Price = 999.00m,
                Status = WidgetStatus.Draft,
                Notes = "Handle with care",
                SecretCode = "SEC-3",
            },
            new Widget
            {
                Id = 4,
                Name = "Legacy Relay",
                Category = "Electronics",
                Price = 8.00m,
                Status = WidgetStatus.Archived,
                Notes = "Deprecated",
                SecretCode = "SEC-4",
            },
        ];
        _nextId = 5;
    }

    public int FindCalls { get; private set; }

    public int CreateCalls { get; private set; }

    public int UpdateCalls { get; private set; }

    public int DeleteCalls { get; private set; }

    public IReadOnlyList<Widget> Snapshot() => _items.Select(i => i.Clone()).ToArray();

    public Widget? Find(string key)
    {
        FindCalls++;
        if (!int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            return null;
        }

        return _items.FirstOrDefault(i => i.Id == id)?.Clone();
    }

    public string Create(Widget widget)
    {
        CreateCalls++;
        var copy = widget.Clone();
        copy.Id = _nextId++;
        _items.Add(copy);
        widget.Id = copy.Id;
        return copy.Id.ToString(CultureInfo.InvariantCulture);
    }

    public bool Update(string key, Widget widget)
    {
        UpdateCalls++;
        if (!int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            return false;
        }

        var index = _items.FindIndex(i => i.Id == id);
        if (index < 0)
        {
            return false;
        }

        var copy = widget.Clone();
        copy.Id = id;
        _items[index] = copy;
        return true;
    }

    public bool Delete(string key)
    {
        DeleteCalls++;
        if (!int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            return false;
        }

        var index = _items.FindIndex(i => i.Id == id);
        if (index < 0)
        {
            return false;
        }

        _items.RemoveAt(index);
        return true;
    }
}

public sealed class WidgetCrudDataSource(InMemoryWidgetStore store)
    : IResourceCrudDataSource<Widget>
{
    public Task<ResourceListResult<Widget>> ListAsync(
        ResourceListRequest request,
        CancellationToken cancellationToken = default
    )
    {
        IEnumerable<Widget> query = store.Snapshot();

        if (request.Keys is { Count: > 0 })
        {
            var keySet = new HashSet<string>(request.Keys, StringComparer.Ordinal);
            var matched = query
                .Where(w => keySet.Contains(w.Id.ToString(CultureInfo.InvariantCulture)))
                .ToArray();
            return Task.FromResult(new ResourceListResult<Widget>(matched, matched.Length));
        }

        if (!string.IsNullOrWhiteSpace(request.Scope))
        {
            query = request.Scope.ToLowerInvariant() switch
            {
                "active" => query.Where(w => w.Status == WidgetStatus.Active),
                "draft" => query.Where(w => w.Status == WidgetStatus.Draft),
                "archived" => query.Where(w => w.Status == WidgetStatus.Archived),
                _ => query,
            };
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(w =>
                w.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || w.Category.Contains(term, StringComparison.OrdinalIgnoreCase)
            );
        }

        foreach (var filter in request.Filters)
        {
            query = ApplyFilter(query, filter);
        }

        if (request.Sort is { } sort)
        {
            query = (sort.Field, sort.Direction) switch
            {
                (nameof(Widget.Name), ResourceSortDirection.Descending) => query.OrderByDescending(
                    w => w.Name,
                    StringComparer.OrdinalIgnoreCase
                ),
                (nameof(Widget.Name), _) => query.OrderBy(
                    w => w.Name,
                    StringComparer.OrdinalIgnoreCase
                ),
                (nameof(Widget.Price), ResourceSortDirection.Descending) => query.OrderByDescending(
                    w => w.Price
                ),
                (nameof(Widget.Price), _) => query.OrderBy(w => w.Price),
                _ => query.OrderBy(w => w.Id),
            };
        }
        else
        {
            query = query.OrderBy(w => w.Id);
        }

        var all = query.ToArray();
        var total = all.LongLength;

        if (request.Paging is { } paging)
        {
            all = all.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize).ToArray();
        }

        return Task.FromResult(new ResourceListResult<Widget>(all, total));
    }

    public Task<Widget?> FindAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(store.Find(key));

    public Task<ResourceOperationResult> CreateAsync(
        Widget record,
        CancellationToken cancellationToken = default
    )
    {
        if (string.Equals(record.Category, "Blocked", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(
                ResourceOperationResult.ValidationFailed(
                    nameof(Widget.Category),
                    "Category 'Blocked' is not permitted."
                )
            );
        }

        var key = store.Create(record);
        return Task.FromResult(ResourceOperationResult.Success(key));
    }

    public Task<ResourceOperationResult> UpdateAsync(
        string key,
        Widget record,
        CancellationToken cancellationToken = default
    ) =>
        Task.FromResult(
            store.Update(key, record)
                ? ResourceOperationResult.Success()
                : ResourceOperationResult.NotFound()
        );

    public Task<ResourceOperationResult> DeleteAsync(
        string key,
        CancellationToken cancellationToken = default
    ) =>
        Task.FromResult(
            store.Delete(key)
                ? ResourceOperationResult.Success()
                : ResourceOperationResult.NotFound()
        );

    private static IEnumerable<Widget> ApplyFilter(IEnumerable<Widget> query, ResourceFilter filter)
    {
        return filter.Field switch
        {
            nameof(Widget.Category) => filter.Operator switch
            {
                ResourceFilterOperator.Eq => query.Where(w =>
                    string.Equals(w.Category, (string?)filter.Value, StringComparison.OrdinalIgnoreCase)
                ),
                ResourceFilterOperator.Neq => query.Where(w =>
                    !string.Equals(w.Category, (string?)filter.Value, StringComparison.OrdinalIgnoreCase)
                ),
                ResourceFilterOperator.In when filter.Value is IReadOnlyList<object?> values =>
                    query.Where(w =>
                        values.OfType<string>().Contains(w.Category, StringComparer.OrdinalIgnoreCase)
                    ),
                _ => query,
            },
            nameof(Widget.Price) => filter.Operator switch
            {
                ResourceFilterOperator.Eq => query.Where(w => w.Price == (decimal)filter.Value!),
                ResourceFilterOperator.Gt => query.Where(w => w.Price > (decimal)filter.Value!),
                ResourceFilterOperator.Gte => query.Where(w => w.Price >= (decimal)filter.Value!),
                ResourceFilterOperator.Lt => query.Where(w => w.Price < (decimal)filter.Value!),
                ResourceFilterOperator.Lte => query.Where(w => w.Price <= (decimal)filter.Value!),
                _ => query,
            },
            nameof(Widget.Status) => filter.Operator switch
            {
                ResourceFilterOperator.Eq => query.Where(w => w.Status == (WidgetStatus)filter.Value!),
                ResourceFilterOperator.In when filter.Value is IReadOnlyList<object?> values =>
                    query.Where(w => values.OfType<WidgetStatus>().Contains(w.Status)),
                _ => query,
            },
            nameof(Widget.Notes) => filter.Operator switch
            {
                ResourceFilterOperator.IsNull => query.Where(w =>
                    (bool)filter.Value! ? w.Notes is null : w.Notes is not null
                ),
                ResourceFilterOperator.Contains => query.Where(w =>
                    w.Notes is not null
                    && w.Notes.Contains((string)filter.Value!, StringComparison.OrdinalIgnoreCase)
                ),
                _ => query,
            },
            _ => query,
        };
    }
}

public sealed class WidgetValidator : IResourceValidator<Widget>
{
    public Task ValidateAsync(
        ResourceValidationContext<Widget> context,
        CancellationToken cancellationToken = default
    )
    {
        if (string.Equals(context.Resource.Name, "Forbidden", StringComparison.OrdinalIgnoreCase))
        {
            context.Fail(w => w.Name, "Widget name 'Forbidden' is reserved.");
        }

        return Task.CompletedTask;
    }
}

public sealed class CatalogItem
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public int Stock { get; set; }
}

public sealed class ReadOnlyCatalogDataSource : IResourceDataSource<CatalogItem>
{
    private readonly CatalogItem[] _items =
    [
        new() { Code = "CAT-01", Title = "Alpha", Stock = 10 },
        new() { Code = "CAT-02", Title = "Beta", Stock = 0 },
    ];

    public Task<ResourceListResult<CatalogItem>> ListAsync(
        ResourceListRequest request,
        CancellationToken cancellationToken = default
    )
    {
        IEnumerable<CatalogItem> query = _items;

        if (request.Keys is { Count: > 0 })
        {
            var keys = new HashSet<string>(request.Keys, StringComparer.Ordinal);
            query = query.Where(i => keys.Contains(i.Code));
        }

        var items = query.ToArray();
        return Task.FromResult(new ResourceListResult<CatalogItem>(items, items.Length));
    }
}

public sealed class HandlerInvocationTracker
{
    public bool ViewCalled { get; set; }

    public bool CreateCalled { get; set; }

    public bool EditCalled { get; set; }

    public bool DeleteCalled { get; set; }
}

public sealed class CustomWidgetViewHandler(
    InMemoryWidgetStore store,
    HandlerInvocationTracker tracker
) : IResourceViewHandler<Widget>
{
    public Task<Widget?> FindAsync(string key, CancellationToken cancellationToken = default)
    {
        tracker.ViewCalled = true;
        return Task.FromResult(store.Find(key));
    }
}

public sealed class CustomWidgetCreateHandler(
    InMemoryWidgetStore store,
    HandlerInvocationTracker tracker
) : IResourceCreateHandler<Widget>
{
    public Task<ResourceOperationResult> CreateAsync(
        Widget record,
        CancellationToken cancellationToken = default
    )
    {
        tracker.CreateCalled = true;
        var key = store.Create(record);
        return Task.FromResult(ResourceOperationResult.Success(key));
    }
}

public sealed class CustomWidgetEditHandler(
    InMemoryWidgetStore store,
    HandlerInvocationTracker tracker
) : IResourceEditHandler<Widget>
{
    public Task<Widget?> FindAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(store.Find(key));

    public Task<ResourceOperationResult> UpdateAsync(
        string key,
        Widget record,
        CancellationToken cancellationToken = default
    )
    {
        tracker.EditCalled = true;
        return Task.FromResult(
            store.Update(key, record)
                ? ResourceOperationResult.Success()
                : ResourceOperationResult.NotFound()
        );
    }
}

public sealed class CustomWidgetDeleteHandler(
    InMemoryWidgetStore store,
    HandlerInvocationTracker tracker
) : IResourceDeleteHandler<Widget>
{
    public Task<ResourceOperationResult> DeleteAsync(
        string key,
        CancellationToken cancellationToken = default
    )
    {
        tracker.DeleteCalled = true;
        return Task.FromResult(
            store.Delete(key)
                ? ResourceOperationResult.Success()
                : ResourceOperationResult.NotFound()
        );
    }
}
