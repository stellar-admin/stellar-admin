# Columns

A table's columns are configured in `table.Columns(columns => ...)`, on the table an index adds with `index.AddTable(key, table => ...)` ([index pages](index-pages.md)). They start empty: only the columns you add are shown, in the order added.

## Contents

- [Adding columns](#adding-columns)
- [Values through references](#values-through-references)
- [Computed values](#computed-values)
- [Alignment](#alignment)
- [Column groups](#column-groups)
- [Freezing columns](#freezing-columns)
- [How a cell renders](#how-a-cell-renders)
- [Built-in displays in cells](#built-in-displays-in-cells)
- [A badge styled by value](#a-badge-styled-by-value)
- [Empty values](#empty-values)

## Adding columns

```csharp
table.Columns(columns =>
{
    columns.Add(booking => booking.Reference);
    columns.Add(booking => booking.DepartureDate, column =>
    {
        column.Title = "Departs";
        column.Sortable();
    });
    columns.Add(booking => booking.Total, column => column.UseDisplay<NumberDisplay>(number => number.Format = "C"));
    columns.Add(booking => booking.Notes, column => column.EmptyText = "No notes");
});
```

| Column builder member | Effect |
| --- | --- |
| `Title` | Header text. Defaults to `[Display(Name)]`, else the property name split into words, as form labels show it. An empty string (`""`) is treated as unset and falls back to the default, so give thumbnail columns a short title such as `"Photo"` or `"Image"`. |
| `Align` | `DataGridColumnAlign.Start`, `Center` or `End` for the header and cells ([alignment](#alignment)). |
| `Freeze` | `DataGridColumnFreeze.Start` or `End` to pin the column on horizontal scroll ([freezing columns](#freezing-columns)). Only valid on top-level columns. |
| `EmptyText` | Text for null or empty values. |
| `Sortable()` / `Sortable(selector)` | Opts into sorting by the column's value, or by another expression ([index-pages](index-pages.md#sorting)). |
| `UseDisplay<TDisplay>()` / `UseDisplay<TDisplay>(display => ...)` | Renders cells with a display and its settings. |
| `UseBuiltInRendering()` | Renders the value as plain text, formatted with `[DisplayFormat]`. |

`columns.Add(selector)` without a callback returns the column builder, so `columns.Add(b => b.Total).Sortable();` works too. `columns.Clear()` removes earlier columns, including those in groups.

## Values through references

A column can read through navigation properties. EF Core resources load the references on each column's path in the same query, so no `Include` is needed.

```csharp
columns.Add(booking => booking.Customer!.Name, column => column.Title = "Customer");
```

Use the null-forgiving `!` on nullable navigations. A null reference shows the empty text. Set a `Title`, because the default comes from the last property (`Name`). Sorting by such a column works in EF Core (`column.Sortable()`).

A column on the navigation itself (`booking => booking.Customer`) shows the related record's title when its type is a registered resource, with the navigation's name as its header. Sort it by one of the record's properties: `column.Sortable(booking => booking.Customer!.Name)`. A related type that isn't a resource is left out, and a configuration problem is logged, since it would show its type name.

A column on a collection or many-to-many navigation (`tour => tour.Destinations`) is loaded with the page too. Show it with `BadgeDisplay`, which names each related record by its title, or by `UseText<TItem>` for a type that isn't a resource. Otherwise the column is left out and a configuration problem is logged. It can't be `Sortable()` without a sort expression ([relationships](relationships.md#showing-related-values)).

Selecting a foreign key (`booking => booking.CustomerId`) shows the number. Select the navigation instead.

## Computed values

A column can show any expression of the record, not just a property:

```csharp
columns.Add(tour => string.Join(", ", tour.Destinations.Select(destination => destination.Name)), column => column.Title = "Destinations");
columns.Add(booking => booking.Nights * booking.NightlyRate, column =>
{
    column.Title = "Total";
    column.Sortable(booking => booking.Nights * booking.NightlyRate);
    column.UseDisplay<NumberDisplay>(number => number.Format = "C");
});
```

- A computed column has no property for a default header, so `Title` is required. Without it the column is left out ([configuration problems](configuration-problems.md)).
- It sorts only by an expression: `Sortable()` alone leaves it unsortable, so use `Sortable(selector)`. Its title in PascalCase (`Total`) names it in sort links and in `ResourceSort.Field` for a custom data source, so two sortable columns can't share one. Because `table.DefaultSortBy` only accepts a property path matching a column's own property, a table cannot default-sort by a computed column (use a sortable property column for the default sort, or `cards.DefaultSortBy` on cards).
- The value is computed in memory for each record. EF Core resources load the navigations it reads from the record, such as `tour.Destinations` or `booking.Customer`, but not navigations read through a nested lambda's parameter, such as `destination.Country` inside `Select`.
- Reading a property of a null value, or calling one of its methods, gives null (or zero or false), which shows the empty text. Extension methods such as `Select` still throw on a null collection.
- Display fields compute values the same way ([fields](fields.md#computed-values)).

## Alignment

A column without `Align` is aligned to the end when its display is `NumberDisplay`, and to the start otherwise. `Align` (from `StellarAdmin.UI`) applies to the header and the cells. A sortable column aligned to the end keeps its sort button flush with the values. Don't add `text-right` classes for this.

```csharp
columns.Add(booking => booking.Status, column => column.Align = DataGridColumnAlign.Center);
```

## Column groups

`AddGroup(title, group => ...)` puts a header over the columns added in the callback. Groups nest. The header gets a row per level, and a column outside a group spans the group rows.

```csharp
table.Columns(columns =>
{
    columns.Add(booking => booking.Reference);
    columns.AddGroup("Departure", departure =>
    {
        departure.Add(booking => booking.Departure.Trip.Title, column => column.Title = "Trip");
        departure.AddGroup("Dates", dates =>
        {
            dates.Align = DataGridColumnGroupAlign.Start;
            dates.Add(booking => booking.Departure.StartDate, column =>
            {
                column.Title = "Starts";
                column.Sortable();
            });
            dates.Add(booking => booking.Departure.EndDate, column => column.Title = "Ends");
        });
    });
    columns.Add(booking => booking.TotalAmount);
});
```

- The group builder has `Add(...)` (the same column builder as `columns.Add`), `AddGroup(...)`, `Align` (`DataGridColumnGroupAlign.Start`, `Center` or `End`, default `Center`) and `Freeze` (`DataGridColumnFreeze.Start` or `End`, valid on top-level groups only). It has no `Clear()`.
- A group isn't sortable. Its columns sort as usual. Inline rows and row details work the same with groups.
- Handler tables (`AddTable<TItem, THandler>`) group their columns the same way.
- A group whose columns are all left out (such as a computed column without a title) isn't shown.

## Freezing columns

Set `Freeze` (from `StellarAdmin.UI`) on a top-level column or top-level column group to `DataGridColumnFreeze.Start` or `DataGridColumnFreeze.End` so those columns stay pinned when the table scrolls horizontally:

```csharp
table.Columns(columns =>
{
    columns.Add(booking => booking.Reference, column => column.Freeze = DataGridColumnFreeze.Start);
    columns.Add(booking => booking.Customer!.Name, column => column.Title = "Customer");
    columns.Add(booking => booking.Total, column => column.Freeze = DataGridColumnFreeze.End);
});
```

- Columns are partitioned at render time into `Start` → unfrozen → `End`, preserving declared relative order within each bucket.
- Only top-level columns and top-level column groups can be frozen. Setting `Freeze` on a column or nested group inside a column group reports a configuration problem (`NestedFrozenColumn`) and ignores the inner `Freeze`.
- The row actions column freezes at the end by default. Opt out per table with `table.RowActions(actions => actions.Freeze = false)`.
- A row-detail toggle column freezes automatically alongside frozen columns on the same edge.
- Visual emphasis defaults to `DataGridFrozenEmphasis.Tinted` (subtle tint + divider when overflowing, plus shadow while scrolled). Override per table with `table.FrozenEmphasis = DataGridFrozenEmphasis.Line` (works on both resource tables and handler tables), or set the app-wide default with `admin.ConfigureUI(ui => ui.ConfigureDataGrids(grids => grids.FrozenEmphasis = DataGridFrozenEmphasis.Line))`.

## How a cell renders

In order of precedence:

1. The display set with `UseDisplay<TDisplay>(...)`.
2. Plain text after `UseBuiltInRendering()`.
3. The compact template named by the property's `[UIHint("Name")]`: the view `DisplayTemplates/Compact/Name.cshtml`.
4. The default display for the property's data type, then its CLR type (table below).
5. Plain text formatted with `[DisplayFormat]`.

A cell's template is always `DisplayTemplates/Compact/{TemplateName}.cshtml`, never `DisplayTemplates/{TemplateName}.cshtml`. MVC finds it in `Areas/StellarAdmin/Views/Shared/`, `Views/Shared/` or `Pages/Shared/`.

Displays with a handler (`IFieldDisplay<THandler>`) aren't supported in columns. Configuring one reports a configuration problem and the column keeps its default display. Use handler displays on forms and view pages only.

## Built-in displays in cells

All built-in displays live in `StellarAdmin.Resources.Displays`. See the full list of built-in displays, their default types and settings in [fields](fields.md#built-in-displays). Differences and details specific to index cells:

- **Compact templates:** cells override built-in displays at `DisplayTemplates/Compact/Displays/{Name}.cshtml`, rather than `DisplayTemplates/Displays/{Name}.cshtml`.
- **`TextDisplay`:** in a cell, line breaks show only when `LineClamp` is set.
- **`HtmlDisplay`:** renders the HTML's plain text without formatting, clamped to `LineClamp` lines (default 2).
- **`NumberDisplay`:** aligns the column to the end unless `Align` is set explicitly.
- **`BadgeDisplay`:** on a collection or many-to-many navigation, shows one badge per related record named by its record title (or `UseText<TItem>` for types that aren't resources).
- **`ImageDisplay`:** renders a thumbnail tile (default `Size` is `Small`, 32px, and default `AspectRatio` is `Square`) with a placeholder tile for empty values and a broken-image tile if the image fails to load.
- **`IconDisplay`:** shows the icon with its name on hover (`ShowName = true` shows the name beside the icon).

Formats use the request's culture. `"C"` therefore shows the server culture's currency unless the app sets a request culture.

```csharp
columns.Add(booking => booking.Cabin, column => column.UseDisplay<BadgeDisplay>(badge => badge.Variant = BadgeVariant.Outline));
columns.Add(customer => customer.IsActive, column => column.UseDisplay<BooleanDisplay>(flag => flag.Appearance = BooleanDisplayAppearance.Text));
columns.Add(destination => destination.Photo, column => column.UseDisplay<ImageDisplay>(image => image.ResolveUrl(value => $"https://cdn.voyager.example/photos/{value}")));
```

## A badge styled by value

`BadgeDisplay` applies one variant to every value. To pick the variant per value, write a display class and its compact template.

```csharp
// Admin/BookingStatusDisplay.cs
using StellarAdmin.Resources.Displays;

namespace Voyager.Admin;

public sealed class BookingStatusDisplay : FieldDisplay
{
    public override string TemplateName => "BookingStatus";
}
```

```razor
@* Areas/StellarAdmin/Views/Shared/DisplayTemplates/Compact/BookingStatus.cshtml *@
@using StellarAdmin.Areas.StellarAdmin
@using StellarAdmin.UI
@using Voyager.Admin
@using Voyager.Models
@inherits FieldDisplayView<BookingStatusDisplay>
@{
    var variant = Model switch
    {
        BookingStatus.Confirmed => BadgeVariant.Default,
        BookingStatus.Cancelled => BadgeVariant.Destructive,
        _ => BadgeVariant.Secondary,
    };
}
<sa-badge variant="@variant">@FormatValue()</sa-badge>
```

```csharp
columns.Add(booking => booking.Status, column => column.UseDisplay<BookingStatusDisplay>());
```

- The template needs `@using` for the display class's namespace (`Voyager.Admin` here) and for `StellarAdmin.Areas.StellarAdmin`, where `FieldDisplayView<TDisplay>` lives.
- The template's `Model` is the cell value (as `object?`), `Display` is the configured display, and `FormatValue()` formats the value (enum members by their `[Display(Name)]`, else their humanized names).
- The template needs the `StellarAdmin.UI` tag helpers: put it under `Areas/StellarAdmin/Views/` with an area `_ViewImports.cshtml` ([customization](customization.md#view-imports)), or add `@addTagHelper *, StellarAdmin.UI` to it.
- To show the same badge on a view page or as a form display field, add the same markup as `DisplayTemplates/BookingStatus.cshtml`, because display fields use `DisplayTemplates/`.
- Alternative: mark the property `[UIHint("BookingStatus")]` and write `DisplayTemplates/Compact/BookingStatus.cshtml` with `@model BookingStatus`. The hint then applies wherever the property is shown, and display fields require a `DisplayTemplates/BookingStatus.cshtml` too (a missing one throws).

## Empty values

A null or empty value shows the column's `EmptyText`, else `[DisplayFormat(NullDisplayText = "...")]`, else an empty cell. No display or template runs for it, unless the display renders empty values itself: `ImageDisplay` shows its placeholder tile, and a custom display can do the same by overriding `RendersEmptyValue` ([fields](fields.md#custom-displays)).
