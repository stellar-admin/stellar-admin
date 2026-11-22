# ui-sdk trial

Status: in progress (2026-11-22). Stage 1 (four components) is built and committed in the `ui-sdk-rework` worktree. Stage 2: Dialog and Alert Dialog are built, checked and committed; paused before Sheet.

The aim is to find out whether ui-sdk's web components (`@ui-sdk/web` and `@ui-sdk/core` 0.1.0-beta.13, Apache-2.0) can replace the web components we wrote ourselves. The trial swaps four components and removes our versions, so the samples show the real result.

## Which components can be replaced

From the first review of ui-sdk's web components (2026-11-22, from their docs), updated with the trial's results:

| Ours | ui-sdk | Status |
|---|---|---|
| `sel-dropdown-menu` | Menu | Replaced in the trial. Menubar and Context Menu would come with it. |
| `sel-command` | Command | Replaced in the trial (fuzzy, contains and server-side filtering). |
| `sel-slider` | Slider | Replaced in the trial; a range posts one `"start/end"` value, so it needed a value provider. |
| `sel-tabs` | Tabs | Replaced in the trial. `sel-tab-list`'s More menu has no counterpart, so ours stays, built on theirs. |
| `sel-toaster` | Toast | Good candidate, not tried. Ours already uses Base UI's state attributes and `--toast-*` variables, which theirs shares. |
| `sel-input-otp` | OTP Input | Good candidate, not tried. Same design as ours: one native input, display-only slots. |
| `sel-carousel` | Carousel | Close match, not tried; both use native scroll-snap. |
| `sel-dialog` (Dialog, Alert Dialog) | Dialog, Alert Dialog | Stage 2. First review said little to gain, but Jerrie wants ui-sdk's triggers from anywhere (`for`, `payload`, `api.open()` returning the result). |
| `sel-dialog` (Sheet) | Drawer, or Dialog's `presentation="sheet"` | Stage 2, after Dialog. The nested lookup sheets decide it. |
| `sel-collapsible` | Collapsible | Little to gain: ours is a thin layer over native elements and invoker commands. |
| `sel-message-scroller`, `sel-image-upload` | Scroll Area (`stick-to-end`), File Input | Partial match only; our preview and scrolling would stay custom. |

No ui-sdk counterpart: `sel-sidebar`, `sel-table`, `sel-collection-editor`, `sel-questionnaire`, `sel-icon-picker`, the rich text editor.

Not checked in detail: ui-sdk's Alert Dialog, Tooltip, Navigation Menu and Combobox. Components ui-sdk has that we could build on later: Menubar, Context Menu, Select, Combobox, Popover, Tooltip, Date Picker.

Other notes from the review: ui-sdk is beta (0.1.0-beta.13), and its Apache-2.0 licence would need an entry in THIRD-PARTY-NOTICES if we keep it.

## Decisions made

- 2026-11-22: trial with four swaps, chosen because together they test the concerns below: Dropdown Menu → `ui-menu`, Command in a dialog → `ui-command` + `ui-dialog`, Slider → `ui-slider`, Tabs with our More overflow menu → `ui-tabs`.
- 2026-11-22: change the real tag helpers (not copies), so the swaps can be tried in DocsSamples.
- 2026-11-22: delete our versions of the swapped components rather than keep both; this worktree is a proof of concept.
- Kept our `sa-*` classes and styles; the CSS only switched to ui-sdk's state attributes (`data-highlighted`, `data-open`, `data-empty`, `data-checked`, `data-starting-style`).
- Kept our public events through small shims, because ui-sdk's events don't bubble: `itemselect` (Command), `tabshow` and `tabhide` (Tabs).
- Stage 1 kept `sel-dialog` for Dialog, AlertDialog, Sheet and Image; only the command dialog used ui-sdk's dialog.
- 2026-11-22: stage 2 adds Dialog, Alert Dialog and Sheet. Keep opening them from outside the dialog (ui-sdk's "Opening from Anywhere": `for`, `payload`, `api.open()`). Order: Dialog and Alert Dialog, then Sheet.
- 2026-11-22: the nested lookup sheets in the admin panel are the deciding test for Sheet (see Stage 2).
- Stage 2 API, accepted by Jerrie on 2026-11-22:
  - New `<sa-dialog-trigger for shortcut>`, `<sa-dialog-close value>` and `<sa-alert-dialog-trigger for shortcut>` wrap the author's button, mirroring ui-sdk's parts. They replace `commandfor`/`command="show-modal"` and `command="close"`.
  - `closedby` is replaced by typed `close-on-outside-press` (default false, as before) and `dismissible` (default true) on `sa-dialog`, and `dismissible` on `sa-alert-dialog`.
  - `sa-alert-dialog-action` and `-cancel` are ui-sdk close parts with their value as the return value. An action with an explicit `type="submit"` stays a plain submit button, because ui-sdk turns a close part's button into `type="button"`; the admin panel's view-page delete uses that to post.
  - `window.stellarAdmin.dialog()` and `alertDialog()` stay, and work on both ui-sdk dialogs (through `api.open()`) and native ones (sheets, until Sheet moves).
  - The JS API sample lost its non-modal `show()` button; ui-sdk sets modality with the `modal` attribute, not per open.

## Outstanding questions

1. Should the 50 failing unit tests be rewritten for the new markup now, or after deciding whether to keep ui-sdk?
2. Are the bundle growth (see Size) and menus that need the script to open acceptable? If not, ui-sdk probably isn't viable as a full replacement.

## Stage 2: Dialog, Alert Dialog and Sheet

Dialog and Alert Dialog come first, as they are simpler; then Sheet.

The cost is the same as for the menus: ours open with native invoker commands before the script loads, theirs need the script. Drawer also adds swipe gestures and snap points to the bundle.

Sheet risk: ui-sdk stacks a dialog or drawer only when it sits inside another one in the DOM. Our `admin-remote-sheet` (`src/StellarAdmin/Client/js/stellar-admin-panel.js`) adds each level to `body` as a sibling and runs the stack itself. Two ways to do it:

- Nest each new level inside the current top level, so ui-sdk handles Esc, focus return and closing children with their parent. Try this first; the check is whether htmx loading into a parent level breaks the children inside it.
- Keep our stack logic, with ui-sdk drawers underneath. Safer, saves less code.

Dialog and Alert Dialog progress (2026-11-22):

- Done: tag helpers, CSS, the JS helpers, all Dialog, Alert Dialog and JS helper samples, the admin panel's two delete confirmations, and the samples that use a dialog (Attachment, Sidebar in a dialog, the Overlays showcase and gallery).
- `sel-toaster` now also recognises ui-sdk's modal dialogs, so toasts stay above an open dialog and clickable; it only knew `dialog:modal`.
- `sel-dialog` stays for Sheet and the image lightbox; the native `.sa-dialog-content` rules stay for the lightbox.

The sheet trial passes only if all of these work in AdminPlayground:

- Open a lookup, choose New, create a record in the nested create sheet, and get it back as the lookup's selection.
- Three levels deep: clicking a covered level closes the ones above it; Esc closes only the top level.
- Closing a level cancels its requests still loading, and removes the level only after it has slid out.
- Retry after a failed load.
- Focus returns to the button that opened each level.

## Findings

What each concern turned out like:

- Markup and CSS: mostly a tag swap. The slider was the hard one: ui-sdk positions thumbs with its own inline styles, so the server now writes the same styles for the first paint, and our edge thumb alignment became a CSS `transform`.
- Before the script loads: tabs, command and slider render correctly from the server. Menus don't open without the script; ours did, through native `popover`.
- htmx: items added later are picked up (lookup-sheet results, Load more, the tab list's More menu rebuilt on resize). After Load more the highlight jumps back to the first result.
- Extending theirs: `sel-tab-list` now runs on ui-sdk's Tabs and Menu. It needed the shims listed under Changes.
- Model binding: a range slider posts `"200/800"` as one value; a value provider splits it back per thumb.
- Dialogs: ui-sdk handles scroll lock, focus return, `aria-labelledby`/`aria-describedby`, `role=alertdialog` and form `method=dialog` return values itself. One synthetic Esc logged two cancelled `openchange` events in the events sample; not checked with a real key press.
- Known limits: `tabshow` and `tabhide` only fire for user changes, not when a script sets `value`. Enter didn't click menu buttons until `menu-events.js` was added.

### Size

`stellar-admin.js`, minified:

| | Before | After | Growth |
|---|---|---|---|
| Minified | 95,088 B | 334,256 B | 3.5× |
| Gzipped | 27,046 B | 108,924 B | 4.0× |

Stage 2 so far: Dialog and Alert Dialog added 1.4 KB (335,643 B, 109,182 B gzipped); Dialog was already in for the command palette.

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

Stage 2, Dialog and Alert Dialog:

- Tag helpers: `Dialog/` (`DialogInternals`, new `DialogTriggerTagHelper`, `DialogCloseTagHelper`; root, title and description on `ui-dialog-*`) and `AlertDialog/` (new `AlertDialogTriggerTagHelper`; root, title, description, action and cancel on `ui-alert-dialog-*`). `PublicAPI.Unshipped.txt` lists the new members.
- Client: `@ui-sdk/web/alert-dialog` imported; `wrappers/dialog.js` and `alert-dialog.js` handle ui-sdk dialogs; `sel-toaster.js` hosts toasts in ui-sdk modals; `dialog.css` and `alert-dialog.css` style `[data-open]`.
- Admin panel: `_ViewPage.cshtml` (delete trigger) and `_FormDeleteDialog.cshtml` (submit action, no cancel form).
- DocsSamples: Dialog, AlertDialog, `Attachment/_Trigger`, `Sidebar/_SidebarInDialog` and the Showcase overlays and gallery parts.

## Verification

Done on 2026-11-22:

- Client build and `tsc` typecheck pass; touched files formatted (oxfmt, csharpier).
- Solution build succeeds.
- `StellarAdmin.UI.Tests`: 776 of 826 pass. The 50 failures are tests asserting the old markup of the swapped components (DropdownMenu, Tabs, Command, Slider tag helper tests). The two new `SliderRangeValueProviderFactoryTests` pass.
- Headless Chromium against DocsSamples and AdminPlayground (on a copy of `app.db`): keyboard, filtering, focus return, submenus, the tab overflow menu, slider form data, formatting and marks, the command palette (Ctrl+K, filter, Enter), the lookup sheet, a ui-sdk menu inside a native modal dialog, and rendering with the script off.

Stage 2, done on 2026-11-22:

- Client build and `tsc` pass; touched JS and C# formatted.
- `StellarAdmin.UI.Tests`: still 776 of 826; there were no Dialog or Alert Dialog tag helper tests.
- Headless Chromium on DocsSamples: Dialog (open, centring, title and focus, backdrop, Esc, outside press for each dismiss setting, form return values and validation, events with cancel, `open` and `api.open()`), Alert Dialog (roles, outside press ignored, return values, `confirmAsync()`), the JS helper pages, Sidebar in a dialog, Attachment preview, and the Overlays showcase with toasts on top.
- AdminPlayground on a copy of `app.db`: the index row delete (htmx with `confirmAsync()`) and the view page delete (posts the form) both delete; Cancel keeps the record.

Not checked yet:

- The sidebar user menu (renders only when signed in).
- Dark themes and phone widths.
- Dialogs before the script loads (they can't open; not checked for layout shift).
- CSS bundle size.

## Remaining work if ui-sdk is kept

- Rewrite the 50 failing tests for the new markup.
- Decide on the menus that need the script, and the Load more highlight reset.
- Decide which of the untried candidates to convert (Toast, OTP Input, Carousel; maybe Collapsible and Dialog), and record why the others stay.
- Add ui-sdk to THIRD-PARTY-NOTICES.
- Website docs and consumer skills for the changed markup and events.
