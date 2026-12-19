# Customization

Add to or replace generated pages with Razor views in the app, change labels for every resource, and override the panel's editor and display templates. For your own pages in the admin layout, see [sidebar](sidebar.md#host-pages-in-the-admin-layout).

## Contents

- [View imports](#view-imports)
- [Overriding a page](#overriding-a-page)
- [Home page](#home-page)
- [Environment indicator](#environment-indicator)
- [Add content to a generated page](#add-content-to-a-generated-page)
- [Page tag helpers and slots](#page-tag-helpers-and-slots)
- [Global labels](#global-labels)
- [Configure StellarAdmin.UI](#configure-stellaradminui)
- [Template overrides](#template-overrides)

## View imports

The panel's own `_ViewImports.cshtml` is compiled into the package and doesn't apply to the app's views. Any app view under `Areas/StellarAdmin/Views/` (overrides, partials, display templates) needs the app's own:

```razor
@* Areas/StellarAdmin/Views/_ViewImports.cshtml *@
@using StellarAdmin
@using StellarAdmin.UI
@using StellarAdmin.Areas.StellarAdmin
@using StellarAdmin.Areas.StellarAdmin.ViewModels
@using Voyager.Models
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
@addTagHelper *, StellarAdmin.UI
@addTagHelper *, StellarAdmin
```

Without it, `<sa-index-page>` and other tags are emitted as literal text: the page builds and returns 200 but shows nothing where the tag was. Raw `<sa-` tags in the page's HTML are the sign of it. The panel's `_ViewStart.cshtml` still applies, so overrides get the admin layout automatically.

## Overriding a page

Add a view named after the action in a folder named by the resource's **slug**: `Areas/StellarAdmin/Views/Bookings/Index.cshtml` for `/stellaradmin/bookings` (the match ignores case). The folder follows the slug, not the type name, so a resource registered as `"reservations"` uses `Views/Reservations/`.

| Page | App view | Model | Shared fallback |
| --- | --- | --- | --- |
| Index | `Areas/StellarAdmin/Views/{slug}/Index.cshtml` | `ResourceIndexPageViewModel<TResource>` | `ResourceIndex.cshtml` |
| Create | `Areas/StellarAdmin/Views/{slug}/Create.cshtml` | `ResourceFormPageViewModel` | `ResourceCreate.cshtml` |
| Edit | `Areas/StellarAdmin/Views/{slug}/Edit.cshtml` | `ResourceFormPageViewModel` | `ResourceEdit.cshtml` |
| View | `Areas/StellarAdmin/Views/{slug}/View.cshtml` | `ResourceViewPageViewModel` | `ResourceView.cshtml` |

- Models are in `StellarAdmin.Areas.StellarAdmin.ViewModels`. Use these public types, not the interfaces in `.Internal`.
- Lookup is normal MVC view lookup, so `Areas/StellarAdmin/Views/Shared/ResourceIndex.cshtml` overrides the index of every resource.
- Override to add to a page. Keep `<sa-index-page>`, `<sa-form-page>` or `<sa-view-page>` to render the standard content rather than rebuilding data grids and forms.

## Home page

In Development, the panel's home page (`/stellaradmin`) is a setup checklist: it shows which of resources, protection, name and logo, user menu, theme and sidebar the app has configured, with the code and instructions for a coding agent for each step. In other environments it links to the resources the user can open, or says the panel has no pages yet. With [widgets](widgets.md), it shows the widgets in place of the links, and in Development below the checklist.

Turn the checklist off to show the same page as other environments in Development:

```csharp
builder.Services.AddStellarAdmin(admin =>
{
    admin.ConfigureHomePage(home => home.ShowSetupChecklist = false);
});
```

To replace the home page in every environment, add `Areas/StellarAdmin/Views/Home/Index.cshtml` to the app. Its model is internal, so don't declare `@model`. Inject services or use a view component for the page's data. It needs the [view imports](#view-imports) like any other override.

## Environment indicator

Show which environment the app runs in on every panel page: a stripe, a frame or a banner across the top of the window. There is one indicator. Call `EnableEnvironmentIndicator` only in the environments that should show it, however the app determines its environment. Not calling it shows nothing.

```csharp
var environment = builder.Configuration["Deployment:Environment"];

builder.Services.AddStellarAdmin(admin =>
{
    if (environment == "live")
    {
        admin.EnableEnvironmentIndicator(EnvironmentIndicator.Banner("Live", banner =>
        {
            banner.Color = EnvironmentColor.Danger;
            banner.Description = "Changes affect live customers";
        }));
    }
    else if (environment == "test")
    {
        admin.EnableEnvironmentIndicator(EnvironmentIndicator.Stripe("Testing", stripe =>
        {
            stripe.Color = EnvironmentColor.Warning;
            stripe.TabSize = EnvironmentIndicatorTabSize.Large;
        }));
    }
});
```

| Factory | Shows | Settings |
| --- | --- | --- |
| `EnvironmentIndicator.Stripe(label)` | A thin bar across the top, with the label on a tab | `Color`, `TabSize` |
| `EnvironmentIndicator.Frame(label)` | A border around the window, with the label on a tab at the top | `Color`, `TabSize` |
| `EnvironmentIndicator.Banner(label)` | A bar across the top with the label and an optional `Description`. The page and sidebar move down | `Color`, `Description` |

- `Color` is `EnvironmentColor.Neutral` (the default), `Info`, `Success`, `Warning` or `Danger`, which follow the theme and dark mode, or `EnvironmentColor.Custom("#7c3aed")` and `EnvironmentColor.Custom("#7c3aed", "#c4b5fd")` with a second colour for dark mode. The text colour is chosen automatically.
- `TabSize` is `EnvironmentIndicatorTabSize.Small`, `Medium` (the default), `Large` or `ExtraLarge`.
- The types are in the `StellarAdmin` namespace. Pages outside the panel, such as the app's sign-in pages, don't get the indicator. Add `<sa-environment-stripe>`, `<sa-environment-frame>` or `<sa-environment-banner>` from StellarAdmin.UI to their layout.

## Add content to a generated page

For summaries, stats or panels above, beside or below a list, prefer [widgets](widgets.md#index-pages) (such as `WidgetPlacement.Top`). Use a page override for custom markup outside widget placements or for custom header actions.

A summary above the Bookings list:

```razor
@* Areas/StellarAdmin/Views/Bookings/Index.cshtml *@
@model ResourceIndexPageViewModel<Booking>
@using Microsoft.EntityFrameworkCore
@inject Voyager.Data.VoyagerDbContext Db
@{
    ViewData["Title"] = Model.Title;
    var pending = await Db.Bookings.CountAsync(booking => booking.Status == BookingStatus.Pending);
}

<sa-page-container>
    <sa-alert>
        <sa-alert-title>@pending @(pending == 1 ? "booking is" : "bookings are") awaiting confirmation</sa-alert-title>
    </sa-alert>
</sa-page-container>

<sa-index-page model="Model" />
```

- `Model.Items` holds only the current page of records, so compute totals with your own query, as above.
- `sa-index-page` has no slot between its header and the data layout. Content goes above or below the whole page, or into the header action slots.
- Set `ViewData["Title"]` yourself. The built-in view sets it to `Model.Title`.
- Search, scopes, sorting and paging keep working: they replace only the data layout.
- Don't put page-level content in row details, because those render once per row.

## Page tag helpers and slots

| Tag | Attributes | Slots |
| --- | --- | --- |
| `<sa-index-page>` | `model`, `view` | `pre-page-actions`, `post-page-actions` (beside the Create button) |
| `<sa-form-page>` | `model`, `view` | `pre-form-fields`, `post-form-fields`, `form-leading-actions`, `pre-form-actions`, `post-form-actions` (in the page header, beside Cancel and the submit button, which belong to the form through its `form` attribute) |
| `<sa-view-page>` | `model`, `view` | `pre-page-actions`, `post-page-actions`, `pre-view-fields`, `post-view-fields` |

Fill a slot with `<sa-slot-content>` inside the tag:

```razor
@model ResourceViewPageViewModel
@{ ViewData["Title"] = Model.Title; }

<sa-view-page model="Model">
    <sa-slot-content name="post-page-actions">
        <sa-link-button href="@($"/invoices/{Model.EntityId}")" variant="ButtonVariant.Outline">Invoice</sa-link-button>
    </sa-slot-content>
    <sa-slot-content name="post-view-fields">
        <sa-card><sa-card-content>Payment history goes here.</sa-card-content></sa-card>
    </sa-slot-content>
</sa-view-page>
```

The edit page has no Delete button. To add one, override Edit and put a `ButtonVariant.OutlineDestructive` button inside `<sa-alert-dialog-trigger for="delete-confirm-dialog">` in `form-leading-actions`, then render `<partial name="_FormDeleteDialog" model="Model.Delete" />` after `<sa-form-page>` (both only when `Model.Delete` isn't null). `view="_MyIndexPage"` renders the tag through your own partial instead of the built-in one. In a view or form page partial, keep `<partial name="_PageSummary" />` after the title to show the [record summary](view-pages.md#record-summary).

## Global labels

Change label patterns for every resource with `ConfigureResourceLabels`. Each callback receives a `ResourceLabelContext` with `SingularLabel` and `PluralLabel`. Page-level settings (`create.Title`, `index.Title`) still win.

```csharp
admin.ConfigureResourceLabels(labels =>
{
    labels.Index(index =>
    {
        index.CreateLabel = resource => $"New {resource.SingularLabel.ToLower()}";
        index.SearchPlaceholder = resource => $"Find {resource.PluralLabel.ToLower()}";
    });
    labels.Create(create => create.SubmitLabel = _ => "Save");
    labels.Edit(edit => edit.SubmitLabel = _ => "Save changes");
    labels.Delete(delete => delete.ConfirmLabel = _ => "Yes, delete");
    labels.Lookup(lookup => lookup.ChooseLabel = context => $"Select {context.FieldLabel}");
    labels.ListEditor(list => list.AddText = context => $"Add to {context.FieldLabel.ToLower()}");
});
```

| Group | Labels |
| --- | --- |
| `Index` | `Title`, `CreateLabel`, `EditLabel`, `ViewLabel`, `DeleteLabel`, `SearchPlaceholder`, `SaveLabel`, `CancelLabel`, `SavedMessage`, `CreatedMessage`, `NotShownMessage` |
| `Create`, `Edit` | `Title`, `SubmitLabel`. `Create` also has `AddAnotherLabel` |
| `View` | `Title` |
| `Delete` | `Title`, `Message`, `ConfirmLabel`, `CancelLabel`, `PendingAnnouncement` (what screen readers hear while a delete from the index page runs) |
| `Lookup` | `ChooseLabel`, `ClearLabel`, `CreateLabel`, `SearchLabel`, `SelectedLabel`, `LoadMoreLabel`, `MinimumSearchLengthMessage`, `NoResultsTitle`, `NoResultsDescription`, `ErrorTitle`, `ErrorDescription`, `RetryLabel` (`LookupLabelContext`) |
| `ListEditor`, `DictionaryEditor` | `AddText`, `EmptyText`, `NoneText`, `CountText`, `FullText`, `TooFewText`, `DuplicateText`, `PatternText`, `MaxLengthText`, `RangeText`, `RemoveLabel`. `ListEditor` also has `ItemLabel` and `MoveLabel`, and `DictionaryEditor` `KeyLabel`, `ValueLabel` and `RequiredText` (`ListEditorLabelContext`, `DictionaryEditorLabelContext`). `{n}`, `{count}` and `{value}` in a text are filled in as rows change |
| `Sheet` | `SaveErrorDescription`, `ErrorTitle`, `ErrorDescription`, `RetryLabel` (plain strings) |

This is the only localization mechanism, and there is no `IStringLocalizer` integration. Field labels come from `[Display(Name)]`, which supports resource types.

## Configure StellarAdmin.UI

`AddStellarAdmin()` registers `StellarAdmin.UI` automatically, so configure UI services through `admin.ConfigureUI(ui => ...)` instead of calling `AddStellarAdminUI()` separately:

```csharp
using StellarAdmin.UI;

builder.Services.AddStellarAdmin(admin =>
{
    admin.ConfigureUI(ui =>
    {
        ui.AddIconPack<MyIconPack>();
        ui.ConfigureForms(forms => forms.SectionLayout = FormSectionLayout.Card);
        ui.ConfigureDataGrids(grids => grids.FrozenEmphasis = DataGridFrozenEmphasis.Line);
    });
});
```

- Icons: `ui.AddIcon(name, iconDefinition)` adds or replaces a single icon, `ui.AddIconPack<TIconPack>()` (with an optional `IconPackOptions` callback) registers an icon pack and its semantic mappings, and `ui.ClearIcons()` removes previously registered icons so a replacement pack can replace the default Lucide set.
- Form defaults: `ui.ConfigureForms(forms => forms.SectionLayout = ...)` sets the default `FormSectionLayout` (`Split` by default, or `Stacked` or `Card`) for form and view sections that don't specify their own.
- Data grid defaults: `ui.ConfigureDataGrids(grids => grids.FrozenEmphasis = ...)` sets the default `DataGridFrozenEmphasis` (`Tinted` by default, or `Line`) for data grids and admin tables that don't specify their own.

## Template overrides

Add a view at the same path to replace the panel's markup everywhere:

| What | Path |
| --- | --- |
| A built-in editor, in forms | `Areas/StellarAdmin/Views/Shared/EditorTemplates/Editors/{Name}.cshtml` (`TextInput`, `Select`, `RadioGroup`, ...) |
| A built-in editor, in inline grid rows | `Areas/StellarAdmin/Views/Shared/EditorTemplates/Compact/Editors/{Name}.cshtml` |
| A built-in display, in forms and view pages | `Areas/StellarAdmin/Views/Shared/DisplayTemplates/Displays/{Name}.cshtml` |
| A built-in display, in index cells | `Areas/StellarAdmin/Views/Shared/DisplayTemplates/Compact/Displays/{Name}.cshtml` |
| The environment indicator | `Areas/StellarAdmin/Views/Shared/_EnvironmentIndicator.cshtml` (model: `EnvironmentIndicator`) |
| A row details partial | `Areas/StellarAdmin/Views/{slug}/_Name.cshtml` or `Shared/` |

Start from the behaviour you need rather than copying internals, because the built-in templates use internal view data that may change between versions. The sidebar's view is not a supported extension point.
