# JavaScript and interactivity

StellarAdmin leans on the web platform wherever it can, so most components are pure server-rendered HTML and CSS. Where that isn't enough, a single bundled script adds behavior.

## The `stellar-admin.js` bundle

```razor
<script type="module" src="/_content/StellarAdmin.UI/stellar-admin.js" asp-append-version="true"></script>
```

It contains three things:

- the **`<sel-*>` web components** that some tag helpers render,
- the **`interestfor` polyfill**, so hover-triggered tooltips work in browsers that don't implement it natively,
- the **`window.stellarAdmin`** object with the `alertDialog()` helper and the `toast` API.

## Web components

A handful of tag helpers render a custom element around or in place of their markup. You never author these — the tag helper emits them.

| Tag Helper | Element | What the script adds |
|------------|---------|----------------------|
| `<sa-collapsible>` and its parts | ui-sdk's `<ui-collapsible>` | Opening and closing the panel from the button in `<sa-collapsible-trigger>`, with its `aria-expanded` and `aria-controls`; focus back to the trigger when the panel closes around it; opening a `hidden-until-found` panel from find in page. The root raises `openchange` (cancelable) and `openchangecomplete`, with the state in `detail.value`; neither bubbles. Script opens and closes it with its `open` property or `api.toggle()`. |
| `<sa-list-editor>` | `<ui-sa-list-editor>` (ui-sdk primitive) | Adds, removes and reorders rows with composable parts (`ui-sa-list-editor-items`, `-item`, `-handle`, `-remove`, `-add`, `-empty`, `-count`), renumbers the indexed names they post, handles keyboard shortcuts, multi-line paste and pointer dragging with container auto-scroll and screen-reader announcements, checks rows, blocks submit while invalid and drops blank rows on submit. Exposes `value` (`string[]`), `count`, `api` (`getValue()`, `setValue()`, `getCount()`, `add()`, `remove()`, `move()`, `clear()`, `dropBlankRows()`, `validate()`, `focus()`), and cancelable `valuechange` (does not bubble) plus bubbling `change` on structural edits. |
| `<sa-dictionary-editor>` | `<ui-sa-dictionary-editor>` (ui-sdk primitive) | Adds and removes key/value entries with composable parts (`ui-sa-dictionary-editor-head`, `-items`, `-item`, `-remove`, `-add`, `-empty`, `-count`), renumbers `Key`/`Value` names, handles keyboard navigation, pair paste (`key=value`, `key: value`, tab-separated) and key-select deduplication, checks duplicate keys and half-filled rows, blocks submit while invalid and drops blank rows on submit. Exposes `value` (`{ key, value }[]`), `count`, `api` (`getValue()`, `setValue()`, `toObject()`, `getCount()`, `add()`, `remove()`, `clear()`, `dropBlankRows()`, `validate()`, `focus()`), and cancelable `valuechange` (does not bubble) plus bubbling `change` on structural edits. |
| `<sa-dialog>`, `<sa-alert-dialog>`, `<sa-sheet>` | ui-sdk's `<ui-dialog>`, `<ui-alert-dialog>` | Opening from triggers inside the dialog or anywhere on the page (`for`, `shortcut`), the backdrop, focus trapping and return, page scroll lock, Esc and outside-press dismissal, and return values from close parts and `<form method="dialog">`. The root raises `openchange` (with `returnValue` in `detail` when closing) and `openchangecomplete`; its `api.open()` resolves when it closes. |
| `<sa-icon-picker>` | `<ui-sa-icon-picker>` (ui-sdk primitive) | Opens and positions the icon picker popup, lazily loads and sanitizes icons from `icons-url`, searches names and keywords, renders 240-cell batches on scroll, provides RTL-aware 2D grid arrow navigation and click-to-deselect for inline tiles, and syncs the hidden form input. Exposes `value`, `open`, `api` (`getValue()`, `setValue()`, `clear()`, `open()`, `close()`, `toggle()`, `focus()`, `search()`), and cancelable `valuechange` and `openchange` events (neither bubbles). |
| `<sa-image-upload>` | `<ui-sa-image-upload>` (ui-sdk primitive wrapping `<ui-file-input>`) | Picks, drops, or pastes an image and checks its type and size via ui-sdk's `<ui-file-input>`, uploads it straight away with antiforgery token and progress reporting, stages replace/remove/undo until the form saves, blocks form submission while uploading, and opens filled images in the lightbox. Exposes `value`, `uploading`, `api` (`getValue()`, `setValue()`, `getState()`, `isUploading()`, `isChanged()`, `open()`, `upload()`, `remove()`, `cancel()`, `undo()`, `focus()`), and cancelable `valuechange` (does not bubble). |
| `<sa-menu>` and its parts | ui-sdk's `<ui-menu>` | Opening and placing the panel or sheet, triggers outside the menu, context menus, trigger shortcuts, arrow-key focus, Home/End, type-ahead, close-on-select, checkbox and radio items, submenus, shortcut hints. Choosing an item raises `select` on the item and `action` (with the item's `value` in `detail.value`) on the menu; neither bubbles. Pass a promise to `event.detail.waitUntil()` in either listener to keep the item pending, with the menu open, until it settles. The menu raises `openchange` when it opens or closes, and `dismissattempt` when `dismissible="false"` refuses Escape or an outside press. A button bound with `as-child` runs through `select` on Enter or Space without being clicked, so a submit button's form only submits by pointer. |
| `<sa-message-scroller>` and its parts | ui-sdk's `<ui-scroll-area>` | Starting at the bottom and following new messages (`stick-to-end`), letting go when the reader scrolls up and re-sticking at the bottom, showing and hiding the `<sa-message-scroller-button>` (inside the scroller or elsewhere with `for`), making an overflowing viewport keyboard-focusable when it holds nothing focusable, and moving focus to the viewport on keyboard activation. Script can drive it through the root's `api` (`scrollToEnd()`, `scrollToStart()`, `isAtEnd()`, `isAtStart()`, `isSticking()`). |
| `<sa-popover>` and its parts | ui-sdk's `<ui-popover>` | Opening and placing the floating panel (or bottom sheet with `presentation`), collision flipping and shifting, optional `<sa-popover-arrow>`, triggers inside or outside (`for`, `shortcut`), hover opening (`open-on-hover`, `delay`, `close-delay`), modality (`modal`), close parts, focus movement and return, and `dismissible="false"` guards. The root exposes `open` and `api` (`open()`, `close()`, `toggle()`, `setOpen()`, `isOpen()`, `getPayload()`, `focus()`) and raises non-bubbling `openchange` (cancelable), `openchangecomplete`, `payloadchange` and `dismissattempt` events. |
| `<sa-input-otp>` | ui-sdk's `<ui-otp-input>` | Shows the code of its one `<input>` in the slots, with the active slot and a caret; ignores characters the `pattern` doesn't accept; strips separators from a pasted code. The root raises `valuechange` on every change and `valuecommit` when the code fills every slot (the code in `detail.value`); neither bubbles. |
| `<sa-rich-text-editor>` | `<sel-rich-text-editor>` (with ui-sdk `<ui-toolbar>`, `<ui-toggle>`, `<ui-menu>`, `<ui-popover>`) | The editor itself: ProseKit editing surface, toolbar state, the selection bubble, the `/` menu, links, tables and image uploads, writing the HTML to the child textarea. The editing script is in its own lazy-loaded file (`rich-text-editor.js`), which the tag helper loads (see below), while the toolbar, formatting toggles, block-type menu, link popover and tooltips come from `stellar-admin.js`. |
| `<sa-questionnaire>` | `<sel-questionnaire>` | Shortcut keys for the choices; arrow keys that move between a question's answers and wrap at either end; a free-text answer and the choices standing in for each other, keeping only one of the two in the form. |
| `<sa-sidebar-wrapper>` | `<ui-sa-sidebar>` (ui-sdk primitive) | Tracks desktop expanded/collapsed and mobile drawer states independently, syncs triggers (inside or elsewhere via `for`), optionally persists desktop state in a `cookie` read during SSR, and manages mobile drawer dialog ARIA, stacked <kbd>Esc</kbd> / outside-press dismissal, `inert` background and scroll lock. Exposes `open`, `openMobile`, `isMobile`, `api` (`isOpen()`, `setOpen()`, `open()`, `close()`, `isOpenMobile()`, `setOpenMobile()`, `openMobile()`, `closeMobile()`, `isMobile()`, `toggle()`), and cancelable `openchange` and `openmobilechange` events (neither bubbles). |
| `<sa-slider>` | `<sel-slider>` | Pointer and keyboard interaction for the thumbs; keeps the range fill, `aria-valuenow` and hidden form inputs in sync. |
| `<sa-table selection="true">`, `<sa-table row-details="true">`, `<sa-data-grid>` | `<sel-table>` | One element per table, rendered only when selection, row details or (in the grid) edit templates are used, with the behaviors switched on: select-all / indeterminate handling and the `data-state="selected"` row highlight (`data-selection`); expanding and collapsing row details (`data-row-details`); for rows in edit mode (`tr[data-editing]`), locking the column widths and putting the display row back when a `[data-row-cancel]` element is clicked, or removing a new row (`data-editing`). |
| `<sa-toaster>` | ui-sdk's `<ui-toast-region>` | Shows, stacks, times and closes toasts, and announces them to screen readers; stays usable above an open modal dialog. `stellar-admin.js` shows the toasts the server queued for the page in it, and `window.stellarAdmin.toast` adds to it. |

All of these render in the **light DOM** — there is no shadow root, so the server-rendered markup stays visible to CSS, to Tailwind utilities and to your own scripts, and the elements participate in layout like any other.

Where a component can degrade gracefully it does: a `<sa-table selection="true">` table still posts its checked rows without the script.

Large components that few pages use keep their script out of the bundle. The rich text editor is one: `<sa-rich-text-editor>` renders a `<script type="module">` for `rich-text-editor.js` inside its element, so the file loads only on pages with an editor, once however many editors there are, and also when an htmx response swaps an editor in. There is nothing to add to the layout.

Custom elements are upgraded when the script runs, which for a module script is after the document is parsed. If your own code needs to touch one — reading `selectedValues` off a `<sel-table>`, say — wait for it first:

```js
await customElements.whenDefined("sel-table");
```

## Trigger parts

StellarAdmin.UI components don't use Invoker Commands. Sidebars, dialogs, alert dialogs, sheets, popovers, collapsibles, menus, message scrollers, and list/dictionary editors use composable trigger or action parts (place the part inside the component, or set `for="<id>"` when placing it elsewhere; see conventions.md §7).

## Interest invokers

Tooltips use [interest invokers](https://developer.mozilla.org/en-US/docs/Web/API/Popover_API/Using_interest_invokers): an `interestfor` attribute on the trigger shows the target tooltip on hover, focus and long-press. The `interestfor` polyfill **is** bundled, so this works regardless of native support. Browsers with native support honour `interestfor` only on buttons and links, so the bundle also handles it on other elements, such as inputs, selects and toggles; a control inside a label (a toggle's checkbox) takes its hover from the label, and the tooltip lines up with the label.

## Driving a dialog from JavaScript

`<sa-dialog>` renders ui-sdk's `<ui-dialog>`, which carries the `id`. Set its `open` property to open or close it. To open it and wait until it closes, call `api.open()`: it resolves with `{ reason, returnValue }`, and never rejects. `returnValue` is the `value` of the close part or `<form method="dialog">` submit button that closed it, and is missing when it closed another way, such as with `Esc`. `reason` is `"close-press"`, `"escape-key"`, `"outside-press"` or `"imperative"`, among others.

The dialog's content stays on the page when it closes, so read its form once `api.open()` resolves:

```js
const dialog = document.getElementById("booking-dialog");
const { returnValue } = await dialog.api.open();
if (returnValue === "confirm") {
    const data = Object.fromEntries(new FormData(dialog.querySelector("form")));
}
```

To close it from code, call `dialog.api.close({ returnValue })`; `returnValue` can be any value, such as an object, and is what `api.open()` resolves with.

## `window.stellarAdmin.alertDialog(selector)`

A confirmation-focused wrapper over ui-sdk's `api.open()`, for `<sa-alert-dialog>`. `selector` is a CSS selector or the element itself (`string | HTMLElement`). Because an alert dialog exists to await a yes/no, it resolves to a plain boolean. Throws if the element can't be found or isn't an alert dialog.

```js
const alertDialog = window.stellarAdmin.alertDialog("#delete-confirm");
if (await alertDialog.confirmAsync()) {
    // perform the confirmed action
}
```

| Method | Description |
|--------|-------------|
| `confirmAsync(): Promise<boolean>` | Opens as a modal; resolves `true` when the close part with `value="confirm"` closes it, `false` on any other close part or `Esc`. |
| `confirm(): void` | Closes and resolves `true`. Throws if no dialog is open. |
| `cancel(): void` | Closes and resolves `false`. Throws if no dialog is open. |

A button in `<sa-alert-dialog-close value="confirm">` confirms; any other close part, and `Esc`, cancel.

### Keeping the dialog open while the action runs

To keep the alert dialog open until the confirmed work finishes, set `action="true"` on the confirming `<sa-alert-dialog-close>`, and `pending-announcement` on `<sa-alert-dialog>` for screen readers. Pressing the button raises a non-bubbling `action` event on the close part; pass the work's promise to `event.detail.waitUntil()`. While it's pending, the button has `data-pending` and `aria-busy` and shows a spinner, and nothing else closes the dialog. A resolved promise closes it; a rejected one keeps it open, so show the error yourself and let the user press the button again.

```js
async function deleteTrip() {
    const response = await fetch("/trips/42", { method: "DELETE" });
    if (!response.ok) {
        throw new Error("The trip couldn't be deleted.");
    }
}

const close = document.querySelector("#delete-trip [value='confirm']");
close.addEventListener("action", (event) => {
    event.detail.waitUntil(deleteTrip());
});
```

## `window.stellarAdmin.toast`

Shows toasts in the page's first `<sa-toaster>`; add one to the layout, as nothing shows without it. It's ui-sdk's toaster, created with the `<sa-toaster>`'s `duration`, plus `fromResponse()`. For toasts raised on the server with `IToastNotifier`, see components/toaster.md.

```js
window.stellarAdmin.toast.success("Booking confirmed", { description: "Your trip to Lisbon departs 14 October." });

const id = window.stellarAdmin.toast.loading("Uploading documents...");
window.stellarAdmin.toast.update(id, { title: "Documents uploaded", type: "success", duration: 5000 });

window.stellarAdmin.toast.promise(saveItinerary(), {
    loading: "Saving itinerary...",
    success: "Itinerary saved",
    error: (e) => `Couldn't save: ${e.message}`,
});
```

| Method | Description |
|--------|-------------|
| `toast(title, options?)` or `toast(options): string` | Shows a toast and returns its id. |
| `success` / `info` / `warning` / `error` / `loading(title, options?): string` | Set the type. |
| `update(id, options): boolean` | Changes an open toast; omitted options keep their values. Returns whether it was still open. |
| `dismiss(id?): void` | Closes a toast, or every toast without an id. |
| `promise(promise, { loading, success, error }): string` | Loading toast that becomes success or error. `success` and `error` can be functions of the result or error. Returns the toast's id. |
| `fromResponse(source): string[]` | Shows the toasts in the `SA-Toasts` response header. Takes a `Response`, `Headers`, an `XMLHttpRequest`, the header string, or `null`; a missing header does nothing. |

Options: `title`, `description`, `type` (`"default"`, `"success"`, `"info"`, `"warning"`, `"error"`, `"loading"`), `duration` in milliseconds (`Infinity` keeps it open; defaults to the toaster's duration, and loading toasts stay open), `action: { label, href }` (a link), `priority` (`"polite"` or `"assertive"`), `dismissible`, `onDismiss` and `id`. The toaster's action is always a link, so give it an `href`.

### Server toasts in AJAX responses

The library does not intercept requests. Call `fromResponse` once per response, from a single listener in the layout or the app's fetch helper:

```js
// htmx 4
document.addEventListener("htmx:after:request", (e) =>
    window.stellarAdmin.toast.fromResponse(e.detail.ctx.response.headers));

// htmx 2
document.addEventListener("htmx:afterRequest", (e) =>
    window.stellarAdmin.toast.fromResponse(e.detail.xhr));

// fetch
const response = await fetch(url, options);
window.stellarAdmin.toast.fromResponse(response);
```

`fetch` follows redirects, so a toast added before a redirect arrives in the redirected response's header.

If the page already defines `window.stellarAdmin`, the bundle logs a console warning and replaces it.

## Stability

These are part of the public contract and change only as a breaking change: the `window.stellarAdmin` object with `alertDialog()` and `toast`, the name of the `SA-Toasts` response header, and the CSS layer names and order ([setup](setup.md#optional-tailwind-utilities-in-your-own-markup)).

These are internal and may change in any version: the `<sel-*>` and `<ui-*>` element names, the runtime `data-*` attributes they set, and the JSON inside the `SA-Toasts` header. Read the header only through `toast.fromResponse(...)`.
