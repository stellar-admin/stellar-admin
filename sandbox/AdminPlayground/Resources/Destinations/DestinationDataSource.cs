using StellarAdmin.Resources;

namespace AdminPlayground.Resources.Destinations;

// Kept in memory for the lifetime of the app
public sealed class DestinationDataSource : IResourceCrudDataSource<Destination>
{
    private readonly List<Destination> _destinations =
    [
        new()
        {
            Id = 1,
            Name = "Cape Town",
            Country = "South Africa",
            Photo = "cape-town.jpg",
        },
        new()
        {
            Id = 2,
            Name = "Chiang Mai",
            Country = "Thailand",
            Photo = "chiang-mai.jpg",
        },
        new()
        {
            Id = 3,
            Name = "Kyoto",
            Country = "Japan",
            Photo = "kyoto.jpg",
        },
        new()
        {
            Id = 4,
            Name = "Lisbon",
            Country = "Portugal",
            Photo = "lisbon.jpg",
        },
        new()
        {
            Id = 5,
            Name = "Reykjavík",
            Country = "Iceland",
        },
        new()
        {
            Id = 6,
            Name = "Valparaíso",
            Country = "Chile",
            Photo = "missing.jpg",
        },
    ];
    private readonly Lock _lock = new();
    private int _nextId = 7;

    public Task<ResourceOperationResult> CreateAsync(
        Destination model,
        CancellationToken cancellationToken
    )
    {
        lock (_lock)
        {
            model.Id = _nextId++;
            _destinations.Add(Copy(model));

            return Task.FromResult(
                ResourceOperationResult.Success(
                    model.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)
                )
            );
        }
    }

    public Task<ResourceOperationResult> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(
                int.TryParse(id, out var key)
                && _destinations.RemoveAll(destination => destination.Id == key) > 0
                    ? ResourceOperationResult.Success()
                    : ResourceOperationResult.NotFound()
            );
        }
    }

    public Task<Destination?> FindAsync(string id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(
                int.TryParse(id, out var key)
                    ? _destinations
                        .Where(destination => destination.Id == key)
                        .Select(Copy)
                        .FirstOrDefault()
                    : null
            );
        }
    }

    public Task<ResourceListResult<Destination>> ListAsync(
        ResourceListRequest request,
        CancellationToken cancellationToken
    )
    {
        lock (_lock)
        {
            IEnumerable<Destination> query = _destinations;

            if (request.Keys is { Count: > 0 })
            {
                var keys = new HashSet<string>(request.Keys, StringComparer.Ordinal);
                var matched = query
                    .Where(d =>
                        keys.Contains(
                            d.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        )
                    )
                    .Select(Copy)
                    .ToList();
                return Task.FromResult(new ResourceListResult<Destination>(matched, matched.Count));
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(d =>
                    d.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || d.Country.Contains(term, StringComparison.OrdinalIgnoreCase)
                );
            }

            foreach (var filter in request.Filters)
            {
                query = ApplyFilter(query, filter);
            }

            query = (request.Sort?.Field, request.Sort?.Direction) switch
            {
                (nameof(Destination.Country), ResourceSortDirection.Descending) =>
                    query.OrderByDescending(d => d.Country, StringComparer.OrdinalIgnoreCase),
                (nameof(Destination.Country), _) => query.OrderBy(
                    d => d.Country,
                    StringComparer.OrdinalIgnoreCase
                ),
                (nameof(Destination.Name), ResourceSortDirection.Descending) =>
                    query.OrderByDescending(d => d.Name, StringComparer.OrdinalIgnoreCase),
                _ => query.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase),
            };

            var all = query.Select(Copy).ToList();
            var total = all.Count;

            if (request.Paging is { } paging)
            {
                all = all.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize).ToList();
            }

            return Task.FromResult(new ResourceListResult<Destination>(all, total));
        }
    }

    private static IEnumerable<Destination> ApplyFilter(
        IEnumerable<Destination> query,
        ResourceFilter filter
    ) =>
        filter.Field switch
        {
            nameof(Destination.Name) => ApplyStringFilter(query, d => d.Name, filter),
            nameof(Destination.Country) => ApplyStringFilter(query, d => d.Country, filter),
            _ => query,
        };

    private static IEnumerable<Destination> ApplyStringFilter(
        IEnumerable<Destination> query,
        Func<Destination, string> selector,
        ResourceFilter filter
    ) =>
        filter.Operator switch
        {
            ResourceFilterOperator.Eq => query.Where(d =>
                string.Equals(selector(d), (string?)filter.Value, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.Neq => query.Where(d =>
                !string.Equals(selector(d), (string?)filter.Value, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.Contains when filter.Value is string s => query.Where(d =>
                selector(d).Contains(s, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.StartsWith when filter.Value is string s => query.Where(d =>
                selector(d).StartsWith(s, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.EndsWith when filter.Value is string s => query.Where(d =>
                selector(d).EndsWith(s, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.In when filter.Value is IReadOnlyList<object?> values =>
                query.Where(d =>
                    values.OfType<string>().Contains(selector(d), StringComparer.OrdinalIgnoreCase)
                ),
            _ => query,
        };

    public Task<ResourceOperationResult> UpdateAsync(
        string id,
        Destination model,
        CancellationToken cancellationToken
    )
    {
        lock (_lock)
        {
            if (
                !int.TryParse(id, out var key)
                || _destinations.FindIndex(destination => destination.Id == key) is var index
                    && index < 0
            )
            {
                return Task.FromResult(ResourceOperationResult.NotFound());
            }

            model.Id = key;
            _destinations[index] = Copy(model);

            return Task.FromResult(ResourceOperationResult.Success());
        }
    }

    private static Destination Copy(Destination destination) =>
        new()
        {
            Country = destination.Country,
            Id = destination.Id,
            Name = destination.Name,
            Photo = destination.Photo,
        };
}
