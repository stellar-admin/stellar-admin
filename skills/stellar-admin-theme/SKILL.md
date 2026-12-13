---
name: stellar-admin-theme
description: >-
  Create or edit a StellarAdmin theme file from a look description ("warm, editorial, dense, green accent"), brand colours or a reference style for StellarAdmin.UI or the StellarAdmin admin panel, link it, load its fonts, and generate a theme builder link to preview and tune it. Use when the user wants a new look, a custom theme, brand colours, different density, rounder or sharper corners, flatter or deeper surfaces, or other fonts in a StellarAdmin app. Only covers creating and editing theme files. For linking an existing theme, adding a dark-mode toggle, using foundation tokens or writing sa-* component markup, use stellar-admin-ui. For installing or configuring the admin panel, use stellar-admin-setup or stellar-admin.
license: MIT
metadata:
  author: StellarAdmin
  internal: true
---

# Creating StellarAdmin themes

StellarAdmin's stylesheet, `stellar-admin.css`, carries every component and the default theme. Any other look is a short CSS file of **theme variables** (`--sa-accent`, `--sa-radius`, `--sa-density`, …) that the app owns and links after the stylesheet. Every colour, size and shadow derives from the variables, so a theme changes all components at once, in light and dark mode, without component CSS.

## Version compatibility

This skill is published alongside a StellarAdmin release. Theme files using theme variables need a StellarAdmin.UI package (earlier releases were named StellarAdmin.TagHelpers) that ships `stellar-admin.css`. If the app's package instead ships one bundle per theme (`stellar-admin.observatory.css`, `stellar-admin.shadcn.nova.css`, …), it predates theme variables: tell the user, and don't write a theme file for it. The installed package lists its variables in `stellar-admin.theme-variables.json` (served at `/_content/StellarAdmin.UI/stellar-admin.theme-variables.json`). Don't use a variable that file doesn't list.

## Workflow

1. **Find what the app has.** Check the package version, the layout's stylesheet links (or, in an admin panel app, `AddStylesheet` calls in `Program.cs`), and any existing theme file. Changing an existing theme means editing its variables, not starting over.
2. **Choose the variables.** Read the [theme variable reference](references/theme-variables.md). Start from the default, or from the worked example closest to the request, and set only the variables the request calls for. A theme of four to ten variables is normal. Use its "From a description to variables" table for adjectives. Brand colours can be any CSS colour syntax, hex included. If the request is vague, make reasonable choices and say what you chose rather than asking about every variable.
3. **Write the theme file**, for example `wwwroot/css/theme.css`, with a header comment that describes the look and carries a theme builder link. Place variables on `:root` inside `@layer sa.theme`, following the [worked examples](references/theme-variables.md#worked-examples) and the [theme builder link example](references/theme-variables.md#link-the-result-to-the-theme-builder). When dark mode should shift its palette (for example, warm paper turning to cool slate), override those Tier 0 variables in a `.dark` rule inside `@layer sa.theme`. Reserve Tier 1 foundation tokens (`--sa-color-danger`, `--sa-radius-container`, …) for targeted adjustments, and `@layer sa.overrides` for structural or component-specific tweaks no theme variable covers.
4. **Link it after `stellar-admin.css`.** In a StellarAdmin.UI app's layout:

   ```razor
   <link rel="stylesheet" href="/_content/StellarAdmin.UI/stellar-admin.css" asp-append-version="true"/>
   <link rel="stylesheet" href="~/css/theme.css" asp-append-version="true"/>
   ```

   In an admin panel app, register it in `Program.cs`. The admin panel layout links `stellar-admin.css` first, then registered stylesheets in order:

   ```csharp
   builder.Services.AddStellarAdmin(admin =>
   {
       admin.AddStylesheet("~/css/theme.css");
   });
   ```

5. **Load its fonts.** The stylesheet never downloads fonts. Each font variable is a stack that falls back to native fonts. For a web font, link its stylesheet from the layout before `stellar-admin.css` (or call `admin.AddStylesheet("https://fonts.googleapis.com/…")` in an admin panel app). See the [theme builder link example](references/theme-variables.md#link-the-result-to-the-theme-builder) for a Google Fonts `<link>` tag. A builder download may begin with `@import url("https://fonts.googleapis.com/…")` instead. That works only as the first statement of a file that is linked. In a file that is itself `@import`ed, browsers drop it silently.
6. **Hand over** the theme builder link, so the user can see the theme on real components, tune it, and download the result to replace the file.

Text contrast is the foundation token formulas' job: text on the accent switches between white and near-black automatically, and accent fills and accent text are adjusted to pass 4.5:1. Don't check contrast, unless the theme overrides `--sa-color-on-accent` directly at Tier 1.

To return to the default theme, remove the theme file's link. To offer several themes, keep one file per theme and switch which one is linked.

## Part of a page

The same theme variables re-derive everything inside the element they are set on. `data-sa-density="compact"` or `"comfortable"` changes a section's density. `data-sa-scope` creates a theme scope on an element that sets its own theme variables, such as a branded panel:

```razor
<section data-sa-scope style="--sa-accent: oklch(0.6 0.15 150); --sa-radius: 9999px;">
    <sa-button>Book now</sa-button>
</section>
```

Dark mode is the `dark` class on an ancestor, usually `<html>`. A theme needs nothing extra for it.

## Online tools

- Theme builder: <https://www.stellaradmin.com/theme-builder>
- Theming documentation: <https://www.stellaradmin.com/docs/ui/theming>
