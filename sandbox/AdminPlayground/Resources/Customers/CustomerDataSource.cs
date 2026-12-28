using StellarAdmin.Resources;

namespace AdminPlayground.Resources.Customers;

public sealed class CustomerDataSource
    : IResourceDataSource<Customer>,
        IResourceDeleteHandler<Customer>
{
    private readonly List<Customer> _customers =
    [
        new()
        {
            Id = 1,
            Name = "Alex Morgan",
            Email = "alex@example.com",
        },
    ];
    private readonly Lock _lock = new();
    private int _nextId = 2;

    public ResourceOperationResult AddCustomer(string name, string email)
    {
        lock (_lock)
        {
            if (
                _customers.Any(customer =>
                    string.Equals(customer.Email, email, StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                return ResourceOperationResult.ValidationFailed(
                    nameof(Customer.Email),
                    "A customer with this email already exists."
                );
            }

            _customers.Add(
                new()
                {
                    Id = _nextId++,
                    Name = name,
                    Email = email,
                }
            );

            return ResourceOperationResult.Success();
        }
    }

    public Task<ResourceOperationResult> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            return Task.FromResult(
                int.TryParse(id, out var key)
                && _customers.RemoveAll(customer => customer.Id == key) > 0
                    ? ResourceOperationResult.Success()
                    : ResourceOperationResult.NotFound()
            );
        }
    }

    public Task<Customer?> FindAsync(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            var customer = int.TryParse(id, out var key)
                ? _customers.Find(customer => customer.Id == key)
                : null;

            return Task.FromResult(customer is null ? null : Copy(customer));
        }
    }

    public Task<ResourceListResult<Customer>> ListAsync(
        ResourceListRequest request,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            IEnumerable<Customer> query = _customers;

            if (request.Keys is { Count: > 0 })
            {
                var keys = new HashSet<string>(request.Keys, StringComparer.Ordinal);
                var matched = query
                    .Where(c =>
                        keys.Contains(
                            c.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        )
                    )
                    .Select(Copy)
                    .ToArray();
                return Task.FromResult(new ResourceListResult<Customer>(matched, matched.Length));
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(c =>
                    c.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || c.Email.Contains(term, StringComparison.OrdinalIgnoreCase)
                );
            }

            foreach (var filter in request.Filters)
            {
                query = ApplyFilter(query, filter);
            }

            query = (request.Sort?.Field, request.Sort?.Direction) switch
            {
                (nameof(Customer.Name), ResourceSortDirection.Descending) =>
                    query.OrderByDescending(c => c.Name, StringComparer.OrdinalIgnoreCase),
                (nameof(Customer.Name), _) => query.OrderBy(
                    c => c.Name,
                    StringComparer.OrdinalIgnoreCase
                ),
                (nameof(Customer.Email), ResourceSortDirection.Descending) =>
                    query.OrderByDescending(c => c.Email, StringComparer.OrdinalIgnoreCase),
                (nameof(Customer.Email), _) => query.OrderBy(
                    c => c.Email,
                    StringComparer.OrdinalIgnoreCase
                ),
                _ => query.OrderBy(c => c.Id),
            };

            var all = query.Select(Copy).ToArray();
            var total = all.LongLength;

            if (request.Paging is { } paging)
            {
                all = all.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize).ToArray();
            }

            return Task.FromResult(new ResourceListResult<Customer>(all, total));
        }
    }

    private static IEnumerable<Customer> ApplyFilter(
        IEnumerable<Customer> query,
        ResourceFilter filter
    ) =>
        filter.Field switch
        {
            nameof(Customer.Name) => ApplyStringFilter(query, c => c.Name, filter),
            nameof(Customer.Email) => ApplyStringFilter(query, c => c.Email, filter),
            _ => query,
        };

    private static IEnumerable<Customer> ApplyStringFilter(
        IEnumerable<Customer> query,
        Func<Customer, string> selector,
        ResourceFilter filter
    ) =>
        filter.Operator switch
        {
            ResourceFilterOperator.Eq => query.Where(c =>
                string.Equals(selector(c), (string?)filter.Value, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.Neq => query.Where(c =>
                !string.Equals(selector(c), (string?)filter.Value, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.Contains when filter.Value is string s => query.Where(c =>
                selector(c).Contains(s, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.StartsWith when filter.Value is string s => query.Where(c =>
                selector(c).StartsWith(s, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.EndsWith when filter.Value is string s => query.Where(c =>
                selector(c).EndsWith(s, StringComparison.OrdinalIgnoreCase)
            ),
            ResourceFilterOperator.In when filter.Value is IReadOnlyList<object?> values =>
                query.Where(c =>
                    values.OfType<string>().Contains(selector(c), StringComparer.OrdinalIgnoreCase)
                ),
            _ => query,
        };

    public Task<ResourceOperationResult> UpdateAsync(
        string id,
        Customer model,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            var index = int.TryParse(id, out var key)
                ? _customers.FindIndex(customer => customer.Id == key)
                : -1;
            if (index < 0)
            {
                return Task.FromResult(ResourceOperationResult.NotFound());
            }

            if (
                _customers.Any(customer =>
                    customer.Id != key
                    && string.Equals(
                        customer.Email,
                        model.Email,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            )
            {
                return Task.FromResult(
                    ResourceOperationResult.ValidationFailed(
                        nameof(Customer.Email),
                        "A customer with this email already exists."
                    )
                );
            }

            _customers[index] = new()
            {
                Id = key,
                Name = model.Name,
                Email = model.Email,
            };

            return Task.FromResult(ResourceOperationResult.Success());
        }
    }

    private static Customer Copy(Customer customer) =>
        new()
        {
            Id = customer.Id,
            Name = customer.Name,
            Email = customer.Email,
        };
}
