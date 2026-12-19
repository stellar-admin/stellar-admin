# Setting up StellarAdmin.UI

StellarAdmin.UI ships as the **`StellarAdmin.UI`** NuGet package. A project needs four things wired up before any `<sa-*>` tag helper renders correctly. If components render as plain, unstyled HTML, one of these steps is missing (usually 3 or 4).

## Contents

- [Choose the installation scope](#choose-the-installation-scope)
- [1. Install the package](#1-install-the-package)
- [2. Register services (`Program.cs`)](#2-register-services-programcs)
- [3. Register the tag helpers (`_ViewImports.cshtml`)](#3-register-the-tag-helpers-_viewimportscshtml)
- [4. Reference the CSS asset (your layout, e.g. `_Layout.cshtml`)](#4-reference-the-css-asset-your-layout-eg-_layoutcshtml)
- [Optional: convert the layout and remove Bootstrap](#optional-convert-the-layout-and-remove-bootstrap)
- [Optional: use another theme](#optional-use-another-theme)
- [Optional: Tailwind utilities in your own markup](#optional-tailwind-utilities-in-your-own-markup)
- [Quick smoke test](#quick-smoke-test)

## Choose the installation scope

Before changing a project for installation, ask the user which scope they want unless their request already makes the choice explicit:

> Would you like a basic installation that keeps your current layout and Bootstrap, or should I also convert the default layout to StellarAdmin and remove Bootstrap where it is no longer needed?

Use a structured choice or picker when available. Otherwise ask a concise text question with both options.

- **Basic installation:** complete steps 1–4. Add the necessary asset references to the existing layout, preserving its structure, navigation, page markup, existing stylesheets, and scripts. Do not remove Bootstrap or redesign the app shell.
- **Installation with layout conversion:** complete steps 1–4, then adapt the default layout using the [layout guide](layout.md) and perform the Bootstrap cleanup below. Preserve application routes, content, Razor sections, and behavior while converting the presentation.

Wait for the choice before making installation changes. An unanswered question does not authorize layout conversion. Honor a scope already specified by the user without asking again. This choice applies to installation, not every later component edit.

## 1. Install the package

```bash
dotnet add package StellarAdmin.UI
```

## 2. Register services (`Program.cs`)

```csharp
using StellarAdmin.UI;

builder.Services.AddStellarAdminUI();
```

`AddStellarAdminUI()` (namespace `StellarAdmin.UI`) registers the tag helper services and `IconOptions`, with the **Lucide** icon pack as the default. It returns a `StellarAdminUIBuilder` for icons, form defaults (`ConfigureForms`) and data grid defaults (`ConfigureDataGrids`). `AddStellarAdminUI(ui => ...)` takes the same settings as a callback. An application that uses the `StellarAdmin` admin panel calls `AddStellarAdmin(...)` instead, which registers the UI for it.

Theme selection is **not** part of registration: the theme is whichever stylesheets the layout links (step 4).

## 3. Register the tag helpers (`_ViewImports.cshtml`)

```razor
@using StellarAdmin.UI
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
@addTagHelper *, StellarAdmin.UI
```

Without `@addTagHelper *, StellarAdmin.UI`, Razor treats `<sa-*>` as unknown HTML and emits it verbatim — no styling, no behavior. The `@using` is what lets you write enum values like `ButtonVariant.Outline` unqualified.

Keep the framework's own line (`Microsoft.AspNetCore.Mvc.TagHelpers`) — the default project templates already include it. StellarAdmin builds on it: `asp-for`, `asp-page`, `asp-route-*`, `asp-items` and `asp-append-version` are resolved by the framework's tag helpers, so without that line they render as literal attributes and model binding silently does nothing.

## 4. Reference the CSS asset (your layout, e.g. `_Layout.cshtml`)

The assets are served from the package as static web assets under `_content/StellarAdmin.UI/`. `stellar-admin.css` carries every component and the default theme:

```razor
<link rel="stylesheet" href="/_content/StellarAdmin.UI/stellar-admin.css" asp-append-version="true"/>
```

- The **CSS** carries all component styling and the default theme. Missing it → unstyled components. Another theme is an optional file of theme variables linked after it. See [theming](theming.md).
- **No JavaScript `<script>` tag is needed in the layout.** Each interactive tag helper renders its own `<script type="module">` pointing at `_content/StellarAdmin.UI/js/<component>.js` (once per HTTP request), so pages download JavaScript only for the interactive components they actually render, including components swapped in by htmx. See [javascript.md](javascript.md).

Both the stylesheet and component JS modules are **static web assets**, so the app must serve them — the default templates already call `app.MapStaticAssets()` (or `app.UseStaticFiles()` on older templates). If `/_content/StellarAdmin.UI/...` URLs 404, that's the missing piece rather than anything StellarAdmin-specific.

The package targets **net10.0**, so the app must be on .NET 10 or later. The stylesheet needs Chrome and Edge 119, Safari 18 or Firefox 146 or later (it uses relative colour syntax, `color-mix()`, cascade layers, native nesting, `:has()` and `@scope` without fallbacks). In older browsers colours fail silently.

## Optional: convert the layout and remove Bootstrap

Perform this only when the user selected layout conversion or explicitly requested it. Replace the default layout's Bootstrap-dependent markup with StellarAdmin components and appropriate application CSS. Check remaining pages and scripts for Bootstrap dependencies before removing its stylesheet, JavaScript references, or installed assets. If other pages still depend on Bootstrap, explain what remains and ask before expanding the conversion beyond the agreed layout scope. Do not remove unrelated stylesheets, scripts, or validation dependencies as cleanup.

For basic installation, retain Bootstrap and explain that CSS resets and overlapping styles can affect rendering when the frameworks coexist. Check both a StellarAdmin component and the existing layout. Report any observed conflicts and offer a separate layout conversion rather than silently removing the existing framework. Keeping the markup and assets does not guarantee an unchanged appearance after adding the StellarAdmin stylesheet.

## Optional: use another theme

The default theme needs nothing more. For another look, link a theme file (written in `@layer sa.theme` or downloaded from the [theme builder](https://www.stellaradmin.com/theme-builder)) after `stellar-admin.css`:

```razor
<link rel="stylesheet" href="/_content/StellarAdmin.UI/stellar-admin.css" asp-append-version="true"/>
<link rel="stylesheet" href="~/css/theme.css" asp-append-version="true"/>
```

See [theming.md](theming.md) for the full theme file format, fonts, dark mode, and using foundation tokens in your own CSS. Creating or editing a theme file is the **stellar-admin-theme** skill's job.

## Optional: Tailwind utilities in your own markup

Steps 1–4 style the `<sa-*>` components. `stellar-admin.css` contains no utility classes, so `class="bg-primary"` or `class="mt-4"` in your own Razor does nothing unless the app runs its own Tailwind v4 build. If it does, declare StellarAdmin's cascade layer order first (putting `ui-sdk` first) and import the package's Tailwind adapter after Tailwind. The layer names and their order are a stable part of the public API:

```css
@layer ui-sdk, theme, base, sa.reset, sa.tokens, sa.components, components, sa.theme, sa.overrides, utilities;
@import "tailwindcss";
@import "<path>/stellar-admin.tailwind.css";
```

Keep the `<link>` from step 4. See [theming.md](theming.md#tailwind-utilities-in-your-own-markup) for copying and wiring `stellar-admin.tailwind.css`, or [theming.md](theming.md#use-the-tokens-in-your-own-css) to style custom markup with foundation tokens instead.

## Quick smoke test

Drop this on a page. If it renders as a styled alert, setup is correct:

```razor
<sa-alert>
    <sa-alert-title>Success! You have configured StellarAdmin correctly.</sa-alert-title>
</sa-alert>
```

## Online documentation

Full component docs and live examples: <https://www.stellaradmin.com/docs/ui>
