# Field value conversion and validator integration

Status: complete (2026-12-10). Stages 0 through 4 are complete and verified across both repositories.

Make it unnecessary to write a wrapper form model and manual save hooks when an entity property is stored in one shape (such as a space-delimited string) and edited in another (such as a multi-select), and let applications plug existing async validators (such as FluentValidation `AbstractValidator<TEntity>`) directly into StellarAdmin with inline field errors.

Motivating customer scenario (reported against 0.108.0):

- An EF Core entity (`AncillariesSetting`) stores a list of domains in one delimited string column (`Domain = "AU NZ SG"`), alongside a `Provider` column.
- The `Domain` field is edited with a multi-select `SelectEditor` whose items depend on `Provider`, and saved back as the space-delimited string.
- An existing async validator (`AbstractValidator<AncillariesSetting>`) enforces a cross-row non-overlap rule against the database and reports errors by runtime property name (`"Domain"`, `"Provider"`).
- Today this forces a wrapper model (`AncillariesSettingForm { AncillariesSetting Setting; List<string> Domains; }`), `OnLoaded` splitting, `OnCreating` and `OnUpdating` joining, nested `DependsOn(form => form.Setting.Provider)`, and manual validator calls where `context.Fail(message)` dumps every error into the form summary.

## Implementation order

Start by building a faithful reproducing scenario ("Before" baseline), then implement each improvement in order and refactor the scenario after each stage to verify the exact before-and-after impact:

1. **Stage 0 — Reproducing scenario ("Before" baseline).** Reproduce the customer's exact setup against the current 0.108.0 API so every pain point is locked in by tests before changing any library code.
2. **Stage 1 — Field value conversion (`HasConversion`).** Eliminate the wrapper model, `OnLoaded` split, and `OnCreating`/`OnUpdating` join hooks.
3. **Stage 2 — String-path `Fail` overload and `ScopeValidationErrors` fix.** Add `EfCoreSaveContext.Fail(string? fieldName, string message)` so dynamic runtime property names attach to fields, and fix wrapped-entity `IValidatableObject` model-level errors being dropped.
4. **Stage 3 — First-class async validator integration (`IResourceValidator<TResource>`).** Eliminate manual `OnCreating`/`OnUpdating` validator loops while keeping core packages free of third-party dependencies.
5. **Stage 4 — Documentation, consumer skills, and verification.** Cover nested `DependsOn` paths, field conversion, `Fail(string?, string)`, and the validator hook (with a FluentValidation adapter recipe) in website docs and consumer skills.

---

## Stage 0 — Reproducing scenario ("Before" baseline)

Create an end-to-end EF Core integration test fixture reproducing the customer's exact scenario before any library changes land.

### What the fixture reproduces

- **Entity**: `AncillariesSetting` with `Id`, `Provider` (`string`), and `Domain` (`string`, stored as space-delimited codes such as `"AU NZ SG"`).
- **Dependent choices**: The `Domain` multi-select `SelectEditor` loads provider-specific domain choices and calls `DependsOn(form => form.Setting.Provider)`.
- **Cross-row async validator**: An async validator checking against `DbContext` that no other `AncillariesSetting` row for the same `Provider` overlaps any domain code (plus a property-level rule on `Provider` and `Domain`), reporting errors by runtime property name (`"Domain"`, `"Provider"`, and a model-level error with empty property name).
- **"Before" form configuration**:
  - Wrapper model `AncillariesSettingForm { AncillariesSetting Setting; List<string> Domains; }`.
  - `AllowCreate<AncillariesSettingForm>(m => m.Setting, ...)` and `AllowEdit<AncillariesSettingForm>(m => m.Setting, ...)`.
  - `OnLoaded` splitting `Setting.Domain` into `Domains`.
  - `OnCreating` and `OnUpdating` joining `Domains` back into `Setting.Domain`, resolving the validator from `context.Services`, running it asynchronously, and looping over errors calling `context.Fail(message)`.

### Assertions captured in the baseline

- Creating and editing round-trips multi-select values to and from the space-delimited `Domain` column.
- `DependsOn(form => form.Setting.Provider)` refreshes `Domains` choices on provider change (confirming nested `DependsOn` works today).
- A cross-row overlap rejects the save without persisting changes, and in the "Before" state all validator errors appear only in the form validation summary (not under the `Domain` or `Provider` fields).
- Record the "Before" configuration snippet in this plan so we can diff it directly against the final "After" configuration.

### Stage 0 baseline ("Before" snapshot, completed 2026-12-10)

Added `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Fixtures/AncillariesSetting.cs` (`AncillariesSetting`, `AncillariesDbContext`, FluentValidation-shaped `IExternalValidator<T>`, and `AncillariesSettingValidator` with async cross-row overlap checks, property errors on `Provider` and `Domain`, and a model-level rule) and `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Resources/AncillariesSettingScenarioTests.cs`.

"Before" resource configuration (requiring a wrapper model, `OnLoaded` split, and duplicated `OnCreating`/`OnUpdating` join + manual validator loops):

```csharp
public sealed class AncillariesSettingForm
{
    public List<string> Domains { get; set; } = [];
    public AncillariesSetting Setting { get; set; } = new();
}

static void ConfigureFields(ResourceFieldsBuilder<AncillariesSettingForm> fields)
{
    fields
        .Add(form => form.Setting.Provider)
        .UseSelectEditor(select => select.UseItems(ProviderChoices));

    fields
        .Add(form => form.Domains)
        .DependsOn(form => form.Setting.Provider)
        .UseSelectEditor(select =>
            select.UseItems((form, _, _) => Task.FromResult(GetDomainChoices(form.Setting.Provider)))
        );
}

resource.AllowCreate<AncillariesSettingForm>(
    form => form.Setting,
    create =>
    {
        create.Fields(ConfigureFields);
        create.Events(events =>
            events.OnCreating = async (context, cancellationToken) =>
            {
                context.Entity.Domain = string.Join(' ', context.Model.Domains);

                var validator = context.Services.GetRequiredService<IExternalValidator<AncillariesSetting>>();
                var result = await validator.ValidateAsync(context.Entity, cancellationToken);
                foreach (var error in result.Errors)
                {
                    context.Fail(error.ErrorMessage);
                }
            }
        );
    }
);

resource.AllowEdit<AncillariesSettingForm>(
    form => form.Setting,
    edit =>
    {
        edit.Fields(ConfigureFields);
        edit.Events(events =>
        {
            events.OnLoaded = (context, _) =>
            {
                context.Model.Domains = context.Entity.Domain
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .ToList();
                return Task.CompletedTask;
            };
            events.OnUpdating = async (context, cancellationToken) =>
            {
                context.Entity.Domain = string.Join(' ', context.Model.Domains);

                var validator = context.Services.GetRequiredService<IExternalValidator<AncillariesSetting>>();
                var result = await validator.ValidateAsync(context.Entity, cancellationToken);
                foreach (var error in result.Errors)
                {
                    context.Fail(error.ErrorMessage);
                }
            };
        });
    }
);
```

Verification: `dotnet test --project tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/StellarAdmin.EntityFrameworkCore.IntegrationTests.csproj -- --treenode-filter "/*/*/AncillariesSettingScenarioTests/*"` — 8/8 passed (edit load with split multi-select, nested `DependsOn` refresh, valid create/edit round-trip, overlapping create/edit rejected with summary-only errors, multiple errors accumulated in summary only, model-level error in summary).

---

## Stage 1 — Field value conversion (`HasConversion`)

Let any form field edit a property of type `TValue` through an editor expecting `TConverted` without introducing a wrapper model.

### Proposed public API

Follow [options-builders.md](../conventions/options-builders.md) and EF Core's `HasConversion` / .NET `IValueConverter` (`convert` / `convertBack`) vocabulary:

```csharp
fields.Add(e => e.Domain)
    .HasConversion(
        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
        convertBack: values => string.Join(' ', values)
    )
    .DependsOn(e => e.Provider)
    .UseSelectEditor(select => select.UseItems(...));
```

- Return a typed builder `ResourceFieldBuilder<TResource, TValue> : ResourceFieldBuilder<TResource>` from `ResourceFieldsBuilder<TResource>.Add<TProperty>(...)` so `HasConversion<TConverted>(Func<TValue, TConverted> convert, Func<TConverted, TValue> convertBack)` infers both `TValue` and `TConverted` automatically without requiring explicit type arguments.
- Keep chaining ergonomic regardless of call order (whether `HasConversion` is called before or after `UseSelectEditor`, `DependsOn`, `ColumnSpan`, etc.).
- Keep the existing non-generic `ResourceFieldBuilder<TResource>` as the base class so existing helper methods taking `ResourceFieldBuilder<TResource>` stay compatible.

### Internal architecture

Build on the existing internal `FieldBinder` pipeline (`src/StellarAdmin/Resources/FieldBinder.cs`) rather than adding a parallel binding mechanism:

1. **`FieldBinder.ValueType`**: Add `public virtual Type? ValueType => null;` on internal `FieldBinder` to advertise the CLR type the editor sees when it differs from the property's CLR type.
2. **`ConvertedFieldBinder<TProperty, TEditor> : FieldBinder`**:
   - `ValueType => typeof(TEditor)`.
   - `GetValue(FieldBindingContext)`: reads the current `TProperty` via `ResourcePropertyPath.GetValue` and invokes `toEditor(value)`.
   - `BindAsync(FieldBindingContext, CancellationToken)`: binds the posted form values into `TEditor` (handling scalar types, collections such as `List<T>`/`T[]`/`IEnumerable<T>`, and complex collection editors like `ListEditor`/`DictionaryEditor` via ASP.NET Core model binding or `TypeDescriptor` conversion), invokes `fromEditor(converted)`, and writes the resulting `TProperty` back to the model property. Conversion failures report a field error via `context.AddError(...)`.
3. **Projected `ModelMetadata` in `FieldEditorRenderer.CreateExplorer` (`src/StellarAdmin/Areas/StellarAdmin/FieldEditorRenderer.cs`)**:
   - When `field.Binder?.ValueType is { } valueType` and `valueType != explorer.Metadata.ModelType`, wrap the `ModelMetadata` for `valueType` (so `ModelType`, `ElementMetadata`, `IsCollectionType`, `IsEnum`, and `EnumNamesAndValues` reflect `TEditor`) while preserving the original property's `DisplayName`, `Description`, `IsRequired`, `PropertyName`, and `ValidationMetadata` (mirroring the `DefaultModelMetadata` wrapping pattern in `src/StellarAdmin/Areas/StellarAdmin/FormMetadata.cs`).
   - Because `Select.cshtml`, `CheckboxGroup.cshtml`, `ToggleGroup.cshtml`, `ChoiceEditor.IsClearable`, `EditorTemplateFinder`, and `GridEditorRenderer` all inspect `ModelExplorer.Metadata`, every editor and compact inline-grid editor picks up the converted type automatically.
4. **Startup checks and validation**:
   - Update `src/StellarAdmin/Resources/Options/EditorCheck.cs` to inspect `field.Binder?.ValueType ?? propertyType` for editor compatibility (while keeping `ManyToManyFieldBinder` exempt from `FindValueProblem`).
   - Verify `ValidateBoundField` in `src/StellarAdmin/Areas/StellarAdmin/Controllers/ResourceController.Binding.cs` runs the underlying property's `[ValidationAttribute]`s (`[Required]`, `[MaxLength]`, etc.) on the converted `TProperty` after `BindAsync`.
   - Verify `CollectionEditorValidator` supports `ListEditor`/`DictionaryEditor` when paired with `ConvertWith`.
   - Verify `BindKeptFieldsAsync` (Save and add another) and `BindParentsAsync` (when a converted field is itself a `DependsOn` parent) use the binder cleanly.
5. **EF Core persistence**:
   - `EfCoreResourceDataSource.CopyFieldsAsync` already copies entity properties whose `field.Binder is not IManyToManyFieldBinder`, so the joined string written onto `source.Domain` during `BindAsync` copies onto the tracked entity automatically.
   - `RemoveUnsupportedFormFields` continues to validate the underlying EF Core mapped property (`Domain`).

### Stage 1 milestone on the reproducing scenario (completed 2026-12-10)

Implemented `ResourceFieldBuilder<TResource, TValue>.HasConversion<TConverted>(Func<TValue, TConverted> convert, Func<TConverted, TValue> convertBack)`, `ConvertedFieldBinder<TValue, TConverted>` (delegating `TConverted` binding to ASP.NET Core's `IModelBinderFactory` and marking unvalidated indexed child `ModelState` entries valid via `FieldBinder.MarkFieldValid`), `ConvertedFieldMetadata` (projecting `TConverted` type metadata onto the property while keeping its name, label, description, placeholder, required flag, and read-only state), and updated `FieldEditorRenderer`, `GridEditorRenderer`, `ResourceController.Binding`, `ResourceController.Lookups`, `CollectionEditorValidator`, `FieldStates`, `FieldBinderCheck`, `EditorCheck`, `CollectionEditorCheck`, `InferredEditorCheck`, and `src/StellarAdmin/PublicAPI.Unshipped.txt`.

Refactored both `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Resources/AncillariesSettingScenarioTests.cs` and `sandbox/AdminPlayground/Resources/AncillariesSettings/AncillariesSettingResourceRegistration.cs` to remove `AncillariesSettingForm`, `OnLoaded`, and the split/join lines in `OnCreating`/`OnUpdating`, changing `DependsOn(form => form.Setting.Provider)` to `DependsOn(setting => setting.Provider)`.

Added unit tests in `tests/StellarAdmin.Tests/Areas/StellarAdmin/ConvertedFieldMetadataTests.cs` and `tests/StellarAdmin.Tests/Resources/Options/FieldConversionCheckTests.cs`, and integration tests in `tests/StellarAdmin.IntegrationTests/Resources/FieldConversionTests.cs` covering `SelectEditor` (including clearing with `__sa_collection` and chaining `.UseSelectEditor(...).HasConversion(...)`), `CheckboxGroupEditor`, `ToggleGroupEditor`, `ToggleEditor`, `ListEditor` (with `CollectionEditorValidator`), `[Required]`/`[MaxLength]` on the converted-back property, `convertBack` throwing `FormatException`, inline row editing, Save and add another (`KeepForNext`), and using a converted field as a `DependsOn` parent.

Verification (2026-12-10):
- `dotnet build sandbox/AdminPlayground/AdminPlayground.csproj` — succeeded (0 warnings, 0 errors).
- `dotnet test --project tests/StellarAdmin.Tests/StellarAdmin.Tests.csproj` — 437/437 passed.
- `dotnet test --project tests/StellarAdmin.IntegrationTests/StellarAdmin.IntegrationTests.csproj` — 818/818 passed.
- `dotnet test --project tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/StellarAdmin.EntityFrameworkCore.IntegrationTests.csproj` — 196/196 passed.

---

## Stage 2 — String-path `Fail` overload and `ScopeValidationErrors` fix

Enable dynamic runtime property paths in `EfCoreSaveContext` for callers who do use save events or wrapped models, and fix the wrapped-entity `IValidatableObject` edge case spotted during research.

### Changes

1. **`EfCoreSaveContext<TEntity, TModel>.Fail(string? fieldName, string message)`** in `src/StellarAdmin.EntityFrameworkCore/Forms/EfCoreSaveContext.cs`:
   - Accepts a runtime property path such as `"Domain"`, `"Setting.Provider"`, or `"Highlights[2]"`.
   - Treats `null`, empty, or whitespace `fieldName` as a form-level error (same as `Fail(string message)`).
   - No overload ambiguity with 1-argument `Fail(string message)`.
   - Optionally add `Fail(IEnumerable<ResourceValidationError> errors)` and/or `FailEntity(string? propertyName, string message)` (see Open Decisions).
2. **`ScopeValidationErrors` wrapped-entity fix** in `src/StellarAdmin/Areas/StellarAdmin/Controllers/ResourceController.Binding.cs`:
   - When a wrapped form model's entity property (e.g. `Entity.Setting`) implements `IValidatableObject` and returns a model-level error (no `MemberNames`), MVC keys it as `Entity.Setting`. Today `ScopeValidationErrors` treats `Entity.Setting` as an unrelated property because it starts with `Entity.` and silently drops it.
   - Recognize the wrapped `ResourcePropertyName` key (`{prefix}.{ResourcePropertyName}`) as a model-level error and move it to the form summary.

### Stage 2 milestone on the reproducing scenario (completed 2026-12-10)

Added `EfCoreSaveContext<TEntity, TModel>.Fail(string? fieldName, string message)` in `src/StellarAdmin.EntityFrameworkCore/Forms/EfCoreSaveContext.cs` (treating `null`/whitespace `fieldName` as a form-level error and keeping paths model-relative) with its entry in `src/StellarAdmin.EntityFrameworkCore/PublicAPI.Unshipped.txt`, and fixed `ScopeValidationErrors` in `src/StellarAdmin/Areas/StellarAdmin/Controllers/ResourceController.Binding.cs` so container keys that hold configured fields (such as a wrapped entity's model-level `IValidatableObject` error at `Entity.Setting`) move to the validation summary instead of being dropped.

Updated both `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Resources/AncillariesSettingScenarioTests.cs` and `sandbox/AdminPlayground/Resources/AncillariesSettings/AncillariesSettingResourceRegistration.cs` to pass `error.PropertyName` into `context.Fail(error.PropertyName, error.ErrorMessage)`, asserting that `Domain` and `Provider` errors render inline while model-level errors stay in the summary.

Added integration tests in `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Resources/ResourceFormEventsTests.cs`, `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Resources/ResourceWrappedModelTests.cs`, and `tests/StellarAdmin.IntegrationTests/Resources/ResourceCustomEditTests.cs` covering matching field paths, null/empty/whitespace paths, unmatched paths falling back to the summary, nested wrapped-model paths, wrapped-entity `IValidatableObject` model-level errors moving to the summary, and unconfigured required properties on wrapped entities remaining ignored.

Verification (2026-12-10):
- `dotnet build sandbox/AdminPlayground/AdminPlayground.csproj` — succeeded (0 warnings, 0 errors).
- `dotnet test --project tests/StellarAdmin.Tests/StellarAdmin.Tests.csproj` — 437/437 passed.
- `dotnet test --project tests/StellarAdmin.IntegrationTests/StellarAdmin.IntegrationTests.csproj` — 820/820 passed.
- `dotnet test --project tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/StellarAdmin.EntityFrameworkCore.IntegrationTests.csproj` — 202/202 passed.

---

## Stage 3 — First-class async validator integration (`IResourceValidator<TResource>`)

Let applications plug in existing async validators (including FluentValidation `IValidator<TEntity>`) once and have them run automatically on Create and Edit without duplicating `OnCreating`/`OnUpdating` code and without adding third-party dependencies to `StellarAdmin` or `StellarAdmin.EntityFrameworkCore`.

### Proposed public API

Keep all signatures dependency-free per [options-builders.md](../conventions/options-builders.md):

```csharp
public enum ResourceValidationOperation
{
    Create,
    Edit,
}

public sealed class ResourceValidationContext<TResource>
{
    public TResource Resource { get; }
    public ResourceValidationOperation Operation { get; }
    public IServiceProvider Services { get; }

    public void Fail(string message);
    public void Fail(string? fieldName, string message);
    public void Fail<TValue>(Expression<Func<TResource, TValue>> field, string message);
}

public interface IResourceValidator<TResource>
{
    Task ValidateAsync(
        ResourceValidationContext<TResource> context,
        CancellationToken cancellationToken
    );
}
```

### Registration and discovery

- **DI-discovered (zero per-resource boilerplate)**: Resolve `IEnumerable<IResourceValidator<TEntity>>` from request services automatically on Create and Edit. An application using FluentValidation registers one ~15-line open-generic adapter (`services.AddScoped(typeof(IResourceValidator<>), typeof(FluentValidationResourceValidator<>))`) and every resource with an `IValidator<TEntity>` is validated automatically.
- **Explicit resource-level registration**: `resource.UseValidator<TValidator>()` registers `TValidator` as scoped (via `TryAddScoped`) and runs it on both Create and Edit.
- **Form-level registration (optional)**: `create.UseValidator<TValidator>()` / `edit.UseValidator<TValidator>()` when validation targets a wrapped `TModel` or differs between Create and Edit.

### Execution timing and error mapping

- **EF Core resources (`EfCoreResourceDataSource`)**: Run `IResourceValidator<TEntity>` inside the save transaction **after** `CopyFieldsAsync` and **after** `OnCreating`/`OnUpdating` (skipping if the event already called `Fail` or `Handled`), immediately before `SaveChangesAsync`. This guarantees:
  - Bound values, converted fields, many-to-many navigations, and `OnCreating`/`OnUpdating` mutations are all on the tracked entity before validation runs.
  - Async cross-row queries against `DbContext` work naturally.
  - On wrapped models (`TModel != TEntity`), entity-relative error paths (`"Provider"`) are automatically prefixed with `{ResourcePropertyName}.` (`"Setting.Provider"`) so they land on the right wrapped field.
- **Non-EF resources (`ResourceController`)**: Run `IResourceValidator<TResource>` after `TryBindConfiguredFieldsAsync` (including `BindWithBindersAsync`) and before invoking `CreateAsync`/`UpdateAsync`.

### Stage 3 milestone on the reproducing scenario (completed 2026-12-10)

Added `ResourceValidationOperation`, `ResourceValidationContext<TResource>` (`Resource`, `Operation`, `Services`, `Errors`, and `Fail` overloads for form-level, string-path, and expression-selected errors), `IResourceValidator<TResource>`, internal `ResourceValidatorRunner`, and `UseValidator<TValidator>()` on `ResourceBuilderBase<TResource, TBuilder>`, `ResourceCreateBuilder<TModel>`, and `ResourceEditBuilder<TModel>`, along with their entries in `src/StellarAdmin/PublicAPI.Unshipped.txt`.

Wired validator execution into `EfCoreResourceDataSource.SaveAsync` (after `CopyFieldsAsync` and after `OnCreating`/`OnUpdating` when neither `Fail` nor `Handled` was called, inside the save transaction, rolling back and clearing the change tracker on failure, and automatically prefixing entity-relative error paths with `{ResourcePropertyName}.` on wrapped models) and into `ResourceController` (`SubmitCreateAsync` and `UpdateAsync`, covering create, edit, create sheet, and inline rows, skipping when `ValidatesInHandler` is set by EF Core so validators never double-run).

Refactored both `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Resources/AncillariesSettingScenarioTests.cs` and `sandbox/AdminPlayground/Resources/AncillariesSettings/AncillariesSettingResourceRegistration.cs` (plus `Program.cs`) to register a single open-generic `ExternalResourceValidator<>` adapter in DI and remove `OnCreating` and `OnUpdating` completely.

Final "After" resource configuration (compare with the Stage 0 "Before" snapshot above — zero wrapper model, zero `OnLoaded`, zero `OnCreating`, zero `OnUpdating`):

```csharp
// One-time app registration in Program.cs:
builder.Services.AddScoped(typeof(IResourceValidator<>), typeof(ExternalResourceValidator<>));

// Resource configuration:
static void ConfigureFields(ResourceFieldsBuilder<AncillariesSetting> fields)
{
    fields
        .Add(setting => setting.Provider)
        .UseSelectEditor(select => select.UseItems(ProviderChoices));

    fields
        .Add(setting => setting.Domain)
        .HasConversion(
            convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            convertBack: values => string.Join(' ', values)
        )
        .DependsOn(setting => setting.Provider)
        .UseSelectEditor(select =>
            select.UseItems((setting, _, _) => Task.FromResult(GetDomainChoices(setting.Provider)))
        );
}

resource.AllowCreate(create => create.Fields(ConfigureFields));
resource.AllowEdit(edit => edit.Fields(ConfigureFields));
```

Added unit tests in `tests/StellarAdmin.Tests/Resources/ResourceValidationContextTests.cs` and integration tests in `tests/StellarAdmin.IntegrationTests/Resources/ResourceValidatorTests.cs` and `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Resources/ResourceValidatorTests.cs` covering DI discovery, explicit `UseValidator` at resource and form levels, deduplication when registered both ways, multiple validators, custom models, inline editing, EF Core single execution, Edit seeing the complete tracked entity, post-`OnCreating` execution and transaction rollback, short-circuiting after `Fail`/`Handled`, and wrapped-model path prefixing.

Verification (2026-12-10):
- `dotnet build sandbox/AdminPlayground/AdminPlayground.csproj` — succeeded (0 errors, 0 new warnings).
- `dotnet test --project tests/StellarAdmin.Tests/StellarAdmin.Tests.csproj` — 451/451 passed.
- `dotnet test --project tests/StellarAdmin.IntegrationTests/StellarAdmin.IntegrationTests.csproj` — 828/828 passed.
- `dotnet test --project tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/StellarAdmin.EntityFrameworkCore.IntegrationTests.csproj` — 210/210 passed.

---

## Stage 4 — Documentation, consumer skills, and verification (completed 2026-12-10)

- Added explicit integration tests covering nested and wrapped `DependsOn` property paths in `tests/StellarAdmin.IntegrationTests/Resources/DependentFieldTests.cs` (`Dependents_NestedPropertyPaths_RendersParentMetadataAndRefreshes`) and `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/Resources/ResourceWrappedModelTests.cs` (`Edit_DependentFieldOnWrappedEntityProperty_RendersParentMetadataAndRefreshes`), formatted with CSharpier.
- Verified `src/StellarAdmin/PublicAPI.Unshipped.txt` and `src/StellarAdmin.EntityFrameworkCore/PublicAPI.Unshipped.txt` contain all new public symbols from Stages 1–3 with zero RS0016/RS0017 analyzer diagnostics in Release builds.
- Updated the `stellar-admin` consumer skill in `skills/stellar-admin/SKILL.md`, `skills/stellar-admin/references/forms.md`, `skills/stellar-admin/references/relationships.md`, and `skills/stellar-admin/references/editors.md` to document `HasConversion`, `IResourceValidator<TResource>` / `UseValidator<TValidator>()` (with the open-generic FluentValidation adapter recipe), `EfCoreSaveContext.Fail(string?, string)`, and nested `DependsOn` paths.
- Updated the public website documentation in `../website/content/docs/admin/` (`forms.mdx`, `fields.mdx`, `validation.mdx`, `form-events.mdx`, `dependent-fields.mdx`, and `custom-models.mdx`) with `HasConversion()`, `IResourceValidator<TResource>` and the FluentValidation open-generic adapter recipe, `Fail(fieldName, message)`, and nested `DependsOn()` paths.

Verification (2026-12-10):
- Product repository:
  - `dotnet build StellarAdmin.slnx --configuration Release` — succeeded (0 errors).
  - `dotnet test --solution StellarAdmin.slnx --no-build --configuration Release --minimum-expected-tests 1` — 2,587/2,587 passed across all 8 test projects (0 failed, 0 skipped).
  - `npm test --prefix build/skill-validation`, `npm run check --prefix build/skill-validation`, `npm run check:export --prefix build/skill-validation` — 18/18 tests passed; 4 source and published skills (101 Markdown files) validated.
  - `dotnet run --project tools/StellarAdmin.Cli -- skills check` — 70 references up to date.
  - `npm run check --prefix src/StellarAdmin.UI/Client` — passed.
- Website repository (`../website`):
  - `pnpm lint` (`oxlint && oxfmt --check`) — 0 warnings, 0 errors.
  - `pnpm types:check` (`fumadocs-mdx && tsc --noEmit`) — passed.
  - `pnpm build` — production client, SSR, and prerender build succeeded.

---

## Open decisions (to confirm before starting Stage 0)

1. **Repro location and FluentValidation reference**: Should Stage 0 live only in `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/`, or also be added to `sandbox/AdminPlayground` (noting that adding a new entity to `AdminPlayground` would require a DbContext entity/migration decision)? And in the test project, should we add a test-only `FluentValidation` package reference to test a real `AbstractValidator<T>`, or use a minimal local stand-in with the same async shape?
2. **Builder typing for `ConvertWith`**: Should `fields.Add<TProperty>(...)` return `ResourceFieldBuilder<TResource, TProperty> : ResourceFieldBuilder<TResource>` (using a generic base/self-type or overrides so chaining `.UseSelectEditor(...).ConvertWith(...)` works in any order with inferred `TProperty`), or keep `ResourceFieldBuilder<TResource>` and pass explicit `<TProperty, TEditor>`?
3. **Scope of `ConvertWith`**: Start with form fields only (Create, Edit, inline rows), or include display/index columns in the same plan? (Index/view columns already accept computed expressions like `columns.Add(e => e.Domain.Split(' ', ...))`.)
4. **Wrapped-model path mapping in `EfCoreSaveContext.Fail(string?, string)`**: Should `Fail(string? fieldName, string message)` stay strictly model-relative, also provide `FailEntity(string? propertyName, string message)`, or automatically fall back to `{ResourcePropertyName}.{fieldName}` when `TModel != TEntity`?
5. **FluentValidation packaging**: Is the dependency-free `IResourceValidator<T>` hook + documented ~15-line FluentValidation adapter recipe enough, or should we also plan a separate `StellarAdmin.FluentValidation` package later?
