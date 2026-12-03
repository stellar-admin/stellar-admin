# ui-sdk trial

Status: closed (2026-12-03). Jerrie decided to keep ui-sdk: the `ui-sdk-rework` branch is to be merged, and the components under Web components still to migrate continue on master, with no plan of their own yet. Migrated here: Menu (renamed from Dropdown Menu), Menubar, Command, Slider, Tabs, Dialog, Alert Dialog, Sheet, Toast, Input OTP, Collapsible and Carousel, each with its website docs. History: in progress (2026-11-22). Stage 1 (four components) is built and committed in the `ui-sdk-rework` worktree. Stage 2: Dialog and Alert Dialog are built, checked and committed; Sheet is built, checked and committed. Now going through the components one by one to drop the compatibility layers (see Next step). Tabs is migrated (2026-11-24): `<sa-tabs>` on ui-sdk for panels, `<sa-tab-nav>` for links, with its docs; Menu is migrated (2026-11-24, renamed from Dropdown Menu, see Menu pass), with its website docs committed (2026-11-25); Menubar is added on ui-sdk's Menubar (2026-11-28, see Menubar pass), with its website docs committed (`c2b24a71`); Command has dropped its compatibility layer (2026-11-28, see Command pass), with its website docs committed (`28de85e4`); Slider has dropped its compatibility layer (2026-11-30, see Slider pass, committed `846a67e`), with its website docs committed (`c437644c`); Dialog and Alert Dialog have dropped the native `<dialog>` path (2026-12-01, see Dialog pass); Sheet has the Dialog structure (2026-12-02, see Sheet pass); the index page's delete dialog waits for the delete (2026-12-02, see Delete dialog pass); Collapsible renders ui-sdk's Collapsible (2026-12-02, see Collapsible pass); Carousel maps ui-sdk's Carousel elements one to one (2026-12-03, see Carousel pass).

The aim is to find out whether ui-sdk's web components (`@ui-sdk/web` and `@ui-sdk/core` 0.1.0-beta.13, Apache-2.0) can replace the web components we wrote ourselves. The trial swaps four components and removes our versions, so the samples show the real result.

## Which components can be replaced

From the first review of ui-sdk's web components (2026-11-22, from their docs), updated with the trial's results:

| Ours | ui-sdk | Status |
|---|---|---|
| `sel-dropdown-menu` | Menu | Replaced, renamed Menu. Context menus come with it (`<sa-menu-context-trigger>`), and Menubar is added (`<sa-menubar>`). |
| `sel-command` | Command | Replaced in the trial (fuzzy, contains and server-side filtering). |
| `sel-slider` | Slider | Replaced in the trial; a range posts one `"start/end"` value, so it needed a value provider. |
| `sel-tabs` | Tabs | Replaced; `sel-tab-list`'s More menu is dropped, and a list that doesn't fit scrolls. |
| `sel-toaster` | Toast | Replaced (2026-12-02); `<sa-toaster>` renders ui-sdk's region and template, and `window.stellarAdmin.toast` is ui-sdk's toaster. |
| `sel-input-otp` | OTP Input | Replaced (2026-12-02); `<sa-input-otp>` renders ui-sdk's `ui-otp-input`, and `pattern` takes ui-sdk's per-character presets or regular expression. |
| `sel-carousel` | Carousel | Replaced (2026-12-03); one tag helper per `ui-carousel*` element, with loop, align, pages, autoplay and `for`. |
| `sel-dialog` (Dialog, Alert Dialog) | Dialog, Alert Dialog | Stage 2. First review said little to gain, but Jerrie wants ui-sdk's triggers from anywhere (`for`, `payload`, `api.open()` returning the result). |
| `sel-dialog` (Sheet) | Dialog, placed against an edge | Replaced in stage 2; the nested lookup sheets pass. `sel-dialog` is gone (no longer in `src`, checked 2026-12-02). |
| `sel-collapsible` | Collapsible | Replaced (2026-12-02); `<sa-collapsible>` renders ui-sdk's `ui-collapsible`, with trigger and panel parts instead of invoker commands. |
| `sel-message-scroller`, `sel-image-upload` | Scroll Area (`stick-to-end`), File Input | Partial match only; our preview and scrolling would stay custom. |

No ui-sdk counterpart: `sel-sidebar`, `sel-table`, `sel-collection-editor`, `sel-questionnaire`, `sel-icon-picker`, the rich text editor.

Not checked in detail: ui-sdk's Alert Dialog, Tooltip, Navigation Menu and Combobox. Components ui-sdk has that we could build on later: Select, Combobox, Popover, Tooltip, Date Picker. Context Menu and Menubar are now built on its Menu.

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
  - `window.stellarAdmin.alertDialog()` stays, over ui-sdk's `api.open()`; `window.stellarAdmin.dialog()` was dropped (2026-12-02) in favour of `api.open()` and `api.close()`.
  - The JS API sample lost its non-modal `show()` button; ui-sdk sets modality with the `modal` attribute, not per open.
- 2026-11-22, Sheet (built on Jerrie's "do the sheet", same API shape as Dialog): `<sa-sheet-trigger for shortcut>` and `<sa-sheet-close value>`, and `close-on-outside-press` and `dismissible` on `sa-sheet`. Sheet is a `ui-dialog` placed against an edge, not a Drawer: Drawer's dragging and snap points weren't wanted, and Dialog is already in the bundle. Dialog's `presentation="sheet"` only slides up from the bottom.
- 2026-11-22: the admin panel's sheet stack nests each level in the level that opened it (the first approach below), so ui-sdk runs Esc, focus return and closing a level's children. Our code keeps loading, cancelling, Retry, the covered-level click and removal after the slide-out.

- 2026-11-22: if we keep ui-sdk, we do things ui-sdk's way and drop our old way. The trial so far kept compatibility with our previous web components (shims, re-sent events, kept APIs); those go, component by component, and samples, admin panel code and docs follow ui-sdk's events, parts and APIs instead.

- 2026-11-23: Jerrie wants a full conversion to ui-sdk's components, with our own extensions only where absolutely necessary. Order, smallest first: Tabs, Menu, Command, Slider, Dialog and Alert Dialog, Sheet and the admin panel. Each component's failing tests are rewritten in its own pass.
- 2026-11-23, Tabs: the More overflow menu goes (`sel-tab-list`, `overflow`, `more-label`, `TabListOverflow`), as ui-sdk has none; a horizontal list that doesn't fit scrolls sideways, as ui-sdk's docs describe. `tabshow`/`tabhide` go; callers listen for ui-sdk's `valuechange` on `ui-tabs`.

## Outstanding questions

1. Are the bundle growth (see Size) and menus that need the script to open acceptable? If not, ui-sdk probably isn't viable as a full replacement. Decided 2026-12-02: menus that need the script are accepted, as the price of web components. Decided 2026-12-02: the bundle growth is accepted too.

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

Sheet progress (2026-11-22): done: tag helpers, CSS, the admin panel's sheet stack, create sheet and configuration problems sheet, and all Sheet samples and the gallery's sheet. All five criteria below pass.

The sheet trial passes only if all of these work in AdminPlayground:

- Open a lookup, choose New, create a record in the nested create sheet, and get it back as the lookup's selection.
- Three levels deep: clicking a covered level closes the ones above it; Esc closes only the top level.
- Closing a level cancels its requests still loading, and removes the level only after it has slid out.
- Retry after a failed load.
- Focus returns to the button that opened each level.

## Next step: one component at a time

Work through the swapped components one at a time. For each, replace the compatibility layer with ui-sdk's own way, update its callers (admin panel, samples), then check it. The compatibility layers found so far:

- Done 2026-11-28: `command-events.js` (our bubbling `itemselect`) is removed; see Command pass below.
- Done 2026-11-23: `tabs-events.js` (our `tabshow` and `tabhide`) and `sel-tab-list.js` (the More menu) are removed; see Tabs pass below.
- Done 2026-11-24: `menu-events.js` is removed; see Menu pass below.
- Done 2026-11-30: `slider.js` (our `value-format`, `<output>` readouts and mark states) is removed; see Slider pass below.
- Kept (decision 2026-11-30): `SliderRangeValueProviderFactory` and its hidden marker, which split the posted `"start/end"` range back into one value per thumb; MVC can't bind it to an array otherwise.
- Dropped (Jerrie, 2026-12-02): `wrappers/dialog.js` and `stellarAdmin.dialog()`; see "`dialog()` dropped" below. Previously kept (decision 2026-12-01): `wrappers/dialog.js` and `alert-dialog.js`, `stellarAdmin.dialog()` (`showAsync()` with the form's data) and `alertDialog()` (`confirmAsync()`) over `api.open()`. ui-sdk has no form-data equivalent, and its `createConfirm()` is a module import, not on `window`. Their native `<dialog>` path is removed; see Dialog pass below.
- Kept (decision 2026-12-01): `AlertDialogActionTagHelper`'s `type="submit"`, a plain submit button instead of a close part, because a close part makes its button `type="button"`; the view page's delete posts with it.
- Done 2026-11-24: Dropdown Menu items (our `<button>`/`<a>` wrapped in `ui-menu-item as-child`) are bare `ui-menu-item`s or `as-child` on the developer's own element.
- Done 2026-12-02 (see Admin panel sheets pass): the lookup picker's Done button is a close part. The other script closes stay, since nothing presses a close part there.
- Done 2026-12-02 (see Delete dialog pass). After the Sheet pass (Jerrie, 2026-12-01): the index page's delete dialog stays open while the delete runs, through ui-sdk's Close part `action` and `waitUntil()`. Today `hx-confirm="js:confirmResourceDelete()"` closes the dialog before htmx sends the POST, so nothing shows the delete running, and a failure arrives after the dialog is gone. With `action`, the button is pending (`data-pending`, `aria-busy`), Cancel, Esc and outside presses can't close the dialog, screen readers hear the root's `pending-announcement`, a success closes it, and a failure keeps it open with the error and a retry. Needs: `action` on `<sa-alert-dialog-action>`, `pending-announcement` on `<sa-alert-dialog>`, CSS for the pending button and the error, and the index's grid and cards opening the dialog themselves and sending the delete from the action (for example `htmx.ajax()` with the row form's URL and the grid as the target) instead of `hx-confirm`. The view page's delete stays a plain post unless it moves to htmx too.
- Kept `sa-*` classes and styles, with ui-sdk's state attributes.

### Tabs pass (2026-11-23)

Changes:

- Removed `tabs-events.js`, `sel-tab-list.js`, `TabListOverflow`, and `overflow`, `more-label` and the icon options constructor argument on `TabListTagHelper`. The list is always a plain `div`; the Overflow None sample is gone, and the Overflow samples now show scrolling.
- `tabs.css`: a horizontal list's wrapper scrolls sideways with a hidden scrollbar. It has 3 px of padding, offset by a negative margin, so the line indicator and focus rings stay inside the scroller.
- Lazy row detail panels (`_IndexDataGrid.cshtml`) load on `hx-trigger='valuechange[detail.value=="<panel id>"] from:"closest ui-tabs" once'`. htmx 4 needs the `from:` selector quoted when it has a space; unquoted, it silently listened to nothing.
- The home page's setup checklist (`_SetupChecklist.cshtml`) sets `value` on the other steps' `ui-tabs` on `valuechange`, ignoring `imperative` changes so they don't loop. It writes `default-value`, the panels' `hidden` and the tabs' `aria-selected` only before the tabs upgrade, so the remembered choice shows without a flash.
- The Panels Load On Show sample, the XML docs of `sa-tabs` and `sa-tab-panel`, and the generated skills reference follow `valuechange`. Regenerating the skills reference also picked up the earlier stages' Dialog, Alert Dialog, Sheet, Command, Attachment and Sidebar changes.
- The Tabs unit tests were rewritten for the ui-sdk markup.

Verified:

- UI tests: 783/822 pass. All Tabs tests pass; the 39 failures are Slider, Menu and Command. IntegrationTests: 769/804, unchanged; none of the 35 failures is a Tabs test. `npm run check` passes, and `skills check` reports the references up to date.
- AdminPlayground, headless, with Products' row details switched to tabs for the check and then reverted: Related loads once on first selection and doesn't load again.
- Setup checklist: choosing a tab in one step switches all seven. A remembered `agent` choice shows on load. Choosing Code then switches all seven back.
- At phone width (390 px), the products page's tab lists cause no page overflow.
- DocsSamples: the line and default lists scroll when they don't fit, with the full 2 px indicator and focus ring; Load On Show loads.

Not checked: a real touch or trackpad swipe on a scrolling list. The website docs (`tabs.mdx`) still describe the More menu, `overflow` and `tabshow`; they follow once ui-sdk is kept.

### Website docs (2026-11-24)

Website docs follow each completed pass, nothing earlier. On the website branch `ui-sdk-docs` (not committed): the Tabs page, its regenerated demos and snippets (`tabs-overflow-none` removed), and the Tabs row of the JavaScript & Interactivity page. The tabs demos use a new copy of the shared assets; the other demos keep the old one. The JavaScript page as a whole, and `pnpm examples:export` (it stops at the scroll-lock rule's `html[style*="--scrollbar-width"]` selector), wait for the sweep after the last component.

### Tabs follow-up (2026-11-24)

Decisions (Jerrie): render only what ui-sdk asks for, plus the starting state ui-sdk would write (`data-selected`, `data-disabled`, `data-slot`, `data-orientation`), and style from ui-sdk's state attributes; `<sa-tab-list>` passes `aria-label`/`aria-labelledby` to the tab list; link tabs become ui-sdk link tabs; the outer `div.sa-tabs` goes.

Changes: `<sa-tab-list>` renders `<ui-tabs-list>` itself, and on its own wraps it in a `<ui-tabs>` that takes the `id`. No more `role`, `aria-selected` or `tabindex` from the server. ui-sdk puts a tab's state on the button or link, not on `ui-tabs-tab`, so the server does too. Link lists render `value`, not `default-value`: htmx's swap first copies the old element's attributes onto the new one, so ui-sdk upgraded with the old default and ignored the corrected one (scopes showed the wrong tab after a click). The pager's page-size selector and the setup checklist's pre-upgrade script follow the same markup. The list scrolls itself, with `justify-content: safe center` (plain centering pushed the first tabs past the unscrollable start edge), `min-width: 0` on `.sa-tabs-container`, 3px padding and no border, and extra bottom padding for the line indicator.

Verified: Tabs tests 42/42; UI 785/824, integration 769/804 and EF 184/184, all at their previous baselines. In DocsSamples: every list has `role="tablist"`, one selected tab matching `aria-selected`, no clipped focus ring or indicator, no page overflow, scroll into view on a `value` change, and load on show. In AdminPlayground: scopes and page size keep the right tab selected after an htmx swap, and the setup checklist's tabs sync. Not checked: a focus ring by eye (it didn't show on a scripted focus in headless Chrome; only the room for it was measured) and a screen reader. Accepted as ui-sdk's behavior (Jerrie, 2026-11-24): a link list with no active link shows its first tab selected, because ui-sdk selects the first tab when no value matches; and the selected tab in an overflowing list isn't scrolled into view on load.

Website (`ui-sdk-docs`, not committed): Tabs demos regenerated, and the Tabs page's accessibility and API sections updated.

### Tab navigation split (2026-11-24)

Decisions (Jerrie): tabs that switch panels and a strip of links are two components. `<sa-tabs>` > `<sa-tab-list>` > `<sa-tab>` + `<sa-tab-panel>` stays ui-sdk and has no links. Link strips become `<sa-tab-nav>` with `<sa-tab-nav-link>`, rendered on the server only: a `<nav>` of `<a>`, the current link marked `aria-current="page"`, no custom element and no script. `<sa-tab-link>` and the standalone `<sa-tab-list>` are gone. A page that changes the URL is navigation; panels that load by htmx without changing the URL use `<sa-tabs>`.

Changes: new `TabNavTagHelper`, `TabNavLinkTagHelper` and their own `TabNavOrientation`/`TabNavVariant`, in `TagHelpers/Tabs/` so the skills reference keeps them with Tabs. They share the tabs' CSS (`sa-tabs-list`, `sa-tabs-trigger`); the current link is styled from `aria-current="page"` beside `data-selected`. `<sa-tab-list>` outside `<sa-tabs>` throws. This removes the link counting, the `value` workaround for htmx's attribute copy and the `ui-tabs` wrapper, and a strip with no current link shows none selected. The scopes are a `<sa-tab-nav>` inside a plain `div.sa-resource-index-scopes`, which keeps the old geometry for the divider and indicator; the pager's page-size selector is a `<nav>` labelled by "Rows per page". Samples, ComponentPlayground, the skills reference and `docs/design/identity-configuration.md` updated.

Verified: Tabs tests 46/46; UI 789/828 and integration 768/804 (one failure was the scopes test expecting the old markup, fixed: scope tests 11/11), EF 184/184; the remaining failures are the known Slider/Menu/Command ones. Client `build:css` and `check` pass; `skills check` up to date. In DocsSamples: every nav strip has one current link with the selected look, a disabled link has no `href` at half opacity, no clipped focus ring or indicator, an overflowing strip scrolls, no page overflow; the panel tabs are unchanged. In AdminPlayground (wide and 700px): scopes and page size show the right current link after their htmx swaps, and the scope indicator sits on the divider. Not checked: a screen reader. The current link in an overflowing strip isn't scrolled into view on load.

Website (`ui-sdk-docs`, not committed): Tabs and Page Header nav demos regenerated (the other regenerated demos reverted); Tabs page usage, URL, accessibility and API sections, and Page Header's nav link, updated. `pnpm types:check` and `pnpm build` pass.

Split by component (Jerrie): Tab Navigation has its own folders: `TagHelpers/TabNav/`, its tests, DocsSamples `Pages/TabNav/` (the link samples moved from `Pages/Tabs/`, listed as "Tabbed Navigation"), its own skills reference (`tab-nav.md`, examples in `skills.examples.json`) and its own website page `tab-nav.mdx` ("Tabbed Navigation" in the sidebar, before Tabs), with `tab-nav-*` demos. The Tabs page and samples keep only the panels. The two components still share the tabs CSS. Tabs and TabNav tests 46/46, `skills check` up to date, website `types:check` and `build` pass. Jerrie then edited the docs prose; the Tabs page's Panels example, a repeat of the intro demo, was dropped. Website committed on `ui-sdk-docs`.

Tabs migrated (2026-11-24): the component, Tabbed Navigation, the admin panel's callers, samples, skills reference and website docs are done. Left as they are (Jerrie): the current link in an overflowing `<sa-tab-nav>` isn't scrolled into view on load, and no screen reader check. `pnpm examples:export` waits for the final sweep.

Review against ui-sdk's Tabs docs (2026-11-24, Jerrie's decisions): the server's default skips disabled tabs, like ui-sdk's first enabled tab; panels get `data-slot="tabs-panel"` and `data-selected` from the server; `<sa-tabs activation="TabsActivation.Manual">` (new `TabsActivation` enum) renders ui-sdk's `activation="manual"`, used by the Load On Show sample and the admin panel's lazy row-detail tabs, and documented on the Tabs page. Left for now: `loop`, `keep-mounted`, `hidden-until-found`, panel animation, `<ui-tabs-indicator>` (ours is `::after`, no slide) and `<ui-tabs-tab-icon>`. Verified: Tabs tests pass (TabsTagHelperTests 7/7); in the exported demo, ArrowRight only moves focus and Enter selects and loads the Documents panel.

### Menu pass (2026-11-24)

Jerrie's decisions, numbered as in the conversation:

- 24: plain items render a bare `<ui-menu-item>` (no `<button>` wrapped with `as-child`); callers give it a `value` and handle the menu's `action` or the item's `select` event. `menu-events.js` goes from the UI library. `onclick` samples (`_ClickEvents`) move to `select`/`action`.
- 25 and 31: `<sa-dropdown-menu-item as-child>` binds the item to whatever child the developer puts in it (link, form button, htmx button), ui-sdk's composition. `<sa-dropdown-menu-item-link>` is removed; links become `<sa-dropdown-menu-item as-child><a ...></a></sa-dropdown-menu-item>`, which also gives `asp-page` routing. Style the bound child (e.g. `ui-menu-item[as-child] > *`) so developers don't copy our classes onto it. `type="submit"` handling on the item goes.
- 26: ui-sdk's `shortcut="mod+s"` attribute on the item replaces `<sa-dropdown-menu-shortcut>` (platform hint plus `aria-keyshortcuts`). Check first whether ui-sdk renders the hint on the server.
- 27: rename `close-on-click` to `close-on-select` on plain, checkbox and radio items.
- 28: item icons stay as they are (`<sa-icon>` plus `inset`); `<ui-menu-item-icon>` is left for later.
- 29: Menubar and Context Menu stay out of this pass.
- 30: ui-sdk runs an `as-child` button on Enter through `select` without clicking it (links are followed). The Enter/Space click fix moves to the admin panel's script, scoped to its own menu buttons: logout in `_SidebarUserMenu.cshtml` and delete in `_IndexCards.cshtml`. The Dropdown Menu docs say a button child runs from the keyboard through `select`, not `click`.
- 32: rename Dropdown Menu to Menu, after ui-sdk: `sa-dropdown-menu*` tags become `sa-menu*` (rendering the matching `ui-menu-*`), with the C# types and enums (`DropdownMenuSide` → `MenuSide` and so on), CSS classes, tests, samples (DocsSamples `Pages/DropdownMenu/` → `Pages/Menu/`), the admin panel, the skills reference and the website page (`dropdown-menu` → `menu`, mentioning "dropdown menu" for search). Context Menu and Menubar can later reuse the same item tag helpers with their own trigger. No clash: the only other menu tags are `sa-sidebar-menu*`.

Rest of the pass: rewrite the failing DropdownMenu tests; update the samples (DropdownMenu, Card `_MeetingNotes`, Showcase `_Overlays`, the Sidebar user menus), ComponentPlayground `DropdownMenuItems`, the admin panel's two menus and the skills reference; check the rich text editor's menus (`rich-text-editor.js` uses `ui-menu`); browser checks in DocsSamples and AdminPlayground; update this plan; then the website docs.

Changes:

- `TagHelpers/DropdownMenu/` is `TagHelpers/Menu/`: `Menu*TagHelper`, `MenuSide`, `MenuAlign`, `MenuItemVariant`, `MenuInternals`; `menu.css` with `sa-menu-*` classes; tests, DocsSamples `Pages/Menu/`, ComponentPlayground `Demo/MenuItems`, `util/menu/` and the skills reference (`menu.md`) renamed with it. `PublicAPI.Unshipped.txt` updated.
- `<sa-menu-item>` renders `<ui-menu-item>` with `as-child`, `value`, `shortcut`, `destructive` (from `variant`), `close-on-select`, `disabled` and `data-inset`. `MenuItemLinkTagHelper` and `MenuShortcutTagHelper` are gone; `MenuInternals.RenderShortcut` stays for the rich text editor's key hints, whose destructive table items now use `data-destructive`.
- `menu.css`: a row is a plain item or the first child of an `as-child` item, which is reset (width, border, background, font family, text alignment) to look like the rest. ui-sdk puts an `as-child` item's `<ui-menu-shortcut>` beside the bound element, not in it, so it's positioned over the row's end. Destructive styling follows ui-sdk's `data-destructive`.
- Samples: `_ClickEvents` → `_ActionEvents` (the menu's `action` with item values), `_CloseOnClick` → `_CloseOnSelect` (the item's `select`), Intro and Showcase shortcuts use `shortcut`, `_Links` uses `as-child` links. `skills.examples.json` lists Intro, Links, Action Events and Submenu.
- Admin panel: the user menu's and the cards' links are `as-child` `<a>`s; log out and delete are `as-child` submit buttons. `stellar-admin-panel.js` clicks those two buttons on Enter or Space (capture-phase keydown, scoped to `#sa-user-menu` and `[data-resource-delete]`).
- The user menu and card integration tests select the server-rendered `ui-menu-*` elements; they still asked for `data-slot` attributes only ui-sdk adds in the browser, and were failing before.
- Hand-written skills pages (`conventions.md`, `javascript.md`, `SKILL.md`) no longer describe the menu as a native popover.

Verified:

- Menu tests 8/8; UI 800/823, the 23 failures all Slider, Command and Field (slider). UserMenuTests 12/12, ResourceCardsDataLayoutTests 11/11. `skills check` up to date.
- `util/menu/check.mjs` on ComponentPlayground, 18/18: plain and `as-child` link rows match in all four themes, shortcut hints and `aria-keyshortcuts`, click/Enter/Space run `action` once and close, `close-on-select="false"`, disabled items, type-ahead, submit button item posts by mouse and not by Enter/Space (ui-sdk's behaviour, decision 30), disabled submit, link navigation, submenu, Escape.
- DocsSamples Menu page: Action Events and Close on Select samples work, Intro shows `Ctrl+Shift+P` etc., no script errors. Rich text editor: block menu and slash items keep their layout.
- AdminPlayground (copied database): user menu shows Account (link) and Log out; End + Enter on Log out logs out. Cards: View and Edit links, Enter on Delete opens the delete confirmation.

`MenuAlign.CenterWithin` is removed (Jerrie): it rendered `align="center-within"`, which ui-sdk doesn't know. Headless Chromium here runs no animation frames, so screenshots show menus stuck at `data-starting-style` (half faded); not a menu bug. Not checked: a screen reader, a real touch device.

### Menu additions (2026-11-25)

Jerrie's decisions 35 to 40 add more of ui-sdk's Menu; 41 leaves Menubar until the Menu docs are done.

- 35: `for` on `<sa-menu-trigger>` (written on the `<ui-menu-trigger>`, not the button) opens an `<sa-menu id>` from elsewhere on the page. ui-sdk's `payload` can only be set from script before a trigger is added, so the Triggers Outside sample reads the booking from the trigger that opened the menu, through `openchange`'s `detail.event`.
- 36: `presentation` on `<sa-menu>` (`MenuPresentation`: `Popover`, `Sheet`, `Auto`; ui-sdk's default `Popover` is kept by leaving it unset). `menu.css` styles the sheet (handle, rounded top, the scrim as `--sheet-backdrop`, taller rows); ui-sdk slides, dims and swipes it. In a sheet, a submenu replaces its level, and its trigger heads the level with the chevron pointing back; pressing it goes back.
- 37: `<sa-menu-context-trigger>` renders `<ui-menu-context-trigger tabindex="0">` (an author's `tabindex` wins), with `disabled`.
- 38: `shortcut` on `<sa-menu-trigger>` opens the menu from anywhere (`aria-keyshortcuts` on the button).
- 39: pending items: `event.detail.waitUntil(promise)` in an `action` or `select` listener. `menu.css` shows a spinner at the row's end and hides its shortcut while `data-pending`.
- 40: typed properties: `delay`, `dismissible`, `loop`, `modal` (`MenuModal`: `Pointer`, `Modal`, `NonModal`, rendering `pointer`, `true`, `false`) on `<sa-menu>`; `delay` on `<sa-menu-sub>`; `side-offset` (default 8), `align-offset`, `collision-padding` and `final-focus` on `<sa-menu-content>`; `label` on plain, checkbox and radio items.
- Samples: Triggers Outside the Menu, Context Menu, Trigger Shortcut, Presentation, Pending Items, Offsets, Modal, Dismissible, Keyboard Navigation, Submenu Delay, Final Focus. `skills.examples.json` adds Triggers Outside and Context Menu; `javascript.md` and `conventions.md` mention `for`, pending items and `dismissattempt`.

Verified: Menu tests 22/22; `skills check` up to date; `util/menu/check.mjs` 18/18. Every new sample driven in headless Chromium on DocsSamples: a row's trigger opens the shared menu next to it with that booking (mouse and Enter) and focus returns to it; right-click opens the context menu at the pointer, and Shift+F10 and the context menu key open it; Ctrl+J opens Quick Actions; the sheet presents at the bottom, enters Share With and goes back; Sync stays pending then closes, Share stays open after its rejection; the panel sits 16 px below and 12 px along its trigger; Modal makes the page inert and swallows the outside press, Non-modal lets it reach the counter; Escape doesn't close the dismissible-false menu and raises `dismissattempt`; arrow keys stop at the first item and typing "of" finds Offline by its label; Destinations opens after 500 ms but not at 250 ms, Europe at once; closing Add Traveler focuses the name field. Not checked: the sheet on a real touch device (`Auto`), and the pending spinner by eye (headless screenshots of open popups come out blank or faded).

Website (2026-11-25, uncommitted in `../website`): `dropdown-menu.mdx` is `menu.mdx` ("Menu", with "dropdown menu" and "context menu" in the description), covering every sample, and the API reference for each tag. The JavaScript page's row, the conventions page's link list and the routing attributes comment follow. The demo export kept only the Menu demos and the pages that show a menu (Card, Sidebar, Showcase, rich text editor), plus a missed Tabbed Navigation rename in the Showcase admin shell; the Dialog, Sheet and Command changes it also produced were reverted until their passes. Checked: `pnpm types:check`, the page and its demos load in `vite dev`. `pnpm examples:export` not run.

### Menubar pass (2026-11-28)

Jerrie's decisions:

- 44: `<sa-menu-trigger>` inside `<sa-menubar>` switches to the menubar trigger look on its own; `variant` and `size` are ignored there.
- 45: `orientation` and `modal` are in, with `loop` and `disabled`.
- 46: focusing the bar from a shortcut is a JavaScript sample (`menubar.api.focus()` on Alt+M), not part of the UI library.

Changes:

- `<sa-menubar>` (`TagHelpers/Menubar/`) renders `<ui-menubar class="sa-menubar">` with `orientation` (`MenubarOrientation`), `loop`, `modal` (`MenubarModal`: `Pointer`, `Modal`, `NonModal`) and `disabled`. It shares a `MenubarContext` with the menus inside it.
- In a menubar, `<sa-menu-trigger>` gets `sa-menubar-trigger` instead of the Button classes, and `<sa-menu-content>` defaults to `align-offset` -4 (shadcn's), and to `side` Right in a vertical bar.
- `<sa-menu-trigger disabled>` writes `disabled` on the `<ui-menu-trigger>`, which a menubar keeps focusable with `aria-disabled`.
- `menubar.css`: the bordered bar (vertical as a column) and the compact trigger, highlighted on hover and while its menu is open; menubar panels are 9rem wide at least. `stellar-admin.js` imports `@ui-sdk/web/menubar`.
- DocsSamples `Pages/Menubar/`: Intro, Checkbox Items, Radio Group, Submenu, Icons, Vertical, Disabled, Modal, Loop, Focus Shortcut. `skills.examples.json` lists Intro and Vertical; `menubar.md` is generated.

Verified: Menu and Menubar tests 32/32; UI 824/847, the 23 failures the same Slider, Command and Field ones as before. `skills check` up to date. On DocsSamples in headless Chromium: the bar is one `role="menubar"`; a press opens Trip, pointing at Bookings switches to it, ArrowRight in an open menu moves to the next menu and Escape returns to its trigger; the vertical bar moves with ArrowDown and opens to the right with ArrowRight; the disabled trigger stays focusable and opens nothing, and nothing opens in the disabled bar; `loop="false"` stops at Car Rental; Modal makes the page inert but the bar still switches menus; Alt+M focuses the bar. Not checked: a screen reader, right-to-left.

Website (2026-11-28, committed as `c2b24a71` in the website checkout): new `menubar.mdx` covering every sample and `<sa-menubar>`'s API reference, listed after Menu in `meta.json`; `menu.mdx` adds `disabled` to `<sa-menu-trigger>`. The demo export kept only the Menubar demos and their three new assets; everything else it regenerated (asset hashes) was restored; the stale `dropdown-menu-*` demos the Menu docs left behind are deleted (Jerrie, decision 47). Checked: `pnpm types:check`, the page, the Menu page and the demos load in `vite dev`, and the exported intro demo upgrades to `role="menubar"`. `pnpm examples:export` not run.

### Command pass (2026-11-28)

Jerrie's decisions:

- 49: `itemselect` is gone; ui-sdk's `action` on `<sa-command>` (`detail.value`, `waitUntil()`) is the only event. It doesn't bubble, so handlers listen on the command.
- 50: an item's `value` no longer defaults to its text; ui-sdk generates one. Set `value` when the handler needs to know which item ran.
- 51: the lookup's Load more stays an item you choose, triggered by ui-sdk's `select` on the item (`hx-trigger="select"`), not ui-sdk's `loadmore`.
- 52: `<sa-command-item shortcut="mod+p">` (and `<sa-command-item-link>`) runs the item; `<sa-command-shortcut />` renders `<ui-command-shortcut>`, which shows the keys for the platform.
- 53: palettes open through `<sa-dialog-trigger for shortcut="mod+k">` instead of hand-written keydown listeners.

Changes:

- `command-events.js` is deleted. `CommandRenderingHelper` drops `data-value` and writes `shortcut`.
- Admin panel: the lookup picker handles `action` in the capture phase and finds the result by its `value` (Load more has none, so it's skipped); results are matched by `value` instead of `data-value`. Load more uses `hx-trigger="select"`. The command palette closes on `action`, and the sidebar's Search button uses `<sa-dialog-trigger>` instead of a raw `ui-dialog-trigger`.
- DocsSamples: Intro, Keyboard Shortcut and Scrollable use real shortcuts (`mod+i`, `mod+p`, `mod+s`, and `mod+shift+f/h/l` in Scrollable); Keyboard Shortcut opens through a `<sa-dialog-trigger shortcut="mod+k">` button; Checked moves the check in an `action` handler; Dialog uses `<sa-dialog-trigger>`. The site's own demo palette (`_NavigationLayout`, `command-palette.js`) was broken since stage 1 (`showModal()` on a `ui-dialog`) and now uses `<sa-dialog-trigger shortcut="mod+k">` and `action`. ComponentPlayground's server search listens for `action`; its booking reference is a plain span, since `<sa-command-shortcut>` now shows only the item's shortcut.
- Skills: the hand-written structure section of `command.md` is rewritten for ui-sdk's behaviour; the rest is regenerated.
- The client `node_modules` had ui-sdk beta.16 installed through pnpm while the lockfile pins beta.13; `npm ci` restored beta.13 before building.

Verified: Command tests 10/10 (7 rewritten, link item and shortcut tests added); UI 833/849, the 16 failures all Slider; IntegrationTests 787/804, the 17 failures Slider, Sheet, Dialog and Alert Dialog (the lookup and command palette tests are updated); UI.IntegrationTests 19/19. Client `build` and `check` pass; `skills check` up to date. In headless Chromium, 18 checks on DocsSamples and AdminPlayground (on a copy of `app.db`): shortcuts show `Ctrl+I` and set `aria-keyshortcuts`, the check mark hides beside them; Ctrl+I runs the item from anywhere on the page; Checked moves the check by click and by Enter after a search; Ctrl+K opens the Keyboard Shortcut palette with focus in the search, Ctrl+S inside it runs Settings and closes it, Enter runs an item and closes it; the site palette opens with Ctrl+K and navigates; the admin palette opens from Ctrl+K and its button, filters and navigates; a lookup result is selected by Enter and by click and closes the sheet; Load more appends results by click and keeps the sheet open; in a multi lookup Enter toggles the check and keeps the sheet open. Not checked: ComponentPlayground's server search, a screen reader. On the DocsSamples Command page the site palette and the sample both bind Ctrl+K (the sample wins), and Intro and Scrollable share their Account shortcuts; the website shows each demo on its own page.

### Command additions (2026-11-28)

Jerrie's decisions:

- 54: pages: `<sa-command-page value>` renders `ui-command-page`, `page` on `<sa-command-item>` and `<sa-command-item-link>` opens one, and `default-pages` (comma-separated) on `<sa-command>`.
- 63: the `page` attribute's property is `CommandPage` on both items, since the link's anchor base already has `Page` (`asp-page`).
- 64: `loop` follows ui-sdk's default of `true`; only `loop="false"` is written. Before, the docs said `false` and `loop="false"` did nothing.
- 65: matched text is semibold and underlined, like ui-sdk's site.
- 55: `CommandFilter` takes ui-sdk's values: `Fuzzy` (default, was `Client`), `Contains`, `StartsWith`, `None`.
- 56: `default-value` and `default-query` on `<sa-command>`, since server markup only sets starting state; `value` and `query` stay script properties.
- 57: `auto-highlight` (`bool?`, ui-sdk's default is on; only `false` is written).
- 58–62: `pending-announcement` on `<sa-command>`; `label` on both item tag helpers; `<sa-command-item-text>`, `<sa-command-item-icon mirror>` and `<sa-command-status>` render their ui-sdk parts.

CSS: matched text is semibold and underlined with no background; a mirrored icon flips with `scale: -1 1` under `:dir(rtl)`; an empty status is hidden; inactive pages are hidden like other `[hidden]` parts.

Verified: Command tests 21/21; UI 844/860, the 16 failures all Slider; solution build and client `check` pass; `skills check` up to date. In headless Chromium, 18 checks on raw ui-sdk markup with our classes on the DocsSamples Command page: only the first page shows; an item's `page` opens its page and Backspace goes back, with `pageschange`; the first item is highlighted by default and `auto-highlight="false"` highlights nothing; `label` is searched; `startsWith` filters; `default-pages`, `default-value` and `default-query` apply at load; matches are marked; the mirrored icon flips only in RTL; the status hides while empty and has `role="status"`. DocsSamples (2026-11-30): Pages (with a mirrored Go back icon and `api.pop()`), Open on a Page (`default-pages`, `default-value`), Starts With Filter, Highlight Matches, Search Label, Starting State (`default-query`, `default-value`), Keyboard Navigation (`auto-highlight="false"`, `loop="false"`), Async Results (`CommandFilter.None` and `<sa-command-status>` with a timer standing in for the server; "error" shows the failure and keeps the last results) and Pending Actions (`waitUntil()`, `pending-announcement`, a spinner shown with `in-data-pending:`). Items without an icon now line up with icon items' text when the list has `data-has-icons`. Server-side search stays in ComponentPlayground, since DocsSamples exports static pages. Checked in headless Chromium: 30 checks across the nine samples, passing on two runs, plus screenshots.

CSS (2026-11-30): a list with items outside a group pads itself like a group (ui-sdk pads its list), so the first item no longer touches the search field; the check mark's space is kept only in lists with a checked item, so trailing content such as a pending spinner sits at the item's end.

Website (2026-11-30, committed as `28de85e4` in the website checkout): `command.mdx` is rewritten for ui-sdk: `action` instead of `itemselect`, item shortcuts, `<sa-dialog-trigger shortcut>`, pages, filter modes, highlighted matches, `label`, starting state, keyboard navigation, loading results with `<sa-command-status>`, server-side search (code only) and pending actions, plus the API reference for every tag. The JavaScript page's Command row follows. The demo export kept only the Command demos and snippets and the three new shared assets they reference; the other pages' regenerated demos and includes (Dialog, Alert Dialog, Sheet, Sidebar, Attachment) were reverted until their passes. Checked: `pnpm types:check`, the page and its 14 demos load in `vite dev`, and the exported Pages demo shows only its first page. `pnpm examples:export` not run.

### Slider pass (2026-11-30)

Jerrie: as close to ui-sdk's Slider as possible, breaking changes allowed. Decisions:

- A range's `value` is written as ui-sdk's `20/80` instead of `20,80`. The attribute stays `value`, as on every other `sa-*` input.
- `min-distance` is replaced by ui-sdk's `min-steps-between-thumbs` (in steps). New: ui-sdk's `large-step`, and `locale` (default: the current culture), which also formats generated mark labels.
- `value-format` and `slider.js` are dropped (also `SliderEditor.ValueFormat`). ui-sdk's `format` is a JavaScript property only, so a page sets `slider.format` itself; the Value sample shows it. Mark labels are plain numbers in the locale.
- `<sa-slider-value>` renders ui-sdk's `ui-slider-value` and must sit inside `<sa-slider>`; `for` and `index` are gone. Any other content of `<sa-slider>` renders above the control, as in ui-sdk's Field example; marks still go into the control beside the track.
- `thumb-alignment` and `SliderThumbAlignment` are removed: thumbs are centred on their value, as ui-sdk places them, and marks are positioned the same way.
- Marks stay (our addition), rendered by the server, without the live in-range `data-state`.
- Unchanged: `readonly` (renders `read-only`), `thumb-labels`, the range value provider.

Admin panel: the slider editor's label and value move inside `<sa-slider>` when `ShowValue` is on. AdminPlayground's gallery and the docs screenshot scenario drop `ValueFormat`. DocsSamples: Thumb Alignment is removed; Value labels each thumb through `aria-labelledby` and sets `format` in a script; Custom Marks names its slider with `label` instead of the value sentence. A label whose `for` points at the slider doesn't name its thumb (checked in Chromium's accessibility tree), so samples that put `<sa-field-label>` inside use `aria-labelledby`, as the admin editor does.

Verified: UI tests 860/860; IntegrationTests 794/803, the 9 failures the known Sheet, Dialog and Alert Dialog ones (InputEditor 17/17, SliderEditor 9/9). Client `build` and `check` pass; `skills check` up to date (generated Slider reference, and the editors and conventions references edited). In headless Chromium on DocsSamples, 13 checks: all 18 sliders upgrade; Value shows `$200 – $800` and `15 km` above the track, and ArrowRight makes it `16 km`; the field label names the distance thumb; range thumbs sit at 20% and 80%; `min-steps-between-thumbs` stops the first thumb at 70 of 80; a mark's tick lines up with the thumb centre; generated end labels read `0` and `1,000`; vertical sliders move with ArrowUp; read-only ignores keys; disabled has `data-disabled`; a range posts `200/800`; plus screenshots. Not checked: the admin panel editor in a browser, a screen reader, right-to-left marks (positioned with `left`).

Website (2026-12-01, committed as `c437644c` in the website checkout): `slider.mdx` is updated for ui-sdk: slash-separated range values, `min-steps-between-thumbs`, `large-step`, `locale`, `<sa-slider-value>` inside the slider with `aria-labelledby` on a composed field, the `format` property in place of `value-format`, the Thumb alignment section removed, and the accessibility section and API reference updated. The JavaScript page's Slider row follows. The demo export kept only the Slider demos and snippets, the two showcase pages that contain a slider (Masonry, Theme Showcase) and the two new shared assets they reference; the other regenerated demos and includes were reverted until their passes. Checked: `pnpm types:check`, the page and its 12 demos load in `vite dev`, each demo's sliders upgrade, and the Value demo shows `$200 – $800` and `15 km`. The Steps sample now uses `step="5"`, `large-step="20"` and unlabelled marks at every step; in the exported demo, 21 ticks render, an arrow key moves 40 to 45, and Page Up and Page Down move by 20. `pnpm examples:export` not run. Considered and dropped (2026-12-01): content inside thumbs and server-written `<sa-slider-value>` text.

### Dialog pass (2026-12-01)

Jerrie: keep the async helpers, move the image lightbox to ui-sdk, keep the submit action. Changes:

- The image lightbox renders `ui-dialog` (with `close-on-outside-press`, a `ui-dialog-backdrop` and a `ui-dialog-close` around its close button) in its template, and `image.js` opens it with `api.open()`, labelled by the image's `aria-label`. That was the last native `<dialog>`: `sel-dialog.js` is removed, and so are the native rules in `dialog.css`, the toaster's `dialog:modal` and `toggle`/`close` handling, and the admin panel's `dialog:modal` selector.
- `stellarAdmin.dialog()` takes only ui-sdk dialogs; the `clearReturnValueOnOpen` option went with the native path.
- The skills JavaScript reference's Dialog row and its `dialog()` and `alertDialog()` sections describe the ui-sdk dialogs. Its other rows (such as Slider's `sel-slider`) are still out of date, for the final sweep.
- Five integration tests follow the ui-sdk markup (title and description elements, the trigger wrapping the view page's delete button).
- `skills generate` also refreshed the Slider reference for the Steps sample change in `cbeb803`.
- Closing a dialog or alert dialog shrank it for a moment (Jerrie): its grid and gaps were set only on `[data-open]`, which ui-sdk removes as soon as it starts closing. The layout now applies on `:not([hidden])` (as Sheet's does), and the content fades and scales out as well as in, with transitions on `[data-starting-style]` and `[data-closed]` instead of the open keyframes. The backdrop fades on `[data-closed]` rather than `[data-ending-style]`, because ui-sdk drops that from the backdrop once its own fade ends while a slower sheet is still sliding out, which made it flash back. Sampled frame by frame in headless Chromium: Dialog, Alert Dialog and Sheet keep their layout to the end of the close, and the sheet's backdrop stays faded.
- `dialog.js` reworked (Jerrie, after a review of the wrappers): `showAsync()` awaits `api.open()` directly instead of keeping its own resolver, so a close that's canceled in `openchange` no longer resolves it early; `confirm()` and `cancel()` only call `api.close()`. The `openchange` listener that reads the form is added per `showAsync()` and removed when it settles, instead of piling up on every `dialog()` call (the admin index's delete calls `alertDialog()` each time). The result has ui-sdk's `reason` too (`close-press`, `escape-key`, `outside-press`, `imperative`), documented in the skills JavaScript reference. Left for later: an alert dialog Close part `action` that keeps the delete dialog open and pending while the request runs.

Verified: UI tests 860/860; IntegrationTests 800/803, the 3 failures the known Sheet ones. Client `build`, `check` and `fmt:check` pass; `skills check` up to date. In headless Chromium on DocsSamples, 9 checks: the Js/Dialog samples resolve `showAsync()` confirmed with the form's data on a submit, not confirmed on Cancel and Esc, keep the dialog open on an invalid field, and `confirm()`, `cancel()` and confirm with data resolve; the Js/AlertDialog samples resolve `confirmAsync()` true on the action and false on Cancel and Esc, and manually; the lightbox opens on a click, modal, labelled with the image's alt text, focus on Close, and closes with Esc, Close and an outside press, leaving no scroll lock behind (screenshot checked). In AdminPlayground on a copy of `app.db`: the index row delete keeps the row on Cancel and Esc and deletes it on confirm (htmx through `confirmAsync()`); the view page's delete opens from its trigger, Cancel closes it, and Delete posts and redirects to the index. Not checked: a screen reader, toasts over an open lightbox. After the `dialog.js` rework (2026-12-01): client `build`, `check` and `fmt:check` pass; the same checks plus `reason` (`close-press` on a submit, `escape-key` on Esc, `imperative` from `confirm()`), a close canceled in `openchange` that leaves the dialog open and `showAsync()` pending, and no `openchange` listeners left on the element after six `dialog()` calls; 10/10 pass. AdminPlayground not rechecked.

Website (2026-12-01, uncommitted in `../website`): `dialog.mdx` and `alert-dialog.mdx` describe ui-sdk's dialogs (triggers with `for` and `shortcut`, close parts and their `value`, `close-on-outside-press` and `dismissible`, `open`, `api.open()` and `api.close()`, `openchange` with its reasons and `openchangecomplete`, accessibility, and the API reference); the alert dialog page also covers buttons without a form and posting a form with `type="submit"` on the action. `js-dialog.mdx` and `js-alert-dialog.mdx` drop the native `<dialog>` and `clearReturnValueOnOpen`, and the result has `reason`. The JavaScript page's Dialog row, and its invoker commands section (now on Collapsible), no longer mention native dialogs. Demos regenerated with `docs generate demos` (every demo's asset hashes, and the Dialog, Alert Dialog, Sheet, Attachment and Sidebar snippets). Checked in headless Chromium: focus opens on Cancel, Esc closes with no return value, the action closes with `confirm` without a form, and `dismissible="false"` keeps an alert dialog open on Esc. `pnpm types:check` passes. Not done: `sheet.mdx` (Sheet pass), `pnpm examples:export` (final sweep).

### Dialog restructure (done 2026-12-01)

Jerrie: a trigger inside the dialog must work without `for`, as in ui-sdk. Today `<sa-dialog>` renders the `ui-dialog-content` with the `ui-dialog` root and backdrop around it (`DialogInternals.RenderRoot`/`Wrap`), so anything inside it, a trigger too, lands in the hidden content. Decisions:

- New content parts, matching ui-sdk's composition: `<sa-dialog>` renders only the `ui-dialog` root (`id`, `close-on-outside-press`, `dismissible`); `<sa-dialog-trigger>` goes inside it without `for`, and `for` stays for triggers elsewhere; `<sa-dialog-content>` renders `ui-dialog-content` and takes `class` and the other attributes. The same for Alert Dialog: `<sa-alert-dialog>` (`id`, `dismissible`), `<sa-alert-dialog-trigger>`, `<sa-alert-dialog-content>`, which takes `size` (rendered as `data-size` on the content). Header, title, description, footer, media, close, cancel and action parts don't change.
- No backdrop element: style the content's `::backdrop` instead (`background: var(--sa-color-scrim)`, an opacity transition, and `opacity: 0` on the content's `[data-starting-style]` and `[data-closed]`). Checked in headless Chromium against the backdrop element (DocsSamples, 2026-12-01): ui-sdk opens the content as a manual popover in the top layer, so it has a `::backdrop`; the open dialog and alert dialog look the same, the fade in and out follows the content frame by frame, nested dialogs dim the same way (one scrim per level) and Esc closes only the inner one, and the scrim covers the scrollbar gutter. Not checked: other browsers.
- The Command dialog (`CommandDialogTagHelper`) and the image lightbox (`ImageRendering`, `image.js`) move to `::backdrop` too.
- Only Dialog and Alert Dialog now. Sheet keeps its structure and `.sa-dialog-overlay` until the Sheet pass, where it gets `<sa-sheet-content>` with `side` and `show-close-button` moved onto it.
- Callers to update: the samples (15 files with `<sa-dialog>`, 11 with `<sa-alert-dialog>`, including Attachment, Sidebar, Command and the showcases), the admin panel's `_IndexDeleteDialog`, `_FormDeleteDialog` and `_ViewPage` delete, the integration tests, the skills references, and the website docs drafted on 2026-12-01 (uncommitted in `../website`; redo `dialog.mdx`, `alert-dialog.mdx` and their regenerated snippets for the new structure). `class` on `<sa-dialog>` today moves to `<sa-dialog-content>` (such as the Sidebar in dialog sample's width).

Done as decided. `DialogInternals.RenderDialogRoot`/`RenderContent` serve Dialog and Alert Dialog; `RenderRoot`/`Wrap` stay for Sheet only. New public types: `DialogContentTagHelper`, `AlertDialogContentTagHelper` (`Size` moved off `AlertDialogTagHelper`). The scrim is `:is(.sa-dialog-content, .sa-alert-dialog-content)::backdrop` in `dialog.css`, which also covers the command dialog and the lightbox (both `.sa-dialog-content`). The Dialog and Alert Dialog samples with a trigger next to the dialog now nest it inside without `for` (Intro, Dismissing, Return Value, Scrollable, Sticky Footer; Destructive, Intro, Media, Size, Small Media); the others (JS events, return form value, Attachment, showcases, Sidebar) keep `for`. A dialog keeps its `id` only when something needs it (a `for` trigger, or script such as Return Value's `getElementById`); the ten samples above dropped theirs, except Return Value (Jerrie, 2026-12-01). Skills: `SKILL.md` rule 4, `conventions.md` §7 and `javascript.md`'s Invoker Commands section no longer teach `command="show-modal"`; `customization.md`'s edit-page delete uses the trigger. Website: `dialog.mdx` and `alert-dialog.mdx` redone (usage with the trigger inside, `for` for elsewhere, new content part sections, `size` on the content), demos regenerated, uncommitted.

Verified: UI tests 866/866 (5 new tests for the roots and content parts); IntegrationTests 800/803, the 3 failures the known Sheet ones. Client `build`, `check`, `fmt:check` pass; `skills check` up to date; website `pnpm types:check` passes. In headless Chromium on DocsSamples, 15/15: the `dialog()`/`alertDialog()` checks from the Dialog pass; the lightbox opens, is labelled, closes by Esc, its button and an outside press, with a `::backdrop` scrim and no backdrop element; the Dialog intro opens from its inner trigger, the scrim reaches full opacity, Esc returns focus to the trigger; the three Dismissing triggers sit in one row, light dismiss closes on an outside press and the default doesn't; the small alert dialog has `data-size="sm"`, `role=alertdialog`, the scrim, ignores outside presses and closes on Esc; the Sidebar-in-dialog class lands on the content; Ctrl+K opens the command dialog with the scrim. AdminPlayground (copy of `app.db`), 4/4: index delete Cancel, Esc and confirm via htmx; view page trigger, Cancel and Delete post. Not checked: other browsers, a screen reader.

Committed in `df0062c`. New samples (Jerrie, 2026-12-01; `e335243`): Dialog `_TriggerOutside`, `_Size` (`class="sm:max-w-2xl"` on the content) and `_KeyboardShortcut` (`shortcut="mod+k"` on a trigger inside the dialog); Alert Dialog `_TriggerOutside`, `_Dismissible` (`dismissible="false"`) and `_ReturnValue` (two actions with `value="discard"` and `value="save"`). Both website pages show them; the skills examples add the two trigger-outside samples and the alert dialog return value. Checked in headless Chromium on DocsSamples, 6/6: the `for` triggers open their dialogs, Ctrl+K opens the shortcut dialog, the wide dialog is over 600 px at 1280 px, Esc leaves the non-dismissible alert dialog open, and `openchange` reports `discard`, `save`, `cancel` and no value for Esc. ui-sdk replaces the cancel and action buttons' `data-slot` with `alert-dialog-close` once it runs, so select them by `value`. The DocsSamples sidebar's demo search also uses Ctrl+K; on the website each demo is in its own iframe.

Alert Dialog close part (Jerrie, 2026-12-01): `<sa-alert-dialog-cancel>` and `<sa-alert-dialog-action>` are replaced by `<sa-alert-dialog-close>`, which wraps a button like `<sa-dialog-close>` and ui-sdk's `ui-alert-dialog-close`. `value="confirm"` goes on the confirming close part; the cancel part has no value, which `confirmAsync()` treats as not confirmed. A submit button that posts a form sits outside any close part (the admin panel's `_FormDeleteDialog`). The samples and `_IndexDeleteDialog` dropped their `<form method="dialog">` wrappers, which the close parts made redundant. No CSS change: the buttons in the close parts still fill the footer in the small size and on narrow screens. Website: the Alert Dialog page's composition, examples and API reference, and `js-alert-dialog.mdx`. Verified: UI tests 868/868 (2 new); IntegrationTests 800/803 (the known Sheet three); client `build` and `check`; DocsSamples 15/15 and 6/6 in headless Chromium (button widths checked at 1280 and 400 px); AdminPlayground 4/4 on a copy of `app.db`.

`dialog()` dropped (Jerrie, 2026-12-02): ui-sdk's `api.open()` already resolves with `{ reason, returnValue }` when the dialog closes, the content stays on the page after it closes so the form can be read once it resolves, and `api.close({ returnValue })` takes any value, including an object. So `wrappers/dialog.js` and `window.stellarAdmin.dialog()` are removed, with the Js/Dialog samples and the website's `js-dialog` page. `alert-dialog.js` calls `api.open()` and `api.close()` itself; `confirmAsync()` now resolves true only for `returnValue === "confirm"` (before, any value other than empty or `"cancel"`, so a Discard close part counted as confirmed), matching the docs and ui-sdk's `createConfirm()`, and `confirm()` no longer takes data. The skills JavaScript reference documents driving a dialog with `api.open()` and reading its form. Website: the Dialog page's two `dialog()` tips (one now points at `api.open()` for reading the form), the Sheet page's tip, the Alert Dialog and `js-alert-dialog` pages, and the JavaScript page's `window.stellarAdmin` section. Verified: client `build` and `check`; `skills check` up to date; demos regenerated, no `js-dialog` output left; website `pnpm types:check`. In headless Chromium on DocsSamples: the rewritten Js/Dialog samples (before their removal) 7/7, including the form read after `api.open()` resolves and an object `returnValue`; `window.stellarAdmin` has only `alertDialog` and `toast`; `alertDialog()` throws on a non-alert dialog; Discard resolves `confirmAsync()` false; the remaining dialog, alert dialog, lightbox, Command and Sidebar checks 9/9.

### Sheet pass (2026-12-02)

Sheet follows the Dialog restructure. Sheet stays on `ui-dialog`, not ui-sdk's Drawer: Drawer's dragging and snap points aren't wanted, and Dialog already sets `--dialog-stack` and `data-nested-open`, which the admin panel's stack uses (Jerrie asked, 2026-12-02).

- `<sa-sheet>` renders only the `ui-dialog` root (`id`, `close-on-outside-press`, `dismissible`). New public `SheetContentTagHelper` (`<sa-sheet-content>`) renders `ui-dialog-content` with `side` (as `data-side`), `show-close-button` and `class`; `Side`, `ShowCloseButton` and the `IconOptions` constructor moved off `SheetTagHelper`. `<sa-sheet-trigger>` works inside the sheet without `for`.
- No backdrop element: the scrim is the content's `::backdrop`, in `dialog.css` with the dialog's. `DialogInternals.RenderRoot`/`Wrap` and `.sa-dialog-overlay` are removed.
- Admin panel stack: a popover's `::backdrop` doesn't take the pointer, so a press over a covered level's visible edge lands on that level. Its `::after` overlay now takes the pointer (`pointer-events: auto`, `cursor: pointer`), which also keeps the covered level's fields out of reach, and the stack closes the levels above the covered level on `pointerdown` (ui-sdk cancels the press, so no click follows). `data-pointing` is gone; nested levels' `::backdrop` is transparent. `_RemoteSheet` and `_ConfigurationProblems` use `<sa-sheet-content>`.
- Samples: Intro, Sides, Dismissing and No Close Button nest the trigger without `for` and drop their ids; Return Form Values, JS API, JS Events and the gallery keep `for`/`id`. Sides uses `h-[50vh]` on the content.
- The three failing integration tests now look for `ui-dialog#admin-sheet > ui-dialog-content.sa-sheet-stack-level` and `ui-dialog-title.sa-sheet-title`. Four new UI tests for the root and content.
- Skills: the Sheet structure region (it still taught `commandfor`), `conventions.md` §7 and `SKILL.md` rule 4 (a sheet trigger no longer always needs `for`); references regenerated.

Verified: UI tests 872/872; IntegrationTests 803/803; solution build; client `build` and `check`; panel JS formatted (`client.css` already failed `oxfmt --check` at HEAD); `skills check` up to date. In headless Chromium on DocsSamples, 9/9: the Intro sheet opens from its inner trigger at the right edge with the `::backdrop` scrim and no backdrop element, Esc returns focus to the trigger, the corner button closes it; the four sides sit against their edges (top and bottom 50vh) with the triggers in one row; light dismiss closes on an outside press, the default doesn't, and `dismissible="false"` ignores Esc; no close button; Return Form Values reports the form and Cancelled; `api.open()` resolves `close-press` with `done`; `openchange` and `openchangecomplete`; the gallery sheet opens. AdminPlayground on a copy of `app.db`, 9/9: three levels (create airport, its hub's New, the hub's lookup) with `--dialog-stack` 2/1/0 and only the bottom level's scrim; Esc closes only the top level and removes it; hovering a covered level's edge marks it and shows the pointer, and a real press there closes the levels above it; every point over a covered edge hits the covered level's overlay; creating an airport in the sheet selects it in the lookup and removes the levels; a failed load shows the error and Retry repeats the request; the configuration problems sheet opens 544 px wide at the right edge, labelled by its title; a single lookup selects a result and closes; a multi lookup stays open while toggling and Done closes it. Website `sheet.mdx` rewritten (composition, sides, dismissing, close button, reading the form, `api.open()`, events, accessibility, API reference with `<sa-sheet-content>`); only the Sheet demos and snippets kept from `docs generate demos`, with the two new stylesheets they reference; the exported intro and sides demos open at their edges; `pnpm types:check` passes. Uncommitted in `../website`.

Not fixed, found at HEAD too: closing the top level moves focus to the first field of the level below, not to the button that opened it, although the level's `finalFocus` names that button. Cause not found. Headless Chromium stalls animation frames after CDP input here, so the checks ran with reduced motion or transitions off and clicked buttons from script. Not checked: a screen reader, other browsers, phones. `.sa-sheet-stack-level`'s transitions don't follow `prefers-reduced-motion` (unchanged).

Fixed 2026-12-02: without a transition, ui-sdk ignores `finalFocus` and returns focus to the element focused before the level opened. A scripted click doesn't focus the opener, so focus went to the level below or to the next button on the page. Each level now focuses its opener before it opens. `.sa-sheet-stack-level` and its overlay drop their transitions under `prefers-reduced-motion`. Verified in headless Chromium on AdminPlayground (copy of `app.db`), with scripted clicks, transitions off and on: one level closed by Esc, Done, toggle + Esc and toggle + Done returns focus to the opener (8/8); with two levels, Esc on the create level returns focus to New and Esc on the picker to the opener (2/2 each way); with reduced motion emulated, the levels have no transition and Esc on level 2 returns focus to New. Panel JS formatted. Not checked: a real keyboard or mouse, other browsers.

### Delete dialog pass (2026-12-02)

The index page's delete dialog stays open while the delete runs, on ui-sdk's Close part `action`.

- StellarAdmin.UI: `action` on `<sa-alert-dialog-close>` (`AlertDialogCloseTagHelper.Action`, renders the boolean `action`) and `pending-announcement` on `<sa-alert-dialog>` (`AlertDialogTagHelper.PendingAnnouncement`). `alert-dialog.css` shows a spinner before the label of a close part's button with `data-pending`. ui-sdk puts `data-pending` and `aria-busy` on the button, not on the close part as its Data Attributes section says.
- Admin panel: the grid's and the cards' delete forms keep their htmx request, with `hx-confirm` set to the delete message, which is also the browser's fallback text. `stellar-admin-panel.js` handles `htmx:confirm` for `[data-resource-delete]`: it drops the first request and opens the dialog. The dialog's Delete runs `action`, which submits the form again; that request goes through and the dialog waits on it. A failure doesn't swap the grid: the dialog shows the messages from the returned index's validation summary, or the controller's own "This record couldn't be deleted. Try again." for an HTTP error or a failed request, and Delete tries again. The view page's delete is unchanged (a plain post). The inline `confirmResourceDelete()` script is gone; `alertDialog()` stays for apps.
- New public label `ResourceDeleteLabelOptions.PendingAnnouncement` (with `ResourceDeleteLabelsBuilder.PendingAnnouncement`), default `Deleting {SingularLabel}`, and `ResourceIndexDeleteDialogViewModel.PendingAnnouncement`. No per-resource override in `AllowDelete()`.
- Docs: website `alert-dialog.mdx` (a section with a code example, the two attributes in the API reference), `delete.mdx` (the dialog stays open and shows the error), `global-labels.mdx`; skills `javascript.md` (a section), `customization.md` (the label); references regenerated. No DocsSamples demo for `action`.

Verified: UI tests 875/875 (3 new); IntegrationTests 805/805 (2 new cases); solution build; client `build` and `check`; panel JS formatted; `skills check` up to date; website `pnpm types:check` passes. AdminPlayground on a copy of `app.db`, headless Chromium with the delete request held or faked in the page's `fetch`, 8/8: the markup has the announcement and `action`; a row's delete opens the dialog without sending, and Cancel and Esc keep the row; Delete keeps the dialog open with the button pending (spinner, `aria-busy`), Esc and Cancel don't close it, and it closes and the row goes once the request finishes; a failed delete keeps the dialog open with the server's message and the grid unchanged, and a retry deletes; an HTTP 500 shows the generic message, which is cleared when the dialog opens again; after a delete, focus lands on a View link in the grid; a card's delete in the cards layout opens the dialog and deletes. Screenshots of the pending and error states checked. Not checked: a screen reader (the announcement), other browsers, a real slow server.

### Admin panel sheets pass (2026-12-02)

- The multi-select lookup picker's Done button is wrapped in `<sa-sheet-close>`, so ui-sdk closes the sheet (reason `close-press`); the picker's click handler for Done is removed, and Ctrl+Enter (⌘↵) clicks Done instead of calling `closeSheet()`.
- Kept: `closeSheet()` (`api.close()`) where no close part is pressed: selecting a result in a single-select picker (a Command `action`) and `admin-lookup-created`, which the server's response inserts after a create. Kept: the `openchange` listeners in `AdminRemoteSheet` (cancel requests, clear hover) and the multi-select picker (send one change when the sheet closes), since they react to every way of closing, including Esc and an outside press. Kept: `AdminRemoteSheet` itself, our stack of server-loaded levels.
- `MultiLookupSheetEditorTests` asserts that Done is inside `ui-dialog-close`.

Verified: lookup integration tests 107/107; client `build`; panel JS formatted. AdminPlayground on a copy of `app.db`, headless Chromium on the Multi lookup edit page, 5/5: Done is inside a `ui-dialog-close` with `display: contents`, as wide as New; toggling an item then Done closes the sheet and removes the level; Ctrl+Enter closes it; Esc closes it; New opens a create level on top, its Cancel closes only that level, and Done then closes the picker. Focus returns to the opener after Esc, Done, toggle + Esc and toggle + Done. With transitions disabled in the page, focus sometimes lands on `body` after Esc as well as Done, so that's the existing sheet focus issue, not this change. Not checked: a screen reader, reduced motion in a real browser.

### Toaster pass (2026-12-02)

`<sa-toaster>` renders ui-sdk's Toast; `sel-toaster.js` is removed.

- `<sa-toaster>` renders `ui-toast-region` (class `sa-toast-viewport`, `side`, `align`, `max-visible`, `data-duration`) with a `<template>` holding a `ui-toast` with the type icons (`data-show`), `ui-toast-title`, `ui-toast-description`, a `ui-toast-action` link and a `ui-toast-close` button. The toasts queued for the page stay a `<script type="application/json">` inside the region. The C# API is unchanged: `duration`, `limit` and `position` map to the toaster's duration, `max-visible`, and `side` and `align`. Left and right become `start` and `end`, so they swap on a right-to-left page (noted on `ToasterPosition`).
- `wrappers/toast.js`: `window.stellarAdmin.toast` is ui-sdk's toaster, made with `createToaster()` and the first region's `data-duration`, set as that region's `toaster`, with `fromResponse()` added. A `renderToast` sets the action link's `href`. It shows the toasts in the page's JSON, and maps the server's duration 0 to `Infinity`. The JavaScript API is now ui-sdk's: `toast(title, options)` instead of `add(options)`, `dismiss(id?)` instead of `close(id)`, typed shortcuts take an options object instead of a description string, `loading()` is new, `promise()` returns the toast's id, and `Infinity` keeps a toast open instead of `0`. Without a `<sa-toaster>`, toasts are queued and nothing shows; before, every method threw.
- The modal dialog workaround (moving the viewport into the open dialog) is gone: ui-sdk keeps the region usable above a modal dialog.
- `toaster.css` reads ui-sdk's state (`data-front`, `--toast-offset`, `--toast-front-height`, `--toast-swipe-x/-y`, `data-side`/`data-align`); `data-limited` is gone, as ui-sdk doesn't render toasts past `max-visible`. The region's `align` attribute is an old HTML alignment hint that right-aligned the text, so the region sets `text-align: start`.
- Samples (Toast Intro and Types, the Overlays showcase, ComponentPlayground's Toast demo), the skills references (`javascript.md`, the Toaster structure region) and the website's Toast and JavaScript pages use the new API.
- Size: `stellar-admin.js` grew 13.6 KB, to 345,142 B (113,086 B gzipped, +5.1 KB).

Verified: solution build; UI tests 875/875, UI integration tests 19/19, IntegrationTests 805/805; client `build`, `check` and `fmt:check`; `skills generate`, then `skills check` up to date; website `pnpm types:check`. Headless Chromium on DocsSamples: toasts sit bottom right with only their type's icon, the stack peeks and expands on hover (screenshots compared), the close button, F6 to the newest toast, Esc closing it and focus returning to where it was, a 5 s expiry from the region's `data-duration`, `promise()` going from loading to success, three visible at most, and on the Overlays showcase a toast above the open dialog takes the press and closing it leaves the dialog open; the Toast samples and the showcase run through their own buttons and script. ComponentPlayground: a full-page post that redirects shows the server's toast from the page's JSON, and the htmx post, the `fetch` with `fromResponse()` (with its action link's `href`) and a failing `promise()` show theirs. The exported `toast-types` demo works when served statically. Not checked: swiping, a screen reader, other browsers, phones, a right-to-left page, the admin panel's toasts in AdminPlayground.

Website: `docs generate demos` rewrote 605 files and deleted 4 old assets. Only the Toast and Overlays demos and snippets, and the two new assets they reference, are kept; the other 599 files were restored to HEAD (Jerrie, 2026-12-02). The JavaScript API change is approved (Jerrie, 2026-12-02).

Design kept (Jerrie, 2026-12-02): `<sa-toaster>` stays a single tag with no child parts, and the theme decides how toasts look; developers don't supply their own template. Possible later, not started: a `close-label` attribute for the close button's "Close toast", and ui-sdk's cancel button. The website Toast page needed no further change for this.

### Input OTP pass (2026-12-02)

`<sa-input-otp>` renders ui-sdk's OTP Input; `sel-input-otp.js` is removed.

- `<sa-input-otp>` renders `ui-otp-input` (`max-length`, `default-value`, `pattern`, `input-mode`, `disabled`, `read-only`), with `ui-otp-input-group`, `ui-otp-input-slot` (`index` only when set) and `ui-otp-input-separator`, and the input inside `ui-otp-input-control`. ui-sdk takes that input as its own, so it keeps the name, id, bound value, validation attributes, `aria-describedby` and `aria-invalid` the server rendered, and a label's `for` still reaches it. ui-sdk starts from `default-value`, not the input's value, so the code is written to both. The server writes ui-sdk's `data-slot` values and the characters in the slots for the first paint.
- Breaking: `pattern` is ui-sdk's, `digits` (default), `letters`, `alphanumeric`, or a regular expression each character must match, instead of a regular expression for the whole value. `inputmode` has no default of its own: the keyboard follows the pattern. The DocsSamples Pattern sample uses `alphanumeric`. The slots' `data-slot` is now `otp-input-slot`, so the Size sample's `*:data-[slot=…]` variant changed.
- Behaviour change: ui-sdk sets `minlength` and a native `pattern` on the input, so the browser won't submit a partial code. An empty code still submits unless the input is required. This includes the admin panel's one-time code editor.
- Removed: the caret classes (`sa-input-otp-caret`, `-caret-line`) and their `data-caret-*` hand-over, `--root-height`, the inline overlay styles, the slots' `aria-invalid` and `data-index`, and the separator's `role`. `input-otp.css` draws the caret from `data-fake-caret`, the active slot from `data-active`, and the invalid state from the input's `aria-invalid` or `.input-validation-error`; it positions the input for the first paint.
- Size: `stellar-admin.js` grew 8.4 KB, to 353,494 B (115,875 B gzipped, +2.8 KB).

Verified: solution build; UI tests 879/879, UI integration tests 19/19, IntegrationTests 805/805, StellarAdmin.Tests 404/404; client `build`, `check` and `fmt:check`; `skills generate`, then `skills check` up to date (the generated Input OTP reference and the JavaScript reference's row); website `pnpm types:check`. Headless Chromium on DocsSamples: all 15 inputs upgrade with one input each; focus puts the caret in the first slot; typing fills the slots and a letter is ignored; the code completes and Backspace deletes; the Pattern sample takes letters and digits and drops `-`; read-only keeps its code, is focusable and shows no caret; disabled is dimmed with `data-disabled`; labels and descriptions reach the input; invalid samples have danger borders; Size slots are 48px; seeded codes show in the slots. The exported Pattern, Size, Masonry and Theme Showcase demos work when served statically. Not checked: paste, autofill, a screen reader, other browsers, phones, a right-to-left page, the admin panel's editor and ComponentPlayground in a browser.

Website: the Input OTP page (Size, Pattern, Validation, Accessibility and API reference) and the JavaScript page's row. Its layout follows the Dialog and Alert Dialog pages (Jerrie, 2026-12-02): a short intro before the demo, Usage (with its `asp-for`/`name` callout) removed, and a Composition section with the generated form (`maxlength`, `groups`) and the composed tree. The Composition example is renamed Composed, with Custom separator moved below it. `docs generate demos` rewrote 614 files; only the Input OTP demos and snippets, the Masonry and Theme Showcase demos and the three new assets they reference are kept, and the rest were restored to HEAD.

### Collapsible pass (2026-12-02)

`<sa-collapsible>` renders ui-sdk's Collapsible; `sel-collapsible.js` is removed. Markup chosen by Jerrie (2026-12-02): ui-sdk's parts, with the commands dropped.

- Breaking: `<sa-collapsible>` is now the root, holding a new `<sa-collapsible-trigger>` (around one button) and a new `<sa-collapsible-panel>` (the content). The `--toggle`, `--show` and `--hide` commands are gone: ui-sdk's trigger has no `for`, so the trigger must be inside the root. `hidden` on the collapsible is replaced by `open="true"` on the root.
- Root: `ui-collapsible` with `open` and `disabled`. Panel: `ui-collapsible-panel` with `keep-mounted` and `hidden-until-found`. The server writes `hidden` (or `hidden="until-found"`) on a closed panel and ui-sdk's `data-slot`, `data-open`/`data-closed` and `data-disabled` on all three parts, for the first paint.
- Checklist and Timeline: an `<sa-collapsible>` directly in an item is `display: contents`, and its children are laid out as the item's own, so the actions stay in the trailing column and the panel goes under the text.
- Rewritten: the Collapsible, Checklist, Timeline and both Sidebar collapsible samples, and the admin panel's setup checklist (`_SetupStep`, `_SetupChecklist`), which keep their `--setup-step-*` ids on the root. The home page tests check the root's `open` instead of `hidden`.
- Skills: the JavaScript reference's row, and its Invoker Commands section and conventions §7 now use the sidebar's commands as the example. `docs/repos/stellar-admin.md` no longer names `sel-collapsible.js` as the command reference.

Verified: solution build; UI tests 886/886 (7 new for the three parts), UI integration tests 19/19, IntegrationTests 805/805, StellarAdmin.Tests 404/404; client `build`, `check` and `fmt:check`; `skills generate`, then `skills check` up to date; website `pnpm types:check`. Headless Chromium on DocsSamples, 14/14: initial state, `aria-expanded` and `aria-controls`, and a click toggle on every collapsible on the Collapsible, Checklist, Timeline and Sidebar samples; focus returns to the trigger when the Settings panel closes around it; the Settings panel's subgrid lines up under the first row; Checklist and Timeline actions stay trailing with the panel under the text; the nested Europe item opens inside Destinations. The 7 exported demos toggle when served statically. AdminPlayground (copy of `app.db`): the first step still to do starts open, a step opens with its chevron turned and its panel under the text, and Turn off this checklist opens. Not checked: keyboard Enter/Space (ui-sdk's tests cover it), find in page, a screen reader, other browsers.

Website: the Collapsible page (Composition, the Expanded example's `open="true"`, JavaScript API and events, Accessibility, API reference for the three parts), the JavaScript page's row and its invoker commands section (now the sidebar), and the Checklist, Timeline and Sidebar sentences that described the old markup. `docs generate demos` rewrote 623 files; only the 7 demos with a collapsible, their snippets and the two new assets they reference are kept, and the rest were restored to HEAD.

### Carousel pass (2026-12-03)

`<sa-carousel>` renders ui-sdk's Carousel; `sel-carousel.js` is removed. Markup chosen by Jerrie (2026-12-03): one tag helper per `ui-carousel*` element, with all of the root's attributes.

- Breaking: a new `<sa-carousel-viewport>` is the scrolling window, and `<sa-carousel-content>` is now only the row of slides inside it. `<sa-carousel-indicators>` (generated dots) is replaced by `<sa-carousel-indicator-group>` with one `<sa-carousel-indicator>` per slide.
- New: `<sa-carousel-play-toggle>`; `for` on Previous, Next, the indicator group and the play toggle; `page` on the indicator; on the root `align` (new `CarouselAlign` enum), `slides-per-page` (a whole number or `auto`, checked on the server), `default-page`, `loop`, `skip-snaps`, `drag-free`, `drag`, `default-playing` and `interval`. `page`, `playing`, `controller` and `debug` aren't mapped: they're live properties or script-only.
- Previous and Next render our outline icon button with the arrow when empty (an `aria-label` on the tag moves to the button), or wrap your button. An empty indicator renders a dot button named by its `aria-label`; the default page's dot is selected for the first paint. The play toggle always wraps your button.
- CSS: ui-sdk makes the button parts `display: contents`, so the buttons themselves are placed outside the viewport when Previous and Next are direct children of the carousel. The viewport keeps overflow and snapping in CSS for the first paint; the controls are hidden until `ui-carousel` is defined.
- Samples: Intro, Sizes, Indicators, Vertical and the gallery showcase's media card rewritten; new Loop, Align, Pages, Autoplay and Controls samples. Skills: the carousel reference's structure section rewritten and regenerated. `docs/repos/stellar-admin.md` no longer names `sel-carousel.js` as the JavaScript formatting reference.

Verified: solution build; Carousel tests 25/25 (new); UI tests 911/911, UI integration tests 19/19; client `build`, `check` and `fmt:check`; `skills generate`, then `skills check` up to date; website `pnpm types:check`. Headless Chromium on DocsSamples, 15/15: page counts for all nine carousels; Next pages and scrolls; Previous has `aria-disabled` on page 1; the indicators are a tablist and pressing one shows its page; vertical Next and ArrowDown page; Loop's Previous on page 1 goes to the last; Align starts on page 2; Pages shows two indicators; Autoplay plays and its toggle stops it; Controls' outside Next pages with `for`; the buttons sit outside the viewport, centered, and above and below it when vertical. The gallery showcase's carousel on Masonry and Theme Showcase: 3 pages, an indicator shows page 2. The 9 exported demos page when served statically. Screenshots checked by eye. Not checked: dragging with a real mouse or touch, right-to-left, a screen reader, other browsers.

Website: `carousel.mdx` rewritten (intro, Composition, Built on ui-sdk, examples for each option, JavaScript API, Accessibility, API reference for the nine tags), and the JavaScript page's row. `docs generate demos` rewrote 629 files; only the 9 carousel demos, their snippets and the three new assets they reference are kept, and the rest were restored to HEAD.

### Closing checks (2026-12-03)

- Website `2119e283`: `uiSdk:` and a Built on ui-sdk section on the Dialog, Alert Dialog, Sheet, Tabs, Menu, Menubar, Command and Slider pages, which predate them. Sheet links to ui-sdk's Dialog page, since `<sa-sheet>` renders `<ui-dialog>`.
- Full solution suite (`dotnet test --solution StellarAdmin.slnx --configuration Release`): 2347 of 2353 passed at first. The six failures asserted markup from before the rework: five EF Core lookup tests read each result's `data-value`, which `<sa-command-item>` renders as `value`, and the `authz-sign-out` spec's user menu selector matched the name in the menu's content too and opened the menu with `popovertarget`. Fixed in `6dfdb94`; then 2353 of 2353 passed.

## Findings

What each concern turned out like:

- Markup and CSS: mostly a tag swap. The slider was the hard one: ui-sdk positions thumbs with its own inline styles, so the server now writes the same styles for the first paint, and our edge thumb alignment became a CSS `transform`.
- Before the script loads: tabs, command and slider render correctly from the server. Menus don't open without the script; ours did, through native `popover`.
- htmx: items added later are picked up (lookup-sheet results, Load more, the tab list's More menu rebuilt on resize). After Load more the highlight jumped back to the first result; fixed 2026-12-02: the picker highlights the first result Load more added. Checked in headless Chromium on a copy of `app.db`: in the single and the multi lookup, Load more by click and by Enter (after ArrowUp to it) leaves the highlight on the 21st of 32 results, in view.
- Extending theirs: `sel-tab-list` now runs on ui-sdk's Tabs and Menu. It needed the shims listed under Changes.
- Model binding: a range slider posts `"200/800"` as one value; a value provider splits it back per thumb.
- Dialogs: ui-sdk handles scroll lock, focus return, `aria-labelledby`/`aria-describedby`, `role=alertdialog` and form `method=dialog` return values itself. One synthetic Esc logged two cancelled `openchange` events in the events sample; not checked with a real key press.
- Sheet stack: works nested, with three workarounds for ui-sdk behaviour the docs don't mention:
  - A dialog nests in the one it's in (`data-nested-open`, `--dialog-stack`, closing with its parent) only when a trigger opens it; opening by `open` or `api.open()` stacks nothing. Each level opens through a hidden `ui-dialog-trigger` of its own, clicked a microtask after it's added.
  - Setting `open = false` closes without an `openchange` event (only `openchangecomplete`); `api.close()` sends it. The stack and the lookup editors close levels with `api.close()`.
  - `finalFocus` on the web component only takes a selector; an element or function is turned into a string and throws. The opener gets an id if it has none.
- Scroll lock: ui-sdk keeps the scrollbar's gutter (`scrollbar-gutter: stable` on `html`), and nothing in the top layer paints over it, so with classic scrollbars (Windows, Linux) every modal left an empty 15 px strip at the right; a right sheet stopped short of the edge. `dialog.css` now drops the gutter while ui-sdk locks and pads the body instead, as `sel-dialog` did. This also affected the stage 2 dialogs.
- Known limits: ui-sdk runs a button bound with `as-child` on Enter through `select` without clicking it; the admin panel clicks its two submit buttons itself (Menu pass).

### Size

`stellar-admin.js`, minified:

| | Before | After | Growth |
|---|---|---|---|
| Minified | 95,088 B | 334,256 B | 3.5× |
| Gzipped | 27,046 B | 108,924 B | 4.0× |

Stage 2: Dialog and Alert Dialog added 1.4 KB (335,643 B, 109,182 B gzipped); Dialog was already in for the command palette. Sheet added nothing: it uses Dialog.

2026-12-02, after the passes up to Admin panel sheets: 331,535 B (107,941 B gzipped). Bundle growth is accepted (Jerrie, 2026-12-02). The Toaster pass added 13.6 KB: 345,142 B (113,086 B gzipped). The Collapsible pass added 4.0 KB: 357,472 B (117,211 B gzipped).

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

Stage 2, Sheet:

- Tag helpers: `Sheet/` (root on `ui-dialog` through `DialogInternals`, close button in `ui-dialog-close`, title and description on `ui-dialog-*`; new `SheetTriggerTagHelper` and `SheetCloseTagHelper`). `PublicAPI.Unshipped.txt` lists the new members.
- CSS: `sheet.css` (open state, slide in and out with `data-starting-style`/`data-ending-style`), `dialog.css` (the scroll lock gutter), and the stack in the admin panel's `client.css` (covered levels from `data-nested-open` and `--dialog-stack`).
- Admin panel: `stellar-admin-panel.js` (`AdminRemoteSheet` nests levels and drops its own Esc handling and restacking; `closeSheet()` for the lookup picker and created item), `_CreateSheet.cshtml` (Cancel is a `sa-sheet-close`), `_ConfigurationProblems.cshtml` (trigger).
- DocsSamples: all Sheet samples and the gallery's overlays.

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

Stage 2 Sheet, done on 2026-11-22:

- Client build and `tsc` pass; DocsSamples and AdminPlayground build; touched JS and C# formatted.
- `StellarAdmin.UI.Tests`: still 776 of 826.
- `StellarAdmin.IntegrationTests` (first full run in the trial): 769 of 804 pass. The 35 failures assert the old markup of the swapped components from all stages (menus, Command, Slider, Dialog, Alert Dialog, Sheet).
- AdminPlayground on a copy of `app.db`, headless Chromium: all five sheet criteria (multi lookup → New → create → comes back checked and saved on Done, with one `change`; three create levels deep with the stack receding; Esc closes the top level only; a click on level 1's edge closes levels 2 and 3; closing while loading aborts the request and removes the level; a failed load shows Retry, which loads; focus returns to each level's opener), the create sheet's Cancel, choosing a single lookup result, and the configuration problems sheet.
- DocsSamples Sheet page: all four sides, the close button, Esc, outside press per dismiss setting, no close button, form return value and Esc cancel, the JS API (`open` and `api.open()` result), events, and the slide in and out.

Not checked yet:

- Done 2026-12-03: the sidebar user menu, by the `authz-sign-out` scenario spec in Chromium.
- Dark themes and phone widths.
- Dialogs before the script loads (they can't open; not checked for layout shift).
- CSS bundle size.

## Remaining work (ui-sdk is kept)

- Done 2026-12-02: menus that need the script are accepted, and Load more keeps the highlight on the first result it added.
- Migrate the web components listed under Web components still to migrate.
- Done 2026-12-02: ui-sdk (Apache-2.0, `@ui-sdk/core` and `@ui-sdk/web`) is in THIRD-PARTY-NOTICES, with its license text.
- Done for every migrated component (2026-12-03): website docs and consumer skills for the changed markup and events. The components still to migrate need theirs as they are migrated.

## Web components still to migrate

2026-12-02: Jerrie wants all of our own web components migrated to ui-sdk. This list only records what's left. When and how each one is migrated is decided as it comes up, including whether one without a ui-sdk counterpart is rebuilt from `@ui-sdk/core` behaviors. The ui-sdk column is from the component docs that ship with `@ui-sdk/web`, not from checking each one in detail.

StellarAdmin.UI (`src/StellarAdmin.UI/Client/js/web-components/` unless noted):

| Ours | ui-sdk counterpart |
|---|---|
| `sel-image-upload` | File Input, perhaps Image Cropper (partial) |
| `sel-message-scroller` | Scroll Area (partial) |
| `sel-icon-picker` | Combobox or Listbox as a base (partial) |
| `sel-sidebar` | None; Drawer or Collapsible may cover parts |
| `sel-table` | None |
| `sel-collection-editor` | None |
| `sel-questionnaire` | None |
| `sel-rich-text-editor` (`js/rich-text-editor/`, ProseKit) | None |

Admin panel (`src/StellarAdmin/Client/js/stellar-admin-panel.js`), only as far as the ui-sdk components they use affect them: `admin-remote-sheet`, `admin-create-sheet`, `admin-lookup-picker`, `admin-lookup-created`, `admin-lookup-sheet-editor`, `admin-multi-lookup-sheet-editor` and `admin-dependent-field`. ui-sdk has no counterpart for any of them; they tie the panel's sheets, lookups and fields together over ui-sdk's Dialog.
