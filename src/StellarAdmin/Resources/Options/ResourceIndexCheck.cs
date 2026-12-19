using StellarAdmin.Diagnostics;
using StellarAdmin.UI;

namespace StellarAdmin.Resources.Options;

// The index page's paging, scopes and default sort, repaired to values the list can use
internal static class ResourceIndexCheck
{
    public static void Run<TResource>(ResourceOptions<TResource> options)
    {
        foreach (var table in options.Index.Tables)
        {
            CheckPaging(options, table.Paging);
            CheckDefaultSort(options, table);
            CheckFrozenColumns(options, table);
        }

        foreach (var cards in options.Index.Cards)
        {
            CheckCardsPaging(options, cards.Paging);
        }

        CheckScopes(options);
    }

    private static void CheckPaging<TResource>(
        ResourceOptions<TResource> options,
        ResourcePagingOptions? layoutPaging
    )
    {
        if (layoutPaging is not { } paging)
        {
            return;
        }

        var sizes = paging.PageSizes.Where(size => size > 0).Distinct().ToList();
        if (sizes.Count != paging.PageSizes.Count || sizes.Count == 0)
        {
            var defaults = new ResourcePagingOptions();
            if (sizes.Count == 0)
            {
                sizes = [.. defaults.PageSizes];
            }

            options.Report(
                ConfigurationProblemKind.InvalidPageSizes,
                $"The list offers the page sizes {Format(sizes)} because the `PageSizes` {Format(paging.PageSizes)} aren't all positive and distinct.",
                "Set `PageSizes` to distinct numbers greater than 0.",
                paging.PageSizesSource
            );
        }

        var pageSize = paging.PageSize;
        if (pageSize <= 0)
        {
            options.Report(
                ConfigurationProblemKind.InvalidDefaultPageSize,
                $"The list shows {sizes[0]} rows per page because the page size `{pageSize}` isn't greater than 0.",
                "Set `PageSize` to one of the `PageSizes`.",
                paging.PageSizeSource
            );
            pageSize = sizes[0];
        }
        else if (!sizes.Contains(pageSize))
        {
            sizes.Add(pageSize);
            sizes.Sort();
            var problem = new ConfigurationProblem(
                ConfigurationProblemKind.InvalidDefaultPageSize,
                $"The page size `{pageSize}` isn't one of the `PageSizes`, so the list adds it to them.",
                $"Add `{pageSize}` to `PageSizes`, or set `PageSize` to one of them."
            )
            {
                Level = ConfigurationProblemLevel.Info,
            };
            var source = paging.PageSizeSource ?? paging.PageSizesSource;
            options.Problems.Add(source is null ? problem : problem with { Source = source });
        }

        paging.PageSizes = sizes;
        paging.PageSize = pageSize;
    }

    // Cards have no page-size picker, so their page size is the only one they offer
    private static void CheckCardsPaging<TResource>(
        ResourceOptions<TResource> options,
        ResourcePagingOptions? cardsPaging
    )
    {
        if (cardsPaging is not { } paging)
        {
            return;
        }

        if (paging.PageSize <= 0)
        {
            var pageSize = new ResourcePagingOptions().PageSize;
            options.Report(
                ConfigurationProblemKind.InvalidDefaultPageSize,
                $"The cards show {pageSize} cards per page because the page size `{paging.PageSize}` isn't greater than 0.",
                "Set `PageSize` to a number greater than 0.",
                paging.PageSizeSource
            );
            paging.PageSize = pageSize;
        }

        paging.PageSizes = [paging.PageSize];
    }

    private static void CheckScopes<TResource>(ResourceOptions<TResource> options)
    {
        if (options.Scopes is { } resourceScopes)
        {
            CheckScopeCollection(options, resourceScopes);
        }

        if (options.Index.Scopes is { } indexScopes)
        {
            CheckScopeCollection(options, indexScopes);
        }
    }

    private static void CheckScopeCollection<TResource>(
        ResourceOptions<TResource> options,
        ResourceScopesOptions scopes
    )
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var scope in scopes.Items.ToArray())
        {
            if (string.IsNullOrWhiteSpace(scope.Id) || string.IsNullOrWhiteSpace(scope.Title))
            {
                scopes.MutableItems.Remove(scope);
                options.Report(
                    ConfigurationProblemKind.InvalidScope,
                    string.IsNullOrWhiteSpace(scope.Id)
                        ? $"The scope `{scope.Title}` isn't in the list's scopes because its identifier is blank."
                        : $"The scope `{scope.Id}` isn't in the list's scopes because its title is blank.",
                    string.IsNullOrWhiteSpace(scope.Id)
                        ? "Give the scope an identifier."
                        : "Give the scope a title.",
                    scope.Source
                );
            }
            else if (!ids.Add(scope.Id))
            {
                scopes.MutableItems.Remove(scope);
                options.Report(
                    ConfigurationProblemKind.RepeatedScope,
                    $"The scope `{scope.Title}` isn't in the list's scopes because an earlier scope already uses the identifier `{scope.Id}`.",
                    "Give each scope its own identifier.",
                    scope.Source
                );
            }
        }

        if (
            scopes.DefaultScope is { } defaultScope
            && scopes.Items.All(scope => scope.Id != defaultScope)
        )
        {
            scopes.DefaultScope = null;
            options.Report(
                ConfigurationProblemKind.UnknownDefaultScope,
                $"The list has no default scope because no scope has the identifier `{defaultScope}`.",
                "Set the default scope to the identifier of one of the scopes.",
                scopes.DefaultScopeSource
            );
        }
    }

    private static void CheckDefaultSort<TResource>(
        ResourceOptions<TResource> options,
        ResourceTableDataLayoutOptions table
    )
    {
        if (table.DefaultSort is { } sort && table.FindSort(sort.Field, sort.Direction) is null)
        {
            table.DefaultSort = null;
            var hasColumn = table.Columns.Any(column => column.SortField == sort.Field);
            options.Report(
                ConfigurationProblemKind.UnsortableDefaultSort,
                hasColumn
                    ? $"The list isn't sorted by `{sort.Field}` because its column isn't sortable. It uses the data source's order instead."
                    : $"The list isn't sorted by `{sort.Field}` because it has no column for it. It uses the data source's order instead.",
                hasColumn
                    ? $"Make the `{sort.Field}` column sortable, or sort by another column."
                    : $"Add a sortable `{sort.Field}` column, or sort by another column.",
                table.DefaultSortSource
            );
        }
    }

    private static void CheckFrozenColumns<TResource>(
        ResourceOptions<TResource> options,
        ResourceTableDataLayoutOptions table
    )
    {
        var checkedGroups = new HashSet<DataGridColumnGroupOptions>();
        foreach (var column in table.Columns)
        {
            if (column.Group is not null && column.Freeze != DataGridColumnFreeze.None)
            {
                column.Freeze = DataGridColumnFreeze.None;
                options.Report(
                    ConfigurationProblemKind.NestedFrozenColumn,
                    $"The `{column.FieldName ?? column.Title}` column isn't frozen on its own because it's inside the `{column.Group.Title}` column group. Freeze the top-level column group instead.",
                    "Remove `Freeze` from the column and set it on the top-level column group.",
                    column.Source
                );
            }

            for (var group = column.Group; group is not null; group = group.Parent)
            {
                if (!checkedGroups.Add(group))
                {
                    break;
                }

                if (group.Parent is not null && group.Freeze != DataGridColumnFreeze.None)
                {
                    group.Freeze = DataGridColumnFreeze.None;
                    options.Report(
                        ConfigurationProblemKind.NestedFrozenColumn,
                        $"The `{group.Title}` column group isn't frozen on its own because it's nested inside `{group.Parent.Title}`. Freeze the top-level column group instead.",
                        "Remove `Freeze` from the nested column group and set it on the top-level column group.",
                        group.Source
                    );
                }
            }
        }
    }

    private static string Format(IEnumerable<int> sizes) => string.Join(", ", sizes);
}
