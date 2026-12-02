---
name: stellar-admin-ui
description: "Build ASP.NET Core MVC and Razor Pages UIs with the StellarAdmin.UI library. Covers setup, sa-* Tag Helpers, forms and validation, page layouts and navigation, linking a theme file, dark mode, icons, and client interactivity. Use when building or editing StellarAdmin UI markup, forms, layouts, or styling in .cshtml files, or when the user asks how to use StellarAdmin.UI. Does not cover StellarAdmin admin-panel configuration or resource workflows. Creating or changing a theme is the stellar-admin-theme skill."
metadata:
  author: StellarAdmin
---

# Building UIs with StellarAdmin.UI

StellarAdmin.UI is a library of **ASP.NET Core Tag Helpers** that mirror [shadcn/ui](https://ui.shadcn.com/), for building MVC / Razor Pages UIs. It ships as the `StellarAdmin.UI` NuGet package. Every component is a server-rendered `<sa-*>` element. Interactivity that HTML and CSS can't do alone comes from small bundled web components (`<sel-*>`), which you never write by hand — the tag helpers emit them.

Use this skill when writing or editing StellarAdmin markup in MVC or Razor Pages `.cshtml` files. ASP.NET Core Tag Helpers are not supported in Blazor `.razor` components.

## Version compatibility

This skill is maintained alongside StellarAdmin. Its references follow the repository's default branch and may include changes newer than the application's installed NuGet package. Check the application's package references (including `Directory.Packages.props` when present) before applying API examples, and verify relevant APIs against the installed version's source or documentation when needed. Installing or updating the skill does not update NuGet packages.

## How to use this skill

For installation requests, establish the setup scope before editing: **basic installation** (packages, services, tag helper registration, CSS and JS, preserving the existing layout and Bootstrap) or **layout conversion** (also adapt the default layout and remove Bootstrap where no longer needed). If the user has not already chosen, ask using the [setup guide](references/setup.md#choose-the-installation-scope). A request to install StellarAdmin alone does not authorize layout conversion.

The detail lives in `references/`, loaded on demand — open only what the task needs:

- **[setup](references/setup.md)** — is StellarAdmin installed and wired up? Read this when a project is new to StellarAdmin, or when components render as plain unstyled HTML (missing CSS/JS, or a conflicting CSS framework).
- **[conventions](references/conventions.md)** — the rules that make StellarAdmin markup *correct*. **Read this before writing any non-trivial StellarAdmin markup**; the mistakes it prevents (bare enum strings, broken overlays, classes that silently do nothing) are the common ones.
- **[components-index](references/components-index.md)** — one-line-per-component table (tags + summary). Scan this to find the right component.
- **`references/components/<name>.md`** — per-component reference: exact tag names, every attribute with its type / default / allowed values, and working examples taken from the StellarAdmin docs samples. Open the specific component(s) you're using.
- **[icons](references/icons.md)** — `<sa-icon>` names, and registering custom icons or an icon pack.
- **[javascript](references/javascript.md)** — the `stellar-admin.js` bundle: which components need it, Invoker Commands, driving a dialog with ui-sdk's `api.open()`, the promise-based `window.stellarAdmin.alertDialog()` helper, and `window.stellarAdmin.toast` (including showing server toasts after htmx or `fetch` requests).
- **[templated-views](references/templated-views.md)** — writing your own tag helpers that render through a Razor view, and passing content into named slots with `<sa-slot-content>` / `<sa-slot-outlet>`.

For focused tasks, read the relevant workflow guide:

- **[Forms](references/forms.md)** — fields, validation, model binding, and input composition.
- **[Layout](references/layout.md)** — app shells, navigation, page structure, and cards.
- **[Theming](references/theming.md)** — the default theme, linking a theme file, fonts, dark mode, using the tokens in your own CSS, and menu appearance. Creating or changing a theme (choosing CSS variable values from a description, brand colours, a theme builder link) is the separate **stellar-admin-theme** skill; if it isn't installed, suggest `npx skills add stellar-admin/stellar-admin --skill stellar-admin-theme`.

## The six things to get right (details in conventions.md)

1. **Enums are written fully-qualified in Razor**, not as bare strings: `variant="ButtonVariant.Outline"`, not `variant="outline"`.
2. **Unlisted attributes pass straight through.** Anything not in a component's attribute table — `id`, `style`, `data-*`, `aria-*`, `hx-*`, and the native attributes of the element it renders — is forwarded to the rendered element verbatim.
3. **`class` is appended, not replaced.** Your classes join the component's own. Whether an arbitrary utility like `bg-primary` *exists* depends on the app having its own Tailwind build with StellarAdmin's adapter — see conventions.md §4 before reaching for one.
4. **Overlays open declaratively — never with `onclick`** — but by two different mechanisms. Modals (`<sa-dialog>`, `<sa-alert-dialog>`, `<sa-sheet>`) open from a trigger part wrapped around a button: `<sa-dialog-trigger>` inside the `<sa-dialog>` (next to its `<sa-dialog-content>`), or anywhere on the page with `for="<id>"`; `<sa-dialog-close>` closes it. `<sa-alert-dialog>` and `<sa-sheet>` work the same way, with their own trigger, content and close parts. Popovers (`<sa-popover>`) use the Popover API instead: the trigger carries `popovertarget="<id>"`. Don't mix them.
5. **Kebab-case attributes.** A C# property `ShowCloseButton` binds to `show-close-button`.
6. **Composite components have a required tag hierarchy** (sidebar, accordion, field, menu). Follow the nesting shown in the component's reference — children must sit inside their parent, in order.

## Never hand-author `<sel-*>` elements or runtime `data-*` state

Those are emitted by the tag helpers and driven by the bundled script. Your job is the `<sa-*>` markup only.

## Online documentation

<https://www.stellaradmin.com/docs/ui>
