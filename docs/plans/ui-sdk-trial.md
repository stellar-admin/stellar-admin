# ui-sdk trial

Status: in progress (2026-11-22). The proof of concept is built in the `ui-sdk-rework` worktree; waiting on Jerrie's decisions below before more work.

The aim is to find out whether ui-sdk's web components (`@ui-sdk/web` and `@ui-sdk/core` 0.1.0-beta.13, Apache-2.0) can replace the web components we wrote ourselves. The trial swaps four components and removes our versions, so the samples show the real result.

## Decisions made

- 2026-11-22: trial with four swaps, chosen because together they test the concerns below: Dropdown Menu → `ui-menu`, Command in a dialog → `ui-command` + `ui-dialog`, Slider → `ui-slider`, Tabs with our More overflow menu → `ui-tabs`.
- 2026-11-22: change the real tag helpers (not copies), so the swaps can be tried in DocsSamples.
- 2026-11-22: delete our versions of the swapped components rather than keep both; this worktree is a proof of concept.
- Kept our `sa-*` classes and styles; the CSS only switched to ui-sdk's state attributes (`data-highlighted`, `data-open`, `data-empty`, `data-checked`, `data-starting-style`).
- Kept our public events through small shims, because ui-sdk's events don't bubble: `itemselect` (Command), `tabshow` and `tabhide` (Tabs).
- Kept `sel-dialog` for Dialog, AlertDialog, Sheet and Image; only the command dialog uses ui-sdk's dialog.

## Outstanding questions

1. Should the 50 failing unit tests be rewritten for the new markup now, or after deciding whether to keep ui-sdk?
2. Are the bundle growth (see Size) and menus that need the script to open acceptable? If not, ui-sdk probably isn't viable as a full replacement.

## Findings

What each concern turned out like:

- Markup and CSS: mostly a tag swap. The slider was the hard one: ui-sdk positions thumbs with its own inline styles, so the server now writes the same styles for the first paint, and our edge thumb alignment became a CSS `transform`.
- Before the script loads: tabs, command and slider render correctly from the server. Menus don't open without the script; ours did, through native `popover`.
- htmx: items added later are picked up (lookup-sheet results, Load more, the tab list's More menu rebuilt on resize). After Load more the highlight jumps back to the first result.
- Extending theirs: `sel-tab-list` now runs on ui-sdk's Tabs and Menu. It needed the shims listed under Changes.
- Model binding: a range slider posts `"200/800"` as one value; a value provider splits it back per thumb.
- Known limits: `tabshow` and `tabhide` only fire for user changes, not when a script sets `value`. Enter didn't click menu buttons until `menu-events.js` was added.

### Size

`stellar-admin.js`, minified:

| | Before | After | Growth |
|---|---|---|---|
| Minified | 95,088 B | 334,256 B | 3.5× |
| Gzipped | 27,046 B | 108,924 B | 4.0× |

The build had to turn off code splitting (`codeSplitting: false` in `rolldown.config.js`), because ui-sdk loads its parts with dynamic imports and we ship one file. CSS size wasn't compared.

## Changes

Client:

- `package.json` and the lockfile: `@ui-sdk/web` and `@ui-sdk/core` 0.1.0-beta.13.
- `scripts/build-css.mjs`: `ui-sdk` is the first layer in the layer order.
- Deleted `sel-dropdown-menu.js`, `sel-tabs.js`, `sel-slider.js`, `sel-command.js` and `command-score.js`.
- New shims in `js/web-components/`:
  - `menu-events.js`: Enter and Space click a button menu item, so `onclick` handlers and submit items work from the keyboard.
  - `command-events.js`: dispatches our bubbling `itemselect`, matching items by `value` or by ui-sdk's generated id.
  - `tabs-events.js`: dispatches `tabshow` and `tabhide`.
  - `slider.js`: `value-format`, the `<output>` readouts and mark states.
- `sel-tab-list.js` rewritten on top of `ui-tabs` and `ui-menu`.
- `rich-text-editor.js`: the block menu uses `ui-menu-radio-group`.
- CSS: `dropdown-menu.css`, `tabs.css`, `command.css`, `dialog.css` (open state and the backdrop), `slider.css` (new control part, alignment), `rich-text-editor.css`.

Tag helpers (`src/StellarAdmin.UI/TagHelpers/`):

- DropdownMenu: every part renders a `ui-menu-*` element; items wrap the native button or link in `ui-menu-item as-child`. `DropdownMenuContext` and `DropdownMenuRadioGroupContext` replaced by `DropdownMenuGroupContext`.
- Tabs: `ui-tabs`, `ui-tabs-list`, `ui-tabs-tab` around our button, `ui-tabs-panel`; the More menu is a `ui-menu`.
- Command: `ui-command-*` elements; `CommandFilter.None` renders `filter="false"`. `CommandDialogTagHelper` renders `ui-dialog` with a backdrop, title and description.
- Slider: `ui-slider` with control, track, indicator and thumbs; a range renders a hidden `__sa_slider_range.{name}` marker.
- RichTextEditor: block menu on `ui-menu`; the table menus' separator is a plain `div`.
- New `ModelBinding/SliderRangeValueProviderFactory.cs`, registered in `StellarAdminUIExtensions.cs`.

Admin panel views: the sidebar Search button opens the palette through `ui-dialog-trigger shortcut="mod+k"`; `_CommandPalette.cshtml`, `_LookupResults.cshtml` and `_SidebarUserMenu.cshtml` follow the new events and triggers.

DocsSamples: Command (`_Dialog`, `_KeyboardShortcut`), DropdownMenu events samples, `Showcase/_Overlays` and the Sidebar samples' user menus.

## Verification

Done on 2026-11-22:

- Client build and `tsc` typecheck pass; touched files formatted (oxfmt, csharpier).
- Solution build succeeds.
- `StellarAdmin.UI.Tests`: 776 of 826 pass. The 50 failures are tests asserting the old markup of the swapped components (DropdownMenu, Tabs, Command, Slider tag helper tests). The two new `SliderRangeValueProviderFactoryTests` pass.
- Headless Chromium against DocsSamples and AdminPlayground (on a copy of `app.db`): keyboard, filtering, focus return, submenus, the tab overflow menu, slider form data, formatting and marks, the command palette (Ctrl+K, filter, Enter), the lookup sheet, a ui-sdk menu inside a native modal dialog, and rendering with the script off.

Not checked yet:

- The sidebar user menu (renders only when signed in).
- Dark themes and phone widths.
- CSS bundle size.

## Remaining work if ui-sdk is kept

- Rewrite the 50 failing tests for the new markup.
- Decide on the menus that need the script, and the Load more highlight reset.
- Convert the remaining components (`sel-dialog` and its users, other menus) or record why they stay.
- Website docs and consumer skills for the changed markup and events.
