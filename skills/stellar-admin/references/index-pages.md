# Index pages

The index page lists a resource's records. `resource.Index(index => ...)` configures the page (title, search, scopes, widgets) and adds its data layouts. A table shows the records in a data grid, with its columns, sort, paging and row details on the table's builder. An index without data layouts shows no records. Columns are in [columns](columns.md), editing and adding in the table's rows in [inline editing](inline-editing.md), and panels above, beside or below the list in [widgets](widgets.md#index-pages). Records as cards are in [cards](cards.md), and several tables, cards or partial views with a switcher are in [data layouts](layouts.md).

## Contents

- [Title and row action labels](#title-and-row-action-labels)
- [Search](#search)
- [Scopes](#scopes)
- [Sorting](#sorting)
- [Paging](#paging)
- [Row details](#row-details)
- [Custom data sources](#custom-data-sources)

```csharp
resource.Index(index =>
{
    index.Title = "All bookings";
    index.EnableSearch(term => booking => booking.Reference.Contains(term), search => search.Placeholder = "Search by reference");
    index.EnableScopes(scopes => { /* ... */ });
    index.AddTable("bookings", table =>
    {
        table.Columns(columns => { /* see columns.md */ });
        table.DefaultSortBy(booking => booking.DepartureDate);
        table.EnablePaging(paging => paging.PageSize = 10);
    });
});
```

Search, scopes, sorting and paging all update the data layout in place, keep each other's state in the URL, and reset to page 1 when the search or scope changes.

## Title and row action labels

| Property | Default |
| --- | --- |
| `index.Title` | The plural label |
| `index.CreateLabel` | `Create` |
| `index.EditLabel`, `index.ViewLabel`, `index.DeleteLabel` | `Edit {singular}`, `View {singular}`, `Delete {singular}` (row action labels) |
| `index.Width` | `PageContainerWidth.Full` (`StellarAdmin.UI`: `Small`, `Medium`, `Large`, `ExtraLarge`, `Full`) |

For inline-row button and toast labels (`SaveLabel`, `CancelLabel`, `CreatedMessage`, `SavedMessage`, `NotShownMessage`), see [inline editing](inline-editing.md#labels).

## Search

**EF Core:** pass a predicate factory. It receives the trimmed search text and returns a predicate, and it must translate through the provider:

```csharp
index.EnableSearch(term => booking =>
    booking.Reference.Contains(term) || booking.Customer!.Name.Contains(term));
```

- `Contains` follows the database's collation: case-sensitive on SQLite and on case-sensitive collations. For case-insensitive matching there, lower-case both sides: `term => { var lowered = term.ToLower(); return booking => booking.Reference.ToLower().Contains(lowered); }`.
- Reference paths such as `booking.Customer!.Name` translate to joins.
- Set the placeholder with the second argument, `search => search.Placeholder = "..."`. The default is `Search {plural label}...`.
- The search box renders in the controls bar above the list (beside any scopes). Typing searches after a short pause.

**Custom data sources:** call `index.EnableSearch()` (or with a placeholder callback). The text arrives as `ResourceListRequest.Search`, and the data source decides what matches.

## Scopes

Scopes are mutually exclusive subsets of a resource's records shown above the data layout. Only one is active at a time.

**EF Core:** the third argument is the predicate. A scope without one shows every record:

```csharp
index.EnableScopes(scopes =>
{
    scopes.Add("all", "All");
    scopes.Add("pending", "Pending", booking => booking.Status == BookingStatus.Pending);
    scopes.Add("confirmed", "Confirmed", booking => booking.Status == BookingStatus.Confirmed);
    scopes.Add("cancelled", "Cancelled", booking => booking.Status == BookingStatus.Cancelled);
    scopes.DefaultScope = "all";
});
```

- `Add(id, title, predicate)`: the id is the URL value (`?scope=pending`), the title is the label. The id is not parsed. Query text in it does nothing.
- `DefaultScope` selects the scope used when the URL names none or an unknown id. Without it, all records are shown until a scope is chosen, so set it to the all-records scope.
- The scope predicate combines with search.
- Scopes are navigation, not authorization: a user can request any scope. Restrict records with EF global query filters or a custom data source.

**Custom data sources:** `scopes.Add("pending", "Pending")` without a predicate. The selected id arrives as `ResourceListRequest.Scope`.

## Sorting

Opt each column of the table in with `Sortable()` and optionally set a default:

```csharp
table.Columns(columns =>
{
    columns.Add(booking => booking.DepartureDate, column => column.Sortable());
    columns.Add(booking => booking.Total, column => column.Sortable());
    columns.Add(booking => booking.Customer!.Name, column =>
    {
        column.Title = "Customer";
        column.Sortable(booking => booking.Customer!.Name.ToLower());   // sort by another expression
    });
});
table.DefaultSortBy(booking => booking.DepartureDate);               // ascending: soonest first
// or table.DefaultSortByDescending(booking => booking.Total);
```

- The default sort must select the property path of a sortable property column (not the expression passed to `Sortable(selector)`). A table cannot default-sort by a computed column, unlike cards. Otherwise the list uses the data source's order and a configuration problem is reported.
- Clicking a header toggles the direction.
- EF Core breaks ties with the primary key.

## Paging

```csharp
table.EnablePaging();                                    // 25 per page; 10, 25, 50, 100 to choose from
table.EnablePaging(paging =>
{
    paging.PageSize = 10;
    paging.PageSizes = [10, 20, 50];
});
```

A table's `PageSize` must be one of `PageSizes` (default 10, 25, 50, 100). Otherwise the panel adds it to the sizes and logs a configuration problem ([configuration problems](configuration-problems.md)). Set both when using another size: `paging.PageSize = 15; paging.PageSizes = [15, 30, 60];`. Without paging, every matching record is listed.

## Row details

A table's rows can expand to show more about a record. Each `EnableRowDetails` call replaces the previous one.

```csharp
// A partial rendered with the index, with the row's entity as its model
table.EnableRowDetails("_BookingSummary");

// EF Core: a projection loaded when the row first expands
table.EnableRowDetails("_BookingPricing", booking => new BookingPricing(booking.Total, booking.Travellers));

// A model loaded on expand by a handler implementing IResourceRowDetailHandler<BookingNotes>
table.EnableRowDetails<BookingNotes, BookingNotesHandler>("_BookingNotes");

// Two or more panels render in an accordion, all closed when the row expands
table.EnableRowDetails(panels =>
{
    panels.Add("Summary", "_BookingSummary", panel => { panel.Name = "summary"; panel.Icon = "receipt"; });
    panels.Add("Pricing", "_BookingPricing", booking => new BookingPricing(booking.Total, booking.Travellers));   // EF Core projection
    panels.Add<BookingNotes, BookingNotesHandler>("Notes", "_BookingNotes");
});
```

- Panels that load on demand (EF Core projections and handler panels) load when first opened (or, as tabs, when their tab is first selected). EF Core's `panels.Add(title, partialName, select)` overload projects the row's entity to the partial's model on demand (with an optional configure callback overload).
- Each panel has `Icon` (shown before its title) and `Name` (unique identifier among the row's panels, defaulting to the title in lower case with dashes in place of spaces and punctuation). An empty or duplicate `Name` reports a configuration problem and leaves the panel out.
- `details.PanelLayout` (namespace `StellarAdmin.Resources`) changes the layout: `ResourceRowDetailPanelLayout.Accordion()` (the default, any number open), `Accordion(ResourceRowDetailAccordionExpandMode.Single)` (one open at a time), `Tabs()` (muted background) or `Tabs(ResourceRowDetailTabStyle.Line)` (underline).
- The first type argument is the partial's model, and the handler must implement `IResourceRowDetailHandler<TModel>` for it. The compiler checks this.
- Put the partials in `Areas/StellarAdmin/Views/{slug}/` or `Areas/StellarAdmin/Views/Shared/`, with an area `_ViewImports.cshtml` ([customization](customization.md#view-imports)).
- The callback overloads configure presentation: `details => { details.Emphasis = DataGridRowDetailEmphasis.Rail; details.ExpandMode = DataGridRowDetailExpandMode.Single; details.RowClick = true; }`. Other settings: `Animate`, `Divider` (`DataGridRowDetailDivider`), `Inset`, `Toggle`, `PanelLayout`. The `DataGridRowDetail*` enums are in `StellarAdmin.UI`.
- Row details are for per-row information. Content for the whole page, such as a summary above the table, belongs in a [widget](widgets.md#index-pages).

## Custom data sources

For a resource registered with `AddResource<T>`, `EnableSearch()` and `scopes.Add(id, title)` only configure the UI. The data source receives `ResourceListRequest` with `Search`, `Scope`, `Sort` (`Field` is the column's property name) and `Paging`, applies them before paging, and returns the total count of matches. See [resources](resources.md#custom-data-sources).
