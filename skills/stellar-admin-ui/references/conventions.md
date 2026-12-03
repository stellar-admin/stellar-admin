# StellarAdmin Tag Helper conventions

Read this before writing non-trivial StellarAdmin markup. These are the rules that separate markup that works from markup that silently renders wrong.

## 1. Enums are fully-qualified in Razor

Attributes backed by a C# enum take the **fully-qualified enum value**, not a lowercase string:

```razor
<!-- correct -->
<sa-button variant="ButtonVariant.Outline" size="ButtonSize.Small">Save</sa-button>

<!-- wrong — Razor can't bind "outline" to a ButtonVariant -->
<sa-button variant="outline">Save</sa-button>
```

Each component reference lists the enum type and its allowed members. When an enum attribute is omitted, the component's documented default applies. This works because `_ViewImports.cshtml` carries `@using StellarAdmin.UI` (see `setup.md`).

## 2. Attributes are kebab-case

A bound C# property maps to a kebab-case HTML attribute: `ShowCloseButton` → `show-close-button`, `MinStepsBetweenThumbs` → `min-steps-between-thumbs`.

## 3. Unlisted attributes pass straight through

A component's reference lists only the attributes it *processes*. Since these tag helpers ultimately render normal HTML elements, **any other attribute you write is forwarded to the rendered element unchanged**:

- Global HTML attributes — `id`, `style`, `title`, `hidden`.
- `data-*` and `aria-*` attributes.
- The native attributes of the rendered element: `href` / `target` on tags that render an `<a>`; `type`, `name`, `value`, `disabled`, `required`, `placeholder` on tags that render an `<input>`, `<select>` or `<textarea>`.
- Event handler attributes, and library attributes such as [htmx](https://htmx.org/) (`hx-get`, `hx-target`, …) or Alpine.js.

```razor
<!-- variant and size are processed; everything else lands on the <button> -->
<sa-button variant="ButtonVariant.Outline" size="ButtonSize.Large"
           id="save" type="submit" form="booking-form" data-testid="save-button"
           hx-post="/bookings">
    Save
</sa-button>
```

Each component reference names the element a tag renders, so you know which native attributes apply. Where a component renders more than one element and needs to be specific about where an attribute lands (Table puts `class` on the `<table>` and other attributes on its scroll container), the reference says so.

## 4. `class` is appended, not replaced

`class` is the one attribute handled differently. Each tag helper controls its styling through its own CSS classes, and the classes you supply are **appended** to them:

```razor
<sa-card class="mx-auto w-full max-w-sm">...</sa-card>
```

renders

```html
<div data-slot="card" class="sa-card mx-auto w-full max-w-sm">...</div>
```

**Whether an arbitrary utility actually exists depends on the app's setup.** If the project runs its own Tailwind build with StellarAdmin's adapter, utilities like `w-full` and `bg-primary` work as usual (and out-rank the component's own rules, because the declared layer order puts utilities last). `stellar-admin.css` itself contains no utility classes (only `sr-only`), so without such a build `class="bg-primary"` silently does nothing.

So: use `class` to adjust a component rather than fighting its base styles, but if the app has no Tailwind build, add your own class and style it in your own stylesheet. Read the theme's tokens there (`var(--sa-color-surface)`, `var(--sa-space-container)`); see [theming](theming.md#use-the-tokens-in-your-own-css).

## 5. Model binding

Form tag helpers accept `asp-for` and behave like the built-in ASP.NET Core tag helpers: the `name`, `id` and `value` come from the bound property, validation state is read from `ModelState`, and labels, descriptions and placeholders are taken from the property's `[Display]` metadata.

```csharp
[Display(Name = "Email address",
         Description = "Where we send your booking confirmation",
         Prompt = "you@example.com")]   // Prompt -> placeholder
[DataType(DataType.EmailAddress)]        // DataType -> input type
[Required]
public string? Email { get; set; }
```

```razor
<sa-input asp-for="Email" />
```

See the [forms](forms.md) guide for the full form story.

## 6. Links and routing

Tag helpers that render an `<a>` — Link Button, Breadcrumb links, Pagination links, Tab links, Link Item, Sidebar menu links — accept either a raw `href` or the standard ASP.NET Core routing attributes (`asp-page`, `asp-controller` / `asp-action`, `asp-route-*`, `asp-area`, `asp-fragment` and friends). Routing attributes are resolved by the framework's own anchor tag helper, so they behave exactly as they do on a plain `<a>`.

```razor
<sa-link-button asp-page="/Bookings/Edit" asp-route-id="@booking.Id">Edit</sa-link-button>
```

## 7. Overlays open declaratively — never with `onclick`

No overlay uses a JS click handler. But **which** declarative mechanism depends on the component, and the two are not interchangeable:

### Modals — trigger and close parts

`<sa-dialog>`, `<sa-alert-dialog>` and `<sa-sheet>` open from a trigger part wrapped around a button, and close from close parts or a `<form method="dialog">`:

- Put `<sa-dialog-trigger>` inside the `<sa-dialog>`, next to its `<sa-dialog-content>`. `<sa-alert-dialog>` and `<sa-sheet>` work the same way, with `<sa-alert-dialog-trigger>` and `<sa-alert-dialog-content>`, and `<sa-sheet-trigger>` and `<sa-sheet-content>`.
- A trigger elsewhere on the page names the overlay with `for="<overlay-id>"`.
- `<sa-dialog-close>` (or `<sa-sheet-close>`) around a button closes the overlay; in an alert dialog, `<sa-alert-dialog-close>` does, with `value="confirm"` on the one that confirms.

```razor
<sa-dialog id="edit-profile">
    <sa-dialog-trigger>
        <sa-button variant="ButtonVariant.Outline">Open</sa-button>
    </sa-dialog-trigger>
    <sa-dialog-content>
        <sa-dialog-header>
            <sa-dialog-title>Edit profile</sa-dialog-title>
        </sa-dialog-header>
        <!-- ... -->
        <sa-dialog-footer>
            <sa-dialog-close>
                <sa-button>Save</sa-button>
            </sa-dialog-close>
        </sa-dialog-footer>
    </sa-dialog-content>
</sa-dialog>
```

### Popovers — `popovertarget` (Popover API)

`<sa-popover>` renders a native **popover**, not a dialog. The trigger points at them with `popovertarget` — there is **no** `commandfor` / `command` here:

```razor
<sa-button variant="ButtonVariant.Outline" popovertarget="view-options">
    Configure view
</sa-button>
<sa-popover id="view-options">
    <!-- ... -->
</sa-popover>
```

`<sa-menu>` needs none of this: nest `<sa-menu-trigger>` and `<sa-menu-content>` inside it and write no ids at all. Only a trigger elsewhere on the page names its menu, with `for="<menu-id>"` on `<sa-menu-trigger>`. A menu link is a plain `<a>` (with `href` or the routing attributes) inside `<sa-menu-item as-child="true">`.

Tooltips and hover-triggered popovers use `interestfor` on the trigger instead — see `javascript.md`.

### Both mechanisms

The trigger **must be a button** — a `<sa-button>` renders one; `popovertarget` on any other element does nothing. The target attribute must reference a real element `id`. For components with trigger parts (dialogs, sheets, menus, collapsibles, sidebars), place the trigger inside the component or set `for="<id>"` when placing it elsewhere. To drive a dialog or sidebar from your own code instead, use its `api` — see `javascript.md`.

> Component examples often use ids that begin with a double hyphen (`id="--dialog-intro"`). That is a docs-site convention for keeping demo ids from colliding, **not** a requirement. Use ordinary ids in your own markup. (The double hyphen on a *`command`* value is different and IS required — it marks a custom command, as in `command="--toggle"`.)

## 8. Composite components have a required tag hierarchy

Many components are a family of tags that must nest correctly (sidebar, accordion, select, menu, field groups, table). Children must sit inside their parent in the documented order — e.g. `<sa-sidebar-menu-item>` inside `<sa-sidebar-menu>` inside `<sa-sidebar-group-content>`. Follow the nesting in each component's reference; don't flatten it.

## 9. Icons: `<sa-icon name="...">`

Icons use `<sa-icon>` with a Lucide icon `name` (kebab-case), e.g. `<sa-icon name="circle-arrow-left"/>`. They render as inline `<svg>` using `currentColor`, so they take the color and size of their surroundings, and compose naturally inside buttons, menu links and badges. See `icons.md` for custom icons.

## 10. Don't hand-author `<sel-*>` or runtime `data-*` state

The `<sel-*>` web components and the `data-state` / `data-side` / `data-open` / `data-mobile` attributes are emitted by the tag helpers and driven at runtime by `stellar-admin.js`. Author only the `<sa-*>` markup; never write `<sel-*>` yourself or set the runtime `data-*` attributes by hand.

## 11. Theming, briefly

`stellar-admin.css` is the default theme; another theme is a file of CSS variables (`--sa-accent`, `--sa-radius`, `--sa-density`, …) linked after it. Colours, radii and spacing are CSS variables derived from them (`--sa-color-*`, `--sa-radius-*`, `--sa-space-*`), and with the Tailwind adapter also utilities like `bg-primary` and `text-muted-foreground` (subject to the Tailwind-build caveat in §4). Prefer these over hard-coded colours so your markup follows the theme and dark mode. Theme files, dark mode and menu appearance are covered by the [theming](theming.md) guide.
