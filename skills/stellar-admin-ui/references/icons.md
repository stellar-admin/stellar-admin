# Icons

## Contents

- [Built-in icons and bundled packs](#built-in-icons-and-bundled-packs)
- [Adding your own icons](#adding-your-own-icons)
- [Prefixing an icon pack](#prefixing-an-icon-pack)
- [Semantic component icons](#semantic-component-icons)
- [API reference](#api-reference)

## Built-in icons and bundled packs

StellarAdmin ships three bundled icon packs in `StellarAdmin.UI.Icons`:

- **`LucideIconPack`** (Lucide 1.59.0) — registered by default when you call `AddStellarAdminUI()`, mapping all 73 semantic icon roles.
- **`TablerOutlineIconPack`** (Tabler Icons 3.49.0 outline) — maps all 73 semantic roles.
- **`TablerFilledIconPack`** (Tabler Icons 3.49.0 filled) — maps 39 semantic roles (omitting the `RichText*` and `CollectionEditor*` roles, which have no filled equivalents).

Every registered icon is available from `<sa-icon>` by name with no further setup:

```razor
<sa-icon name="plane"/>
```

- Names are kebab-case (`circle-arrow-left`, `layout-dashboard`, `map-pinned`), matched **case-insensitively**. Icons newer than Lucide 1.59.0 or Tabler Icons 3.49.0 aren't included in the bundled packs.
- When no icon matches, `<sa-icon>` renders a placeholder "not found" icon rather than nothing, so a typo is visible on the page rather than silent.
- Icons render as inline `<svg>` using `currentColor`, so they take the color and size of their surroundings. Size and color them with `class` (`size-5`, `text-muted-foreground`), not with attributes. `stroke-width` passes through to the `<svg>`.

Icons compose naturally inside other components:

```razor
<sa-button><sa-icon name="plus"/>New booking</sa-button>
```

To replace Lucide with another bundled pack (or your own pack), clear the default icons before adding the replacement:

```csharp
using StellarAdmin.UI;
using StellarAdmin.UI.Icons;

builder.Services.AddStellarAdminUI()
    .ClearIcons()
    .AddIconPack<TablerOutlineIconPack>();
```

## Adding your own icons

Custom icons are registered on the builder returned by `AddStellarAdminUI()` (in an admin panel app, inside `admin.ConfigureUI(ui => ...)`), then used exactly like the built-in ones. An icon is an `IconDefinition`: the attributes for the `<svg>` element plus the ordered list of shapes (`path`, `circle`, `rect`, …) drawn inside it.

Draw on the same 24 x 24 grid with a 2 px `currentColor` stroke to stay visually consistent with Lucide. Any attribute you put on `<sa-icon>` (such as `class` or `stroke-width`) takes precedence over the definition's attributes. An optional third constructor argument gives keywords, such as `["luggage", "baggage"]`, which an icon picker's search matches besides the name. The built-in Lucide and Tabler icons include their projects' keywords.

### A single icon — `AddIcon`

```csharp
using StellarAdmin.UI;
using StellarAdmin.UI.Icons;

builder.Services.AddStellarAdminUI()
    .AddIcon("voyager-suitcase", new IconDefinition(
        new Dictionary<string, string>
        {
            ["xmlns"] = "http://www.w3.org/2000/svg",
            ["width"] = "24",
            ["height"] = "24",
            ["viewBox"] = "0 0 24 24",
            ["fill"] = "none",
            ["stroke"] = "currentColor",
            ["stroke-width"] = "2",
            ["stroke-linecap"] = "round",
            ["stroke-linejoin"] = "round",
        },
        [
            new SvgShape("rect", new Dictionary<string, string>
            {
                ["x"] = "3", ["y"] = "7", ["width"] = "18", ["height"] = "13", ["rx"] = "2",
            }),
            new SvgShape("path", new Dictionary<string, string>
            {
                ["d"] = "M8 7V5a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2",
            }),
        ]));
```

```razor
<sa-icon name="voyager-suitcase"/>
```

**An icon whose name is already registered replaces the existing one**, including a built-in icon, so the last registration wins.

### An icon pack — `AddIconPack<T>`

For more than a handful of icons, or to override built-in ones, implement `IIconPack` and register it. A pack returns a dictionary of names to definitions, and any pack icon whose name is already registered **replaces** the existing one.

```csharp
public class VoyagerIconPack : IIconPack
{
    private static readonly Dictionary<string, string> SvgAttributes = new()
    {
        ["xmlns"] = "http://www.w3.org/2000/svg",
        ["width"] = "24",
        ["height"] = "24",
        ["viewBox"] = "0 0 24 24",
        ["fill"] = "none",
        ["stroke"] = "currentColor",
        ["stroke-width"] = "2",
        ["stroke-linecap"] = "round",
        ["stroke-linejoin"] = "round",
    };

    public IReadOnlyDictionary<string, IconDefinition> GetIcons()
    {
        return new Dictionary<string, IconDefinition>
        {
            ["voyager-compass"] = new IconDefinition(SvgAttributes,
            [
                Shape("circle", ("cx", "12"), ("cy", "12"), ("r", "9")),
                Shape("path", ("d", "m15.5 8.5-2 5-5 2 2-5z")),
            ]),
        };
    }

    private static SvgShape Shape(string name, params (string Name, string Value)[] attributes)
    {
        return new SvgShape(name, attributes.ToDictionary(a => a.Name, a => a.Value));
    }
}
```

```csharp
builder.Services.AddStellarAdminUI()
    .AddIconPack<VoyagerIconPack>();
```

`TIconPack` must have a parameterless constructor. Packs are evaluated when the app starts. Invalid semantic mappings do not throw or stop startup — they are recorded in `IconOptions.Problems`, logged as warnings at startup under the `StellarAdmin.Configuration` logger category, and skipped so the role keeps its previous icon. Each service provider has its own icon options. Configure icons on the builder before building the application: once configured, the options are frozen, and changing them throws `InvalidOperationException`.

Icon registration uses `IconOptions` in `StellarAdmin.UI.Icons`, and `AddStellarAdminUI()` forwards `AddIcon`, `AddIconPack<TIconPack>`, `MapSemanticIcon`, `RemoveIcon`, and `ClearIcons`. You can also configure `IconOptions` directly through `services.Configure<IconOptions>(...)`. Use `GetIconNames` to list registered names and `TryGetIcon` to look up a definition. Tag helpers read the configured options directly. Treat the options and icon definitions as read-only after startup.

## Prefixing an icon pack

Use the registration callback to keep a pack's icon names separate from other packs:

```csharp
builder.Services.AddStellarAdminUI()
    .AddIconPack<VoyagerIconPack>(pack =>
    {
        pack.Prefix = "voyager:";
        pack.ImportSemanticMappings = false;
    });
```

`Prefix` is literal: an icon named `compass` becomes `voyager:compass`, used as `<sa-icon name="voyager:compass" />`. Only the prefixed name is registered. Include your preferred separator in the prefix, because `null` or an empty string leaves names unchanged. Lookups and removal remain case-insensitive. Reusing the same full name still replaces the existing icon.

`ImportSemanticMappings` defaults to `true`. When enabled, the pack's semantic mapping targets receive the same prefix automatically, and supplied roles replace existing mappings. Set it to `false` to skip reading, validating, and importing the pack's mappings. Existing mappings remain unchanged, although replacing an unprefixed icon still affects roles using that name. You can assign a prefixed icon to a role explicitly with `MapSemanticIcon(role, "voyager:compass")`.

The callback receives `IconPackOptions` and is also available on `IconOptions.AddIconPack<TIconPack>(...)`. Calling `AddIconPack<TIconPack>()` retains unprefixed names and imports semantic mappings.

## Semantic component icons

Built-in components request icons by semantic icon role, such as `PaginationEllipsis` or `DropdownIndicator`. Icon packs can supply these mappings by implementing `GetSemanticIconMappings()` alongside `GetIcons()`:

```csharp
public IReadOnlyDictionary<SemanticIconRole, string> GetSemanticIconMappings()
{
    return new Dictionary<SemanticIconRole, string>
    {
        [SemanticIconRole.PaginationEllipsis] = "my-dots",
        [SemanticIconRole.DropdownIndicator] = "my-caret-down",
    };
}
```

Each mapped name must exist in the icons supplied by that same pack, even if an icon with that name is already registered. If a pack maps a role to a name it does not supply (or `MapSemanticIcon` names an unregistered icon), registration does not throw or stop startup — it records the issue in `IconOptions.Problems`, logs a warning at startup (`StellarAdmin.Configuration`), and skips the mapping so the role keeps its previous icon. Later packs replace mappings for the roles they supply and preserve other mappings. Packs can omit `GetSemanticIconMappings()`, which defaults to an empty mapping.

Override a role using an already registered icon on `AddStellarAdminUI()` (or `IconOptions`):

```csharp
builder.Services.AddStellarAdminUI()
    .MapSemanticIcon(SemanticIconRole.PaginationEllipsis, "ellipsis-vertical");
```

To replace Lucide completely, call `ClearIcons()` followed by `AddIconPack<TIconPack>()` on `AddStellarAdminUI()` (or `IconOptions`). Clearing removes both icons and mappings. A replacement pack should map all 73 roles below, because unmapped roles render the missing-icon placeholder. Partial mappings are allowed (for example, `TablerFilledIconPack` maps 39 roles and leaves `RichText*` and `CollectionEditor*` unmapped unless paired with an outline pack). `RemoveIcon(name)` also removes mappings targeting that name, case-insensitively. Replacing a named definition updates every role that refers to it.

`GetSemanticIconName(role)` returns the mapped name, or `null` when unmapped. `<sa-icon>` accepts only an explicit icon name and has no semantic role attribute. Existing component child-content overrides remain supported.

| Category | Role | Default Lucide icon |
|----------|------|---------------------|
| Navigation | `AccordionIndicator` | `chevron-down` |
| Navigation | `BreadcrumbEllipsis` | `ellipsis` |
| Navigation | `BreadcrumbSeparator` | `chevron-right` |
| Navigation | `CarouselNext` | `chevron-right` |
| Navigation | `CarouselPrevious` | `chevron-left` |
| Navigation | `DropdownIndicator` | `chevron-down` |
| Navigation | `PaginationEllipsis` | `ellipsis` |
| Navigation | `PaginationFirst` | `chevron-first` |
| Navigation | `PaginationLast` | `chevron-last` |
| Navigation | `PaginationNext` | `chevron-right` |
| Navigation | `PaginationPrevious` | `chevron-left` |
| Navigation | `RowDetailIndicator` | `chevron-right` |
| Navigation | `ScrollToEnd` | `arrow-down` |
| Navigation | `SubmenuIndicator` | `chevron-right` |
| Navigation | `ToggleSidebar` | `panel-left` |
| Controls & data | `BooleanFalse` | `x` |
| Controls & data | `BooleanTrue` | `check` |
| Controls & data | `CheckboxSelected` | `check` |
| Controls & data | `ChoiceSelected` | `check` |
| Controls & data | `Close` | `x` |
| Controls & data | `MenuItemSelected` | `check` |
| Controls & data | `OtpSeparator` | `minus` |
| Controls & data | `RadioSelected` | `circle` |
| Controls & data | `Search` | `search` |
| Controls & data | `SortAscending` | `arrow-up` |
| Controls & data | `SortDescending` | `arrow-down` |
| Controls & data | `SortUnsorted` | `chevrons-up-down` |
| Status & feedback | `ChecklistDone` | `circle-check` |
| Status & feedback | `ChecklistInProgress` | `circle-dot` |
| Status & feedback | `ChecklistTodo` | `circle` |
| Status & feedback | `Error` | `octagon-x` |
| Status & feedback | `Info` | `info` |
| Status & feedback | `Loading` | `loader-circle` |
| Status & feedback | `Success` | `circle-check` |
| Status & feedback | `Warning` | `triangle-alert` |
| Media & actions | `Image` | `image` |
| Media & actions | `ImageError` | `image-off` |
| Media & actions | `Remove` | `trash` |
| Media & actions | `Upload` | `upload` |
| Rich text | `RichTextBold` | `bold` |
| Rich text | `RichTextBulletedList` | `list` |
| Rich text | `RichTextClearCells` | `eraser` |
| Rich text | `RichTextCode` | `code` |
| Rich text | `RichTextCodeBlock` | `square-code` |
| Rich text | `RichTextColumnHandle` | `grip-horizontal` |
| Rich text | `RichTextDivider` | `minus` |
| Rich text | `RichTextHeaderColumn` | `panel-left` |
| Rich text | `RichTextHeaderRow` | `panel-top` |
| Rich text | `RichTextHeading1` | `heading-1` |
| Rich text | `RichTextHeading2` | `heading-2` |
| Rich text | `RichTextHeading3` | `heading-3` |
| Rich text | `RichTextImage` | `image-plus` |
| Rich text | `RichTextInsertColumnAfter` | `arrow-right-to-line` |
| Rich text | `RichTextInsertColumnBefore` | `arrow-left-to-line` |
| Rich text | `RichTextInsertRowAbove` | `arrow-up-to-line` |
| Rich text | `RichTextInsertRowBelow` | `arrow-down-to-line` |
| Rich text | `RichTextItalic` | `italic` |
| Rich text | `RichTextLink` | `link` |
| Rich text | `RichTextMergeCells` | `table-cells-merge` |
| Rich text | `RichTextNumberedList` | `list-ordered` |
| Rich text | `RichTextParagraph` | `pilcrow` |
| Rich text | `RichTextQuote` | `text-quote` |
| Rich text | `RichTextRedo` | `redo-2` |
| Rich text | `RichTextRowHandle` | `grip-vertical` |
| Rich text | `RichTextSplitCell` | `table-cells-split` |
| Rich text | `RichTextStrikethrough` | `strikethrough` |
| Rich text | `RichTextTable` | `table` |
| Rich text | `RichTextUnderline` | `underline` |
| Rich text | `RichTextUndo` | `undo-2` |
| Rich text | `RichTextUnlink` | `unlink` |
| Collection editor | `CollectionEditorAdd` | `plus` |
| Collection editor | `CollectionEditorHandle` | `grip-vertical` |
| Collection editor | `CollectionEditorRemove` | `x` |

Supply glyphs compatible with component styling: the accordion indicator points down when closed and rotates 180 degrees when open, the row detail indicator points right when collapsed and rotates 90 degrees when expanded, loading icons rotate continuously, carousel navigation adapts to orientation and text direction, and `ScrollToEnd` rotates for scrolling to the start. Admin panel view icons and application-selected icon names are outside this semantic mapping.

## API reference

| Member | Description |
|--------|-------------|
| `AddIcon(name, iconDefinition)` | Registers a single icon. A same-named icon replaces the existing one. |
| `AddIconPack<TIconPack>()` | Instantiates `TIconPack` and registers every icon and semantic mapping it returns. Same-named icons replace existing ones. |
| `AddIconPack<TIconPack>(Action<IconPackOptions>)` | Registers a pack with `IconPackOptions` (`Prefix`, `ImportSemanticMappings`). Available on both `StellarAdminUIBuilder` and `IconOptions`. |
| `ClearIcons()` | Removes all icons and semantic mappings registered before this call. Available on both `StellarAdminUIBuilder` and `IconOptions`. |
| `IconPackOptions` | Options for pack registration: `Prefix` (default `null`) and `ImportSemanticMappings` (default `true`). |
| `IconOptions.Problems` | `IReadOnlyList<string>` describing invalid or skipped icon mappings logged at startup under `StellarAdmin.Configuration`. |
| `IconOptions.MapSemanticIcon(role, name)` | Assigns a registered icon to a semantic role. Skips and records a problem if `name` is unregistered. |
| `IconOptions.GetSemanticIconName(role)` | Returns the mapped icon name, or `null`. |
| `IIconPack.GetIcons()` | Returns the icons in the pack, keyed by name (`IReadOnlyDictionary<string, IconDefinition>`). |
| `IIconPack.GetSemanticIconMappings()` | Optional role-to-name mappings (`IReadOnlyDictionary<SemanticIconRole, string>`). |
| `LucideIconPack`, `TablerOutlineIconPack`, `TablerFilledIconPack` | Bundled `IIconPack` implementations in `StellarAdmin.UI.Icons`. |
| `IconDefinition.Attributes` | Attributes rendered on the `<svg>` element (`viewBox`, `fill`, `stroke`, …). Attributes on `<sa-icon>` take precedence. |
| `IconDefinition.Shapes` | The shapes rendered inside the `<svg>`, in order (`IReadOnlyList<SvgShape>`). |
| `IconDefinition.Keywords` | Words an icon picker's search matches besides the name (`IReadOnlyList<string>`), empty unless given. |
| `SvgShape.Name` | The SVG element name — `path`, `circle`, `rect`, `line`, `polyline`. |
| `SvgShape.Attributes` | Attributes on the shape element — `d`, `cx`, `cy`, `r` (`IReadOnlyDictionary<string, string>`). |

Types live in the `StellarAdmin.UI.Icons` namespace. `IconDefinition` and `SvgShape` copy what they are given, so changing a dictionary or list after creating an icon doesn't change the icon.
