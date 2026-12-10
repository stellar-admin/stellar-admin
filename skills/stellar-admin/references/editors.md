# Editors

An editor renders the interactive input for a form field. Without one, the editor is inferred from the property, so most fields need no editor configuration. Each built-in editor has its own method on the field, `Use` followed by the editor's name: `UseSliderEditor()` or `UseSliderEditor(slider => { ... })` for `SliderEditor`. Custom editors use `UseEditor<TEditor>` ([custom editors](#overriding-and-custom-editors)). Editors are in `StellarAdmin.Resources.Editors`.

## Contents

- [Which editor](#which-editor)
- [What is inferred](#what-is-inferred)
- [Editor settings](#editor-settings)
- [Choices](#choices)
- [The empty choice](#the-empty-choice)
- [Media on choices](#media-on-choices)
- [Columns in radio and checkbox groups](#columns-in-radio-and-checkbox-groups)
- [Lists and dictionaries](#lists-and-dictionaries)
- [Images](#images)
- [Rich text](#rich-text)
- [Icons](#icons)
- [Overriding and custom editors](#overriding-and-custom-editors)

```csharp
using StellarAdmin.Resources.Editors;

fields.Add(booking => booking.Cabin).UseRadioGroupEditor(radio => radio.Appearance = RadioGroupAppearance.Cards);
fields.Add(booking => booking.Travellers).UseSliderEditor();          // range from [Range(1, 12)]
fields.Add(booking => booking.Total).UseTextInputEditor(input => input.Prefix = "$");
fields.Add(booking => booking.Notes).UseTextareaEditor(text => text.Rows = 6);
fields.Add(customer => customer.IsVip).UseToggleEditor();
```

To set a title or other field settings as well, choose the editor inside the field callback. `fields.Add(selector, configure)` returns the fields builder, so the editor method can't be chained after it:

```csharp
fields.Add(booking => booking.Notes, field =>
{
    field.Title = "Special requests";
    field.UseTextareaEditor(text => text.Rows = 6);
});
```

## Which editor

| Property and intent | Editor |
| --- | --- |
| Short text, number, email, URL, password | `TextInputEditor` (inferred) |
| Long text | `TextareaEditor` (inferred for `[DataType(DataType.MultilineText)]`) |
| Formatted text stored as HTML: headings, lists, links, tables, images | `RichTextEditor` (inferred for `[DataType(DataType.Html)]`, [rich text](#rich-text)) |
| `DateOnly`, `DateTime`, `TimeOnly` | `DateInputEditor`, `DateTimeInputEditor`, `TimeInputEditor` (inferred) |
| `bool` as a checkbox / a switch | `CheckboxEditor` (inferred) / `ToggleEditor` |
| Enum or fixed list, compact native `<select>` | `NativeSelectEditor` (inferred for enums) |
| Custom select with search, rich items (media, descriptions, groups) or multiple selection | `SelectEditor` (single or collection property) |
| Enum or fixed list, all options visible, with descriptions | `RadioGroupEditor` (`Appearance = RadioGroupAppearance.Cards` for selectable cards) |
| Two to five short options in a row | `SegmentedControlEditor` |
| Several values from a short list (collection property) | `CheckboxGroupEditor`, `ToggleGroupEditor` or `SelectEditor` |
| A list of text or numbers the user types (`List<string>`, `int[]`) | `ListEditor` (inferred, [lists and dictionaries](#lists-and-dictionaries)) |
| Keys and values (`Dictionary<string, string>`, `Dictionary<Season, decimal>`) | `DictionaryEditor` (inferred, [lists and dictionaries](#lists-and-dictionaries)) |
| Whole number in a range | `SliderEditor` |
| Verification or PIN code | `OneTimeCodeEditor` |
| Foreign key with few related records | `NativeSelectEditor` or `SelectEditor`, with items from the related resource ([relationships](relationships.md)) |
| Foreign key with many related records, searchable, create new | `LookupSelectEditor` ([relationships](relationships.md)) |
| Several keys from a long list (many-to-many) | `LookupSelectEditor` on a collection property ([relationships](relationships.md)) |
| Image stored as a file name, key or URL | `ImageEditor` ([images](#images)) |
| Name of an icon (an amenity's or a category's icon) | `IconEditor` ([icons](#icons)) |

Use each built-in editor's `Use…Editor` method rather than `UseEditor<T>` (choice, dictionary and lookup editors have internal constructors, so `UseEditor<NativeSelectEditor>` doesn't compile). There is no general file upload, colour or tag-input editor, and no editor for a list of records or complex values. To pair an editor with a property stored in a different shape (such as editing a delimited string with a multi-select `SelectEditor`), call `HasConversion(convert, convertBack)` on the field ([value conversion](forms.md#value-conversion)).

A `string` without `[DataType]` gets a single-line text input regardless of length. Long text (descriptions, bios, notes, often with no `MaxLength` or a large one) needs `TextareaEditor`, or `RichTextEditor` when stored values contain HTML tags or app views render the property with `Html.Raw`. Use `RichTextEditor` only for HTML because plain text loses its line breaks.

## What is inferred

| Property | Inferred editor |
| --- | --- |
| `string`, `Guid` | Text input (`[DataType]` or `[EmailAddress]`/`[Phone]`/`[Url]` pick email, tel, url or password) |
| Numbers | Number input: `step="1"` for whole numbers, `step="any"` for `decimal`, `double`, `float` |
| `[DataType(DataType.MultilineText)]` | Text area |
| `[DataType(DataType.Html)]` | Rich text editor |
| `DateOnly`, `DateTime`, `TimeOnly` | Date, date-time or time input |
| `DateTimeOffset` | Text input in round-trip format, keeping the offset |
| `bool` | Checkbox |
| `bool?` | Select with Yes, No and Not set |
| Non-flags enum | Select of its members, labelled with `[Display(Name)]`, else the humanized member name (`NorthAmerica` shows as "North America") |
| Flags enum | Text input (use `CheckboxGroupEditor` or `ToggleGroupEditor` on a collection instead) |
| Array or list of strings or numbers (`List<string>`, `int[]`, `IReadOnlyList<decimal>`) | List editor |
| `Dictionary<TKey, TValue>` or `IDictionary<TKey, TValue>` with a string or enum key and a string, number or enum value | Dictionary editor |
| Foreign key (`int CustomerId`) on an EF Core entity form, `Customer` a registered resource | `LookupSelectEditor` of customers |
| Many-to-many navigation on an EF Core entity form, related type a registered resource | `LookupSelectEditor` |
| Any other foreign key | **Number input**: configure `NativeSelectEditor`, `SelectEditor` or `LookupSelectEditor` |

Unset settings are inferred from the property (for example, `SliderEditor` takes `Min`/`Max` from `[Range]` and `OneTimeCodeEditor` takes `Length` from max length). Explicit settings win.

## Editor settings

| Editor | Settings |
| --- | --- |
| `TextInputEditor` | `Type` (`TextInputType.Text`, `Email`, `Tel`, `Url`, `Password`, `Number`), `Placeholder`, `Prefix`, `Suffix`, `Min`, `Max`, `Step` |
| `TextareaEditor` | `Placeholder`, `Rows` |
| `RichTextEditor` | `Placeholder`, `Rows` (lines before it grows, default 8), `StoreImage(...)` (turns on images), `MaxFileSize` (bytes, default 5 MB), `AcceptedTypes` (default JPEG, PNG, WebP, GIF, AVIF). See [rich text](#rich-text) |
| `DateInputEditor` | `Min`, `Max`, `Step` (days) |
| `DateTimeInputEditor`, `TimeInputEditor` | `Min`, `Max`, `Step` (`TimeSpan`) |
| `CheckboxEditor`, `ToggleEditor` | None |
| `NativeSelectEditor` | `UseItems(...)`, `EmptyChoice`, `EmptyChoiceText`. Choice groups render as option groups |
| `SelectEditor` | `UseItems(...)`, `EmptyChoice` (controls the clear button), `EmptyChoiceText`, `Placeholder`, `EnableSearch()` / `EnableSearch(search => ...)` (`Placeholder`, `EmptyText`, `Filter` with `SelectFilter.Contains` or `StartsWith`), `ShowSelectAll`, `SelectAllText`, `MaxLabels` (collections), `Presentation` (`SelectPresentation.Popover`, `Auto`, `Sheet`). Supports single values and collections, descriptions, media and choice groups |
| `RadioGroupEditor` | `UseItems(...)`, `EmptyChoice`, `EmptyChoiceText`, `Appearance` (`RadioGroupAppearance.Default`, `Cards`), `Columns(...)`, `Flow` (`RadioGroupFlow.Across`, `Down`) |
| `CheckboxGroupEditor` | `UseItems(...)`, `Appearance` (`CheckboxGroupAppearance.Default`, `Cards`), `Columns(...)`, `Flow` (`CheckboxGroupFlow.Across`, `Down`). Collection properties |
| `SegmentedControlEditor` | `UseItems(...)`, `EmptyChoice`, `EmptyChoiceText` |
| `ToggleGroupEditor` | `UseItems(...)`, `EmptyChoice`, `EmptyChoiceText`, `Appearance` (`ToggleGroupAppearance.Chips`, `Joined`, `Buttons`), `CheckPlacement` (`ToggleGroupCheckPlacement.ReplaceMedia`, `Start`, `End`). Selects several values on a collection property, one otherwise |
| `SliderEditor` | `Min`, `Max` (from `[Range]`, else 0–100), `Step`, `ShowValue`, `MarkInterval`, `MarkLabels` (`SliderMarkLabels.None`, `Ends`, `All`), `AddMark(value, label)` |
| `OneTimeCodeEditor` | `Length` (from max length, else 6) |
| `ListEditor` | `MinItems`, `MaxItems` (from `[MinLength]`, `[MaxLength]`, `[Length]`), `Sortable`, `Numbered`, `Unique`, `Pattern`, `PatternMessage`, `MaxLength`, `Min`, `Max`, `Step`, `Casing` (`ListEditorCasing.None`, `Upper`, `Lower`), `Align` (`ListEditorAlign.Start`, `End`, numbers default to `End`), `Prefix`, `Suffix`, `Placeholder`, `AddText`, `EmptyText`. See [lists and dictionaries](#lists-and-dictionaries) |
| `DictionaryEditor` | `MinItems`, `MaxItems`, `Numbered`, `AddText`, `EmptyText`, `Key(...)` and `Value(...)` with `Label`, `Placeholder`, `Pattern`, `PatternMessage`, `MaxLength`, `Casing` (`DictionaryEditorCasing`) and `UseItems(...)` or `UseResource<T>()`. `Value(...)` also has `Min`, `Max`, `Step`, `Prefix`, `Suffix` and `Align` (`DictionaryEditorAlign`). See [lists and dictionaries](#lists-and-dictionaries) |
| `LookupSelectEditor` | See [relationships](relationships.md#lookup-select-settings) |
| `ImageEditor` | `StoreImage(...)` (required), `ResolveUrl(...)`, `Layout` (`ImageEditorLayout.Dropzone`, `Compact`, `Attachment`), `MaxFileSize` (bytes, default 5 MB), `AcceptedTypes` (default JPEG, PNG, WebP, GIF, AVIF). See [images](#images) |
| `IconEditor` | `Icons` (offered names, default every registered icon), `Layout` (`IconEditorLayout.Auto`, `Picker`, `Inline`). See [icons](#icons) |

Every editor also has `ClassNames` for extra CSS classes on its parts (`ClassNames.Media` on choice editors, `ClassNames.Trigger`, `ClassNames.Popover`, `ClassNames.Item` and `ClassNames.Media` on `SelectEditor` and `LookupSelectEditor`, `ClassNames.Image` and `ClassNames.Note` on `ImageEditor`). `RadioGroupFlow`, `CheckboxGroupFlow`, `SelectPresentation`, `SelectFilter`, `SliderMarkLabels` and the list and dictionary editors' casing and alignment enums are in `StellarAdmin.UI`. The appearance enums are in `StellarAdmin.Resources.Editors`.

```csharp
fields.Add(booking => booking.Travellers).UseSliderEditor(slider =>
{
    slider.MarkInterval = 1;
    slider.MarkLabels = SliderMarkLabels.All;
});
```

## Choices

Choice editors (`NativeSelectEditor`, `SelectEditor`, `RadioGroupEditor`, `CheckboxGroupEditor`, `SegmentedControlEditor`, `ToggleGroupEditor`) get their choices from:

1. `UseItems(...)` or `UseResource<T>()` when called.
2. On an EF Core entity form, a foreign key's or many-to-many navigation's related resource ([relationships](relationships.md#the-related-resource)).
3. Otherwise, a non-flags enum's members, with `[Display(Name, Description, GroupName)]` for the text, description and group.
4. Otherwise, Yes and No for a Boolean.
5. A collection property uses its element type the same way. Any other type requires `UseItems` or `UseResource`.

| `UseItems` overload | Use |
| --- | --- |
| `UseItems(IEnumerable<ChoiceItem>)` | A fixed list |
| `UseItems(IEnumerable<SelectListItem>)` | Existing select list items |
| `UseItems<TProvider>()` | A registered service implementing `IChoiceItemsProvider` (`GetItemsAsync(cancellationToken)`) |
| `UseItems((services, cancellationToken) => ...)` | An inline async loader returning `IReadOnlyList<ChoiceItem>` |
| `UseItems((form, services, cancellationToken) => ...)` | An inline loader that reads other fields of the form with `DependsOn`. `form` is typed as the form's model ([relationships](relationships.md#items-that-depend-on-another-field)) |
| `UseResource<TResource>()` | The records of a registered resource, named by their titles ([relationships](relationships.md#the-related-resource)) |
| `UseItems<TEntity>(value, title, items => ...)` | Entities from a non-resource EF Core entity set from the registered DbContext mapping it (`items.UseDbContext<TContext>()` picks one, namespace `StellarAdmin.EntityFrameworkCore`, [relationships](relationships.md#related-types-that-arent-resources)). The value must match the field's type or collection element type |

For an enum, describe the choices on the members instead of listing them:

```csharp
public enum CabinClass
{
    [Display(Name = "Economy", Description = "Standard seat, one cabin bag.")]
    Economy,
    [Display(Name = "Business", Description = "Lie-flat seat and lounge access.")]
    Business,
}

fields.Add(booking => booking.Cabin).UseRadioGroupEditor(cabin =>
{
    cabin.Appearance = RadioGroupAppearance.Cards;
    cabin.Columns(2);
});
```

For other types, list the choices:

```csharp
fields.Add(tour => tour.GuideCode).UseRadioGroupEditor(guide =>
{
    guide.Appearance = RadioGroupAppearance.Cards;
    guide.UseItems([
        new ChoiceItem("ana", "Ana Ribeiro") { Description = "Lisbon walking tours.", Media = new ItemMedia.Avatar("/images/ana.jpg") },
        new ChoiceItem("lena", "Lena Fischer") { Media = new ItemMedia.Avatar(null) },
    ]);
});
```

A `ChoiceItem(Value, Title)` also takes `Description`, `Disabled`, `Group` (`new ChoiceGroup("Europe")`) and `Media`. Values are strings, formatted and bound in the current culture. Each editor shows what it supports: descriptions in radio groups, checkbox groups and `SelectEditor`, groups in `NativeSelectEditor` and `SelectEditor`, media everywhere except `NativeSelectEditor`.

## The empty choice

`NativeSelectEditor`, `RadioGroupEditor`, `SegmentedControlEditor` and single-value `ToggleGroupEditor` add a first choice that clears the value, labelled `EmptyChoiceText` ("Not set").

- `EmptyChoice.Auto` (default): added for optional values (`int?`, nullable enums, `bool?`, `string?` without `[Required]`). `NativeSelectEditor` also shows it while a required value is still unset.
- `EmptyChoice.Include` always adds it. `EmptyChoice.Omit` never does.
- Collections never get an empty option row.

`SelectEditor` never inserts an empty option row in the popup list. Instead, its trigger shows `Placeholder` (falling back to `EmptyChoiceText`) while unset, and `EmptyChoice` controls whether its clear button is rendered: `EmptyChoice.Auto` shows it on optional single fields and collections, `EmptyChoice.Include` always shows it, and `EmptyChoice.Omit` never shows it.

## Media on choices

`Media` is an `ItemMedia`: `new ItemMedia.Icon("plane")`, `new ItemMedia.Avatar(url)` (initials when the URL is null), `new ItemMedia.Image(url)` or `new ItemMedia.Code("LIS")`. Media leads each card in the `Cards` appearances. `ClassNames.Media = "size-10"` resizes it.

## Columns in radio and checkbox groups

`Columns(2)` or `Columns(columns => columns.Small(2).Large(3))` arranges choices in columns, measured against the field's width. `Flow = RadioGroupFlow.Down` fills each column before the next.

## Lists and dictionaries

A list of text or numbers and a dictionary of simple values each edit as one box with a row per item and Add as the last row. Both are inferred, so configure them only to change settings:

```csharp
fields.Add(tour => tour.Highlights).UseListEditor(list =>
{
    list.MaxItems = 8;                    // otherwise from [MaxLength] or [Length]
    list.Sortable = true;                 // drag handle and Alt+Up/Down
    list.Numbered = true;
    list.MaxLength = 120;
    list.AddText = "Add highlight";
});

fields.Add(tour => tour.ArrivalAirports).UseListEditor(list =>
{
    list.Unique = true;
    list.Casing = ListEditorCasing.Upper;
    list.Pattern = "^[A-Z]{3}$";
    list.PatternMessage = "Use a three-letter IATA code, like LIS.";
});

fields.Add(tour => tour.BaggageAllowance).UseDictionaryEditor(dictionary =>
{
    dictionary.Key(key => key.Label = "Cabin");
    dictionary.Value(value =>
    {
        value.Label = "Allowance";
        value.Max = 50;
        value.Suffix = "kg";
    });
});

fields.Add(tour => tour.GuidesByLanguage).UseDictionaryEditor(dictionary =>
{
    dictionary.Key(key => key.UseItems(languages));   // a select; each key once
    dictionary.Value(value => value.UseResource<Guide>());
});
```

- An enum key or value is a select of its members. `Key` and `Value` accept the same `UseItems` and `UseResource<T>` sources as `NativeSelectEditor` ([choices](#choices)) except the EF Core `UseItems<TEntity>(value, title)` overload (use `UseResource<T>()` for registered resources or an async `UseItems((services, ct) => ...)` loader for non-resource entities). Keys are unique, so a select key allows at most one entry per item.
- Lists hold text and numbers only. A list of enum members is a `CheckboxGroupEditor`, `ToggleGroupEditor` or `SelectEditor`, and a list of related records a `LookupSelectEditor`.
- The browser checks each row, and the panel checks the posted rows again on save: the number of items, duplicates, a dictionary row's missing key or value, and each item's pattern, length and range. A row's error shows under the row and the number of items under the field.
- A handler's `ResourceValidationError` for an item goes under that row: `new ResourceValidationError("Highlights[2]", "...")`, or `"LocalNames[1].Key"` for a dictionary's key.
- Removing every row saves an empty collection. Rows left blank are dropped.
- In an inline row, the field shows its badges instead of an editor, and saving the row keeps its value.
- The default texts ("Add item", "No items yet", "3 of 8" and the error messages) are global labels: `labels.ListEditor(...)` and `labels.DictionaryEditor(...)` ([customization](customization.md#global-labels)).
- EF Core maps a list of strings or numbers as a primitive collection. A dictionary needs a value converter or a JSON column.

## Images

`ImageEditor` edits a string property storing an image reference (a file name, storage key or URL). A picked or dropped file uploads immediately with progress to a panel endpoint on the resource, which validates the file and calls `StoreImage` to persist it and return the value to store. The form saves only that returned value. `ResolveUrl` maps a stored value to its preview URL (without it, the value is the URL). Show the field with `ImageDisplay` and the same resolver in columns and on the view page.

```csharp
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Editors;

fields.Add(destination => destination.Photo).UseImageEditor(image =>
{
    image.ResolveUrl(value => $"https://cdn.voyager.example/photos/{value}");
    image.StoreImage((file, services, ct) => services.GetRequiredService<IPhotoStore>().SaveAsync(file, ct)); // returns the value to store
    image.Layout = ImageEditorLayout.Compact;
    image.MaxFileSize = 10 * 1024 * 1024;
});

columns.Add(destination => destination.Photo, column => column.UseDisplay<ImageDisplay>(image => image.ResolveUrl(value => $"https://cdn.voyager.example/photos/{value}")));
```

- `StoreImage` is required: an `ImageEditor` field without it is left out of its form, and a configuration problem is logged. It receives the `IFormFile`, the request's services and a cancellation token, and must return a non-empty value.
- The upload endpoint uses the resource's authorization and antiforgery validation, and raises the request body limit to `MaxFileSize` for that request only. It re-checks size and type: JPEG, PNG, GIF, WebP and AVIF are verified by content (rejecting renamed files), while other `AcceptedTypes` trust the browser's declared type. SVG is not accepted by default.
- `ResolveUrl` has a synchronous overload and `ResolveUrl(async (value, services, ct) => ...)`. In the grid it runs once per row, so compute the URL rather than querying for it.
- Replace and remove take effect when the form saves, and can be undone until then. StellarAdmin never deletes images: replaced, removed and abandoned uploads stay where `StoreImage` put them, so clean up files no record references in the app.
- In an inline row the editor is a thumbnail button with a remove badge regardless of `Layout`. The row's Save waits for a running upload.
- When the backing property is named `*Url` or `*Path` (or has `[Display(Name = "... URL")]`), set `field.Title` and `column.Title` (for example `"Photo"` or `"Logo"`) so forms, view pages and table headers don't label the upload or preview as a URL.

## Rich text

`RichTextEditor` edits a string property that stores HTML, with a toolbar (undo, text style, bold, italic, underline, strikethrough, inline code, lists, quote, code block, link, table, divider), a bubble over selected text, a `/` menu for blocks, Markdown shortcuts (`##`, `-`, `1.`, `>`) and table handles for rows and columns. `[DataType(DataType.Html)]` on the property picks it without `UseRichTextEditor`, and picks `HtmlDisplay` for its columns and view page ([columns](columns.md#built-in-displays-in-cells)).

```csharp
using StellarAdmin.Resources.Editors;

public class Guide
{
    [DataType(DataType.Html)]
    public string? Bio { get; set; }
}

fields.Add(guide => guide.Bio).UseRichTextEditor(editor =>
{
    editor.Placeholder = "Tell travellers about this guide";
    editor.StoreImage(async (file, services, ct) =>
        await services.GetRequiredService<IPhotoStore>().SaveAsync(file, ct)); // returns the image's URL
});
```

- HTML is sanitized on save and again when rendered by `IRichTextSanitizer` (in `StellarAdmin.Resources`). The default keeps the editor's markup (headings, paragraphs, lists, quotes, code, tables, links, images, line breaks), allows http, https, mailto and relative URLs, and strips everything else (scripts, event handlers, styles, classes and other elements). Register `builder.Services.AddSingleton<IRichTextSanitizer, MySanitizer>()` to override both save and rendering. Fields using another editor, such as `TextareaEditor`, aren't sanitized.
- Images stay off until `StoreImage` is set, after which pasted, dropped or inserted images upload immediately through the same endpoint and `MaxFileSize`/`AcceptedTypes` checks as `ImageEditor`. `StoreImage` returns the image's URL directly (no resolver). An empty `AcceptedTypes` or non-positive `MaxFileSize` falls back to defaults and logs a configuration problem. StellarAdmin never deletes images, including ones removed from the text.
- A value without tags, such as text written before the field became rich text, opens as paragraphs, one per blank-line-separated block.
- The editor's script is a separate file, about 120 KB compressed, which the editor loads itself, only on pages that show it.
- There is no inline row template: don't make a rich text field editable in an inline row.

## Icons

`IconEditor` edits a string property that stores the name of a registered icon, so staff choose an icon instead of typing its name. Without `Icons` it offers every registered icon: a select-style button opens a popover that searches icon names and keywords, and loads the icons from an endpoint the panel adds, once, on first open. With `Icons` it offers only those, rendered with the page. Show the same field with `IconDisplay` in columns and on the view page.

```csharp
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Editors;

fields.Add(amenity => amenity.Icon).UseIconEditor(icon =>
{
    icon.Icons = ["wifi", "waves-ladder", "coffee", "square-parking", "dumbbell"];
});
fields.Add(category => category.Icon).UseIconEditor(); // every registered icon

columns.Add(amenity => amenity.Icon, column => column.UseDisplay<IconDisplay>());
```

- `Layout = IconEditorLayout.Auto` (the default) shows up to 24 icons as one-click tiles and the searchable picker otherwise. `Picker` always uses the picker. `Inline` always uses tiles and requires `Icons`.
- An empty `Icons` offers every registered icon, and `Inline` without `Icons` falls back to `Auto`. Unregistered names in `Icons` are dropped, and if none of the listed names are registered, the field is left out of the form (rather than offering every registered icon). Each case is logged as a configuration problem.
- A newly chosen value must be a registered icon (and one of `Icons` when set), or the field shows "Choose an icon from the list." A stored value that isn't offered still shows and saves unchanged so records with old names stay editable.
- The icons endpoint uses the panel's authorization, is cached with a version in its URL and serves Brotli or gzip itself. It sends every registered icon, so register only the packs the app uses.
- In an inline row the editor is a small button showing the icon, whatever its `Layout`, which opens the picker.

## Overriding and custom editors

To change a built-in editor's markup everywhere, add `Areas/StellarAdmin/Views/Shared/EditorTemplates/Editors/{Name}.cshtml`, for example `Editors/TextInput.cshtml`.

For a new editor:

1. A settings class deriving from `FieldEditor` that names its template with `public override string TemplateName => "MyEditor";`.
2. A template at `Views/Shared/EditorTemplates/{TemplateName}.cshtml` (or under `Areas/StellarAdmin/Views/Shared/`). It inherits `FieldEditorView<MyEditor>` (`@inherits StellarAdmin.Areas.StellarAdmin.FieldEditorView<MyEditor>`), reads the typed settings from `Editor`, and renders inputs with `asp-for` on the model. `Title`, `Description`, `IsReadOnly`, `IsDisabled` and `CellErrorId` are also available: render a read-only field with `readonly`, which posts, and a disabled one with `disabled`, which doesn't. `IsReadOnly` is false when the field is disabled.
3. `fields.Add(model => model.Property).UseEditor<MyEditor>(editor => { ... })`.

```csharp
public sealed class ColorEditor : FieldEditor
{
    public override string TemplateName => "Color";
    public bool AllowAlpha { get; set; }
}
```

An editor that needs request data also implements `IFieldEditor<THandler>`. The handler derives from `FieldEditorHandler<TEditor>` (or implements `IFieldEditorHandler<TEditor>`), takes the editor and any services in its constructor, and returns data from `PrepareAsync(FieldEditorContext context, CancellationToken cancellationToken)`. The template reads it as `EditorData`.

Write the template's markup with `sa-*` components (stellar-admin-ui skill). For the editor to work in an inline row's cell, add a second template under `EditorTemplates/Compact/` ([inline editing](inline-editing.md#editors-in-cells)).
