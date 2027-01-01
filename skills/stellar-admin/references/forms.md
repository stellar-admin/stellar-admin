# Create and edit forms

`resource.AllowCreate(create => ...)` and `resource.AllowEdit(edit => ...)` generate the create and edit pages from the fields you configure. Don't write these pages by hand. Choosing editors is covered in [editors](editors.md), display fields in [fields](fields.md), and foreign keys in [relationships](relationships.md). A small resource can be edited and added in the index table's rows instead ([inline editing](inline-editing.md)). Panels above, beside or below a form, such as context for the record being edited, are [widgets](widgets.md#view-create-and-edit-pages).

## Contents

- [Fields](#fields)
- [Page settings](#page-settings)
- [Defaults and generated values](#defaults-and-generated-values)
- [Save and add another](#save-and-add-another)
- [Sharing fields between create and edit](#sharing-fields-between-create-and-edit)
- [Layout: columns, sections and groups](#layout-columns-sections-and-groups)
- [Value conversion](#value-conversion)
- [Validation](#validation)
- [EF Core form events](#ef-core-form-events)
- [Custom create and edit models](#custom-create-and-edit-models)
- [Fields without a setter](#fields-without-a-setter)

## Fields

```csharp
resource.AllowCreate(create => create.Fields(fields =>
{
    fields.Add(booking => booking.Destination);
    fields.Add(booking => booking.DepartureDate, field => field.Title = "Departs on");
    fields.Add(booking => booking.Notes).Description = "Visible to staff only.";
}));
```

- Fields start empty. Only configured fields are shown and bound. Other properties keep their values (the factory's on create, the stored values on edit).
- A field selects a settable property of the model (or of a wrapped entity or EF Core owned/complex type). An EF Core many-to-many navigation is the exception: it needs no setter ([relationships](relationships.md#many-to-many-with-lookupselecteditor)). Paths through reference navigations to other entities (`b => b.Customer.Name`) are only for display fields.
- The editor comes from the property's type and data annotations unless an editor method such as `UseTextareaEditor()` chooses one ([editors](editors.md)).
- Label: `field.Title`, else `[Display(Name)]`, else the property name split into words (`DepartureDate` reads "Departure Date"), as index headers show it.
- Call `HideLabel()` to hide the label visually while keeping it for screen readers and validation messages (useful inside a titled section). Checkbox and toggle editors (including default non-nullable `bool` fields) ignore `HideLabel()` and log a configuration problem.
- Validation and binding messages name a field by its label, `Title` included ("The Departure Date field is required.").
- Help text: `field.Description`, else `[Display(Description)]`.
- `fields.Add(selector)` returns the field builder, and `fields.Add(selector, field => ...)` returns the fields builder. `fields.Clear()` removes earlier fields.
- On edit, the key property is never bound, even if configured.

## Page settings

| Property | Create default | Edit default |
| --- | --- | --- |
| `Title` | `Create {singular label}` | The record's title (`UseTitle` or convention), else `Edit {singular label}` |
| `SubmitLabel` | `Create {singular label}` | `Save {singular label}` |
| `SectionLayout` | The app-wide forms setting (`Split` by default) | The app-wide forms setting (`Split` by default) |
| `Width` | `PageContainerWidth.Large` | `PageContainerWidth.Large` |

The edit page also shows the resource's record summary under its title. Call `edit.Summary(...)` to replace it or `edit.Summary(summary => summary.Clear())` to hide it ([view pages](view-pages.md#record-summary)).

`SectionLayout` is a `FormSectionLayout` from `StellarAdmin.UI`: `Split` (the default, title and description beside the fields), `Stacked` or `Card`. Leave it unset when you want `Split`. Set another default for every form and view page with `admin.ConfigureUI(ui => ui.ConfigureForms(forms => forms.SectionLayout = FormSectionLayout.Card))`, or override one section with `section.Layout`.

`Width` is a `PageContainerWidth` from `StellarAdmin.UI`: `Small`, `Medium`, `Large` (the default), `ExtraLarge` or `Full`. Set `ExtraLarge` or `Full` on wide forms or forms with `WidgetPlacement.Aside` widgets.

## Defaults and generated values

New records come from the entity's parameterless constructor. Use `UseFactory` for defaults and generated values instead of hidden fields:

```csharp
resource.AllowCreate(create =>
{
    create.UseFactory(() => new Booking
    {
        Reference = $"VT-{Random.Shared.Next(0, 1_000_000):D6}",
        DepartureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(14)),
    });
    create.Fields(fields => { /* Reference is not a field, so the generated value is kept */ });
});
```

- Without a factory, `DateOnly` and `DateTime` fields start at 0001-01-01.
- Initialize required EF Core owned or complex types in `UseFactory` as well (for example `Address = new Address { ... }`) so nested fields don't bind against a null object on create.
- The factory runs for both the GET and the POST, so a generated value shown on the form (as a display field) is regenerated on save. Generate values that must match what the user saw in a create handler instead.
- Values the database generates (identity keys, defaults) need nothing.

## Save and add another

For entering several records in a row, `EnableAddAnother` adds a "Save and add another" button before submit. It saves, shows the "added" toast and opens a fresh create form focused on its first field. `KeepForNext` carries a field's saved value into the next record while other fields reset from the factory:

```csharp
resource.AllowCreate(create =>
{
    create.Fields(fields =>
    {
        fields.Add(tour => tour.Name);
        fields.Add(tour => tour.DestinationId);
        fields.Add(tour => tour.Days);
    });
    create.EnableAddAnother(another =>
    {
        another.KeepForNext(tour => tour.DestinationId);
        another.KeepForNext(tour => tour.Days);
        another.Label = "Save, then the next tour"; // optional; default "Save and add another"
    });
});
```

- It is off by default. One call covers the create page and, with a table's `EnableInlineCreate()`, the inline create row ([inline editing](inline-editing.md#save-and-add-another)).
- `KeepForNext` must name an editable field of the create form. Otherwise it is ignored and a configuration problem is logged.
- The toast text is `index.CreatedMessage` ([inline editing](inline-editing.md#labels)), and the default label comes from `labels.Create(create => create.AddAnotherLabel = ...)`.
- The remote sheet opened from a lookup has no such button: it closes and selects the created record.

Create and edit pages also take keyboard shortcuts: Ctrl+Enter or Cmd+Enter saves, and Ctrl+Shift+Enter or Cmd+Shift+Enter saves and adds another. A plain Enter in a field still presses the submit button, not "Save and add another".

## Sharing fields between create and edit

Create and edit have separate field lists. Share them with a helper method using builder types from `StellarAdmin.Resources.Builders`:

```csharp
using StellarAdmin.Resources.Builders;

resource.AllowCreate(create => create.Fields(BookingFields));
resource.AllowEdit(edit => edit.Fields(fields =>
{
    fields.AddDisplayField(booking => booking.Reference);
    fields.Add(booking => booking.Status);
    BookingFields(fields);
}));

static void BookingFields(ResourceFieldsBuilder<Booking> fields)
{
    fields.Add(booking => booking.Destination);
    fields.Add(booking => booking.DepartureDate);
}
```

## Layout: columns, sections and groups

Forms lay out fields on a grid. The form, each section and each group set their own column count, and each field, section and group sets how many parent columns it spans.

```csharp
edit.Fields(fields =>
{
    fields.Columns(columns => columns.Large(2));         // two columns side by side on wide screens

    fields.AddSection("Trip", section =>
    {
        section.Description = "Where and when.";
        section.Columns(2);
        section.Add(booking => booking.Destination).ColumnSpanFull();
        section.Add(booking => booking.DepartureDate);
        section.Add(booking => booking.Travellers);
    });

    fields.AddSection("Customer", section =>
    {
        section.Add(booking => booking.CustomerId);
        section.Add(booking => booking.Notes);
    });

    fields.AddGroup(group =>
    {
        group.ColumnSpanFull();
        group.Columns(3);
        group.Add(booking => booking.Status);
        group.Add(booking => booking.Cabin);
    });
});
```

| Item | Members |
| --- | --- |
| Form (`fields`) | `Columns`, `Add`, `AddSection`, `AddGroup`, `AddDisplayField`, `AddDetails`, `Clear` |
| Section (`AddSection(title, ...)`) | Everything on the form, plus `Description`, `Layout`, `ColumnSpan`, `ColumnSpanFull`, `ColumnStart` |
| Group (`AddGroup(...)`) | Everything on the form, plus `ColumnSpan`, `ColumnSpanFull`, `ColumnStart` (no title or border) |
| Field | `Title`, `Description`, `ReadOnly`, `Disabled`, `HasConversion`, `Use…Editor` methods, `UseEditor<TEditor>`, `DependsOn`, `ColumnSpan`, `ColumnSpanFull`, `ColumnStart` |

- Breakpoints: `Base`, `Small` (30rem), `Medium` (40rem), `Large` (56rem). They measure the grid's own width, not the viewport, so a narrow section or a remote sheet keeps fewer columns.
- `Columns(n)` is one column below `Medium` and `n` from `Medium`. `Columns(columns => columns.Small(2).Large(3))` sets each breakpoint, and unset ones inherit from the next smaller. Counts are 1 to 12 (default 1).
- `ColumnSpan(n)`, `ColumnSpan(span => span.Medium(2))`, `ColumnSpanFull()` (and `BaseFull()`, `SmallFull()`, `MediumFull()`, `LargeFull()` on the span builder). A span wider than the grid is reduced.
- `ColumnStart(n)` or `ColumnStart(start => start.Medium(1).Large(3))` places an item, with 1 starting a new row. `SmallAuto()`, `MediumAuto()` and `LargeAuto()` return to normal flow.
- Items fill the grid in configuration order, which is also the tab order.
- Sections nest, and a section or group can hold display fields beside editable fields. There are no tabs or wizard steps.

## Value conversion

When a property is stored in one shape (such as a space-delimited string or JSON text) and edited in another (such as a multi-select or a list), call `HasConversion(convert, convertBack)` on the field instead of writing a wrapper model and save hooks:

```csharp
fields
    .Add(setting => setting.Domain)
    .HasConversion(
        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
        convertBack: values => string.Join(' ', values)
    )
    .DependsOn(setting => setting.Provider)
    .UseSelectEditor(select => select.UseItems((setting, _, _) => Task.FromResult(GetDomains(setting.Provider))));
```

- `convert` turns the property's value (`TValue`) into the shape the editor works with (`TConverted`). `convertBack` turns the bound editor value back into `TValue` before saving. Both type arguments are inferred from the field and lambdas.
- The editor, inline grid editor, startup editor checks and collection validation all see `TConverted`, while data annotations on the property (`[Required]`, `[MaxLength]`) validate the converted-back `TValue`. When `TConverted` is a complex type or collection of objects (such as a JSON column edited as `List<PricingOption>`), `IObjectModelValidator` also validates data annotations on the converted items and preserves posted rows on validation failure.
- Works with any editor (`SelectEditor`, `CheckboxGroupEditor`, `ToggleGroupEditor`, `ToggleEditor`, `ListEditor`, `DictionaryEditor`), inline editing, `KeepForNext`, and when the converted field is a `DependsOn` parent.
- Custom editors for converted collections should emit `<input type="hidden" name="__sa_collection.{prefix}" value="true" />` so deleting all rows binds an empty collection, and prefer `ViewData.ModelState[key]?.AttemptedValue` so cleared numeric inputs stay blank when the form redisplays with errors.
- Call order on the field builder doesn't matter: `HasConversion(...)` can be called before or after `Use…Editor(...)`, `DependsOn(...)` or layout calls.
- If `convertBack` throws (for example `FormatException`), the message is shown as a validation error under the field and the save does not run.

## Validation

Model validation runs on every post, including data annotations (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[Compare]`) and `IValidatableObject`. Invalid posts redisplay the form with the entered values and errors and don't reach the data source. Errors returned by a data source or handler through `ResourceOperationResult.ValidationFailed(field, message)` are shown the same way ([resources](resources.md#operation-results)).

For async or reusable validation rules (such as cross-row database checks or plugging in an existing validation library), implement `IResourceValidator<TResource>` from `StellarAdmin.Resources`:

```csharp
using StellarAdmin.Resources;

public sealed class BookingValidator(VoyagerDbContext db) : IResourceValidator<Booking>
{
    public async Task ValidateAsync(ResourceValidationContext<Booking> context, CancellationToken cancellationToken)
    {
        var duplicate = await db.Bookings.AnyAsync(
            booking => booking.Id != context.Resource.Id && booking.Reference == context.Resource.Reference,
            cancellationToken
        );

        if (duplicate)
        {
            context.Fail(booking => booking.Reference, "That booking reference is already in use.");
        }
    }
}
```

- `ResourceValidationContext<TResource>` exposes `Resource`, `Operation` (`ResourceValidationOperation.Create` or `ResourceValidationOperation.Edit`), `Services`, `Errors`, and three `Fail` overloads: `Fail(message)` for a form summary error, `Fail(fieldName, message)` for a runtime property path (`null` or whitespace adds a summary error), and `Fail(resource => resource.Property, message)` for a strongly typed field error. Call `Fail` multiple times to accumulate all errors.
- **DI discovery.** Any `IResourceValidator<TResource>` registered in DI (including open generics via `services.AddScoped(typeof(IResourceValidator<>), typeof(...))`) is discovered and run automatically on both create and edit forms.
- **Explicit registration.** Call `resource.UseValidator<TValidator>()` to run a validator on both create and edit, or `create.UseValidator<TValidator>()` / `edit.UseValidator<TValidator>()` for form-specific or wrapped-model validators (`IResourceValidator<TModel>`). `UseValidator` registers `TValidator` as scoped automatically (`TryAddScoped`). A validator registered both in DI and with `UseValidator` runs only once.
- **EF Core timing.** Validators run inside the save transaction after `CopyFieldsAsync` and after `OnCreating` / `OnUpdating` (skipped if the event already called `Fail` or `Handled`), immediately before `SaveChangesAsync`. On edit, `IResourceValidator<TEntity>` receives the tracked entity with its key and unconfigured properties populated. Any failure clears the change tracker and rolls back the transaction. On wrapped models (`AllowCreate<TModel>(m => m.Entity, ...)` / `AllowEdit<TModel>(m => m.Entity, ...)`), entity-relative field names reported by `IResourceValidator<TEntity>` are prefixed with `{EntityProperty}.` automatically.
- **Non-EF resources.** Validators run after configured fields are bound and before `CreateAsync` / `UpdateAsync`, across create, edit, remote create sheets and inline rows.

To plug in an existing library such as FluentValidation without per-resource boilerplate, register one open-generic adapter in `Program.cs`. Inject `IEnumerable<IValidator<TResource>>` so resources without a FluentValidation validator resolve cleanly to an empty sequence:

```csharp
using FluentValidation;
using StellarAdmin.Resources;

public sealed class FluentValidationResourceValidator<TResource>(IEnumerable<IValidator<TResource>> validators)
    : IResourceValidator<TResource>
{
    public async Task ValidateAsync(ResourceValidationContext<TResource> context, CancellationToken cancellationToken)
    {
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(context.Resource, cancellationToken);
            foreach (var error in result.Errors)
            {
                context.Fail(error.PropertyName, error.ErrorMessage);
            }
        }
    }
}

// Program.cs
builder.Services.AddScoped(typeof(IResourceValidator<>), typeof(FluentValidationResourceValidator<>));
```

Inputs post as `Entity.{Property}` (with a `Sheet` prefix in a lookup remote sheet), which matters only for tests posting forms directly. Every post needs the page's antiforgery token.

## EF Core form events

On an EF Core resource, `AllowCreate` and `AllowEdit` return builders with `Events(...)` and `UseEvents<TEvents>()`. Use them for audit rows, values the form doesn't show, defaults that need services, rules that compare old and new values, saving through a service such as `UserManager`, and side effects after the save. The EF data source still copies the configured fields, binds many-to-many fields and reports concurrency conflicts.

```csharp
resource.AllowEdit(edit =>
{
    edit.Fields(fields =>
    {
        fields.Add(tour => tour.Name);
        fields.Add(tour => tour.Price);
    });
    edit.Events(events =>
        events.OnUpdating = (context, _) =>
        {
            var original = context.Entry.Property(tour => tour.Price).OriginalValue;
            if (context.Entity.Price < original / 2)
            {
                context.Fail(tour => tour.Price, "The price can't drop by more than half in one change.");
            }

            return Task.CompletedTask;
        });
});
```

| Event | Runs | Use for |
| --- | --- | --- |
| `OnInitialized` (create) | After the factory, wherever a create form is shown: the create page, a new inline row, a lookup's remote sheet, the next form after save and add another (before the kept values). Not for a submitted form. | Defaults the user sees and can change, from services or the database. |
| `OnCreating`, `OnUpdating` | After the form's values are on the entity the context tracks, before `SaveChanges`, in one transaction with the save. | Audit rows (`context.Db.Add(...)`), values the form doesn't show (`CreatedBy`), rules, saving through a service. |
| `OnCreated`, `OnUpdated` | After the save is committed. | Emails and other side effects. An exception is logged and the form continues as saved. |
| `OnLoaded` (edit) | Each time the edit form loads the record, including before a submitted form is bound. | Filling form-only fields of a wrapped model. |

- Every context has `Db`, `Entity`, `Model` and `Services`. With a plain form, `Model` and `Entity` are the same object.
- The saving context adds `Entry` (original and current values), `Fail(message)` for a form error, `Fail(fieldName, message)` for a runtime model-relative property path (`null` or whitespace adds a form error), `Fail(model => model.Property, message)` for a strongly typed field error, `Handled()` when the event saved the record itself, and `ReplaceWith(replacement)` for append-only or versioned updates where the event archives `context.Entity` (reverting `context.Entry.CurrentValues.SetValues(context.Entry.OriginalValues)` and setting an archive flag) and inserts a new row (`context.Db.Add(next); context.ReplaceWith(next);`). When `ReplaceWith` is called, validators run against `replacement`, `OnUpdated` receives `replacement`, and the operation returns `replacement`'s key so redirects and inline row edits follow the new key. `Fail` can be called multiple times and rolls back everything, including what the event saved. For reusable or async validation across both create and edit, prefer `IResourceValidator<TResource>` ([validation](#validation)).
- The after-save events have no `Fail` or `Handled` because the record is already saved.
- `UseEvents<TEvents>()` takes a class deriving from `EfCoreCreateEvents<TEntity, TModel>` or `EfCoreEditEvents<TEntity, TModel>` that overrides `CreatingAsync`, `UpdatingAsync` and the other hooks. It is registered as a scoped service (taking dependencies via its constructor) and replaces delegates set with `Events`.
- `Fields(...)` returns the core builder, so call `Events` as its own statement rather than chained after `Fields`.
- For EF Core resource-level query interception and delete events, see [EF Core query events](resources.md#ef-core-query-events) and [delete](resources.md#delete).

### Wrapped form models

A form that needs fields the entity doesn't have (a reason for the change, a password) wraps the entity in a model of its own, and names the property that holds it:

```csharp
public sealed class EditTourModel
{
    public Tour Tour { get; set; } = null!;

    [Required, StringLength(500)]
    public string Reason { get; set; } = "";
}

resource.AllowEdit<EditTourModel>(model => model.Tour, edit =>
{
    edit.Fields(fields =>
    {
        fields.Add(model => model.Tour.Name);
        fields.Add(model => model.Tour.DestinationId);
        fields.Add(model => model.Tour.Tags).UseCheckboxGroupEditor();
        fields.Add(model => model.Reason);
    });
    edit.Events(events =>
        events.OnUpdating = (context, _) =>
        {
            context.Db.Add(new TourAudit { TourId = context.Entity.Id, Reason = context.Model.Reason });

            return Task.CompletedTask;
        });
});
```

- Fields under the entity's property save, look up, infer their resource and bind many-to-many as they do on the entity's own form. The other fields reach the events only.
- The create model's property must hold a new entity (`public Tour Tour { get; set; } = new();`, or `UseFactory`). The edit model is created with its parameterless constructor and holds the stored entity, which isn't tracked in `OnLoaded`.
- In `OnUpdating`, `context.Model.Tour` is the tracked entity, the same object as `context.Entity`.
- Labels of entity fields come from the entity's properties, not the form model's `[Display]`. Set `field.Title` where needed. Validate entity fields with attributes on the entity, or with `IValidatableObject` on the form model using the field's path (`new ValidationResult(message, ["Tour.Name"])`).
- Index columns match wrapped fields without the property's name, so `model.Tour.Name` is edited inline by the `Name` column. A `[Required]` form-only property needs a field and column for an inline create row.
- Inputs post as `Entity.Tour.Name`.

## Custom create and edit models

When the form doesn't map one-to-one onto the entity and an EF Core resource's [form events](#ef-core-form-events) don't fit, or the resource has a custom data source, pair a form model with a handler:

```csharp
resource.AllowCreate<NewCustomerForm, NewCustomerHandler>(create => create.Fields(fields =>
{
    fields.Add(form => form.Name);
    fields.Add(form => form.Email);
    fields.Add(form => form.Password);
    fields.Add(form => form.ConfirmPassword);
}));

resource.AllowEdit<CustomerProfileForm, CustomerProfileHandler>(edit => edit.Fields(fields =>
{
    fields.Add(form => form.Name);
    fields.Add(form => form.TagIds);
}));
```

```csharp
public sealed class NewCustomerHandler(VoyagerDbContext db) : IResourceCreateHandler<NewCustomerForm>
{
    public async Task<ResourceOperationResult> CreateAsync(NewCustomerForm form, CancellationToken cancellationToken)
    {
        if (await db.Customers.AnyAsync(customer => customer.Email == form.Email, cancellationToken))
        {
            return ResourceOperationResult.ValidationFailed(nameof(form.Email), "A customer with this email already exists.");
        }

        var customer = new Customer { Name = form.Name, Email = form.Email };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return ResourceOperationResult.Success(customer.Id.ToString());
    }
}
```

- A create handler implements `IResourceCreateHandler<TModel>`. An edit handler implements `IResourceEditHandler<TModel>` with `FindAsync(id, ...)` (return the form model, or null when missing) and `UpdateAsync(id, model, ...)`. Use the route `id`, not a key on the model.
- Handlers are registered as scoped services automatically and take services through their constructors. They replace the resource's own create or edit, and work with EF Core resources too.
- Return `Success(key)` from create so a lookup's remote sheet can select the created record.
- Mark passwords `[DataType(DataType.Password)]` so they are left empty when the form redisplays.
- With a custom data source, the handler is also the place for save-time side effects.
- Labels and titles still come from the resource.

## Fields without a setter

A create or edit field's property needs a public setter. A field without one is left out, and a configuration problem is logged ([configuration problems](configuration-problems.md)). Many-to-many navigations on EF Core resources are the exception: they bind as the keys of their related entities.

For a settable property stored in another shape than its editor edits (such as a delimited string or JSON column edited as a list), use `HasConversion` ([value conversion](#value-conversion)) instead of a wrapper model. For a property without a setter (such as a collection changed only through a method), give the form a model with a settable property in the editor's shape. On an EF Core resource, wrap the entity and convert in `OnLoaded` and `OnUpdating` ([EF Core form events](#ef-core-form-events)). Otherwise convert in a handler ([custom create and edit models](#custom-create-and-edit-models)).
