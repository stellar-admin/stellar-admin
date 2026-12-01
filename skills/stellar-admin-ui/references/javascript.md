# JavaScript and interactivity

StellarAdmin leans on the web platform wherever it can, so most components are pure server-rendered HTML and CSS. Where that isn't enough, a single bundled script adds behavior.

## The `stellar-admin.js` bundle

```razor
<script type="module" src="/_content/StellarAdmin.UI/stellar-admin.js" asp-append-version="true"></script>
```

It contains three things:

- the **`<sel-*>` web components** that some tag helpers render,
- the **`interestfor` polyfill**, so hover-triggered tooltips and popovers work in browsers that don't implement it natively,
- the **`window.stellarAdmin`** object with the `dialog()` and `alertDialog()` helpers and the `toast` API.

## Web components

A handful of tag helpers render a custom element around or in place of their markup. You never author these — the tag helper emits them.

| Tag Helper | Element | What the script adds |
|------------|---------|----------------------|
| `<sa-collapsible>` | `<sel-collapsible>` | Handles the `--toggle`, `--show` and `--hide` commands; keeps `aria-expanded` in sync on the trigger buttons. |
| `<sa-list-editor>`, `<sa-dictionary-editor>` | `<sel-collection-editor>` | Adds, removes and reorders rows; renumbers the indexed names they post; keyboard, paste and dragging; checks the rows, blocks the submit while one is invalid, and drops blank rows on submit. |
| `<sa-dialog>`, `<sa-alert-dialog>`, `<sa-sheet>` | ui-sdk's `<ui-dialog>`, `<ui-alert-dialog>` | Opening from triggers anywhere on the page (`for`, `shortcut`), the backdrop, focus trapping and return, page scroll lock, Esc and outside-press dismissal, and return values from close parts and `<form method="dialog">`. The root raises `openchange` (with `returnValue` in `detail` when closing) and `openchangecomplete`; its `api.open()` resolves when it closes. |
| `<sa-menu>` and its parts | ui-sdk's `<ui-menu>` | Opening and placing the panel or sheet, triggers outside the menu, context menus, trigger shortcuts, arrow-key focus, Home/End, type-ahead, close-on-select, checkbox and radio items, submenus, shortcut hints. Choosing an item raises `select` on the item and `action` (with the item's `value` in `detail.value`) on the menu; neither bubbles. Pass a promise to `event.detail.waitUntil()` in either listener to keep the item pending, with the menu open, until it settles. The menu raises `openchange` when it opens or closes, and `dismissattempt` when `dismissible="false"` refuses Escape or an outside press. A button bound with `as-child` runs through `select` on Enter or Space without being clicked, so a submit button's form only submits by pointer. |
| `<sa-input-otp>` | `<sel-input-otp>` | Keeps the visual slot cells in sync with the backing `<input>`, shows the active cell and caret, enforces the pattern. |
| `<sa-rich-text-editor>` | `<sel-rich-text-editor>` | The editor itself: toolbar state, the selection bubble, the `/` menu, links, tables and image uploads, writing the HTML to the child textarea. It is in its own file, which the tag helper loads (see below). |
| `<sa-questionnaire>` | `<sel-questionnaire>` | Shortcut keys for the choices; arrow keys that move between a question's answers and wrap at either end; a free-text answer and the choices standing in for each other, keeping only one of the two in the form. |
| `<sa-sidebar-wrapper>` | `<sel-sidebar>` | Tracks expanded/collapsed on desktop and the drawer state on mobile; handles `--toggle-sidebar`, `--open-mobile`, `--close-mobile`. |
| `<sa-slider>` | `<sel-slider>` | Pointer and keyboard interaction for the thumbs; keeps the range fill, `aria-valuenow` and hidden form inputs in sync. |
| `<sa-table selection="true">`, `<sa-table row-details="true">`, `<sa-data-grid>` | `<sel-table>` | One element per table, rendered only when selection, row details or (in the grid) edit templates are used, with the behaviors switched on: select-all / indeterminate handling and the `data-state="selected"` row highlight (`data-selection`); expanding and collapsing row details (`data-row-details`); for rows in edit mode (`tr[data-editing]`), locking the column widths and putting the display row back when a `[data-row-cancel]` element is clicked, or removing a new row (`data-editing`). |
| `<sa-toaster>` | `<sel-toaster>` | Shows, stacks, times and closes toasts; renders toasts queued on the server; exposes the element that `window.stellarAdmin.toast` drives. |

All of these render in the **light DOM** — there is no shadow root, so the server-rendered markup stays visible to CSS, to Tailwind utilities and to your own scripts, and the elements participate in layout like any other.

Where a component can degrade gracefully it does: a `<sa-table selection="true">` table still posts its checked rows without the script, and a `<sa-dialog>` still opens from a plain `command="show-modal"` button.

Large components that few pages use keep their script out of the bundle. The rich text editor is one: `<sa-rich-text-editor>` renders a `<script type="module">` for `rich-text-editor.js` inside its element, so the file loads only on pages with an editor, once however many editors there are, and also when an htmx response swaps an editor in. There is nothing to add to the layout.

Custom elements are upgraded when the script runs, which for a module script is after the document is parsed. If your own code needs to touch one — reading `selectedValues` off a `<sel-table>`, say — wait for it first:

```js
await customElements.whenDefined("sel-table");
```

## Invoker Commands

Opening and closing overlays uses the native [Invoker Commands API](https://developer.mozilla.org/en-US/docs/Web/API/Invoker_commands_API), so no JavaScript is required:

```razor
<sa-button commandfor="booking-dialog" command="show-modal">Edit booking</sa-button>

<sa-dialog id="booking-dialog">
    ...
    <sa-button commandfor="booking-dialog" command="close">Cancel</sa-button>
</sa-dialog>
```

Built-in commands drive `<sa-dialog>`, `<sa-alert-dialog>` and `<sa-sheet>`: use `command="show-modal"` to open and `command="close"` to close. Custom commands (`--toggle`, `--show`, `--hide`) drive `<sa-collapsible>`.

**Popovers are a different mechanism.** `<sa-popover>` renders a native popover, so their triggers use `popovertarget="<id>"` rather than `commandfor` / `command` — see conventions.md §7.

Two constraints:

- **The invoking element must be a `<button>`** — `<sa-button>` renders one. `commandfor` and `command` on anything else do nothing.
- Invoker Commands are a recent platform feature and **StellarAdmin does not bundle a polyfill for it**. Check browser support against the audience before relying on it.

## Interest invokers

Tooltips and hover-triggered popovers use [interest invokers](https://developer.mozilla.org/en-US/docs/Web/API/Popover_API/Using_interest_invokers): an `interestfor` attribute on the trigger shows the target popover on hover, focus and long-press. The `interestfor` polyfill **is** bundled, so this works regardless of native support. Browsers with native support honour `interestfor` only on buttons and links, so the bundle also handles it on other elements, such as inputs, selects and toggles; a control inside a label (a toggle's checkbox) takes its hover from the label, and the tooltip lines up with the label.

## `window.stellarAdmin.dialog(selector)`

Wraps the dialog that `<sa-dialog>` or `<sa-sheet>` renders (ui-sdk's `<ui-dialog>`, which carries the `id`) so you can drive it in async/await style. Throws if the element can't be found or isn't a dialog.

```js
const result = await window.stellarAdmin.dialog("#booking-dialog").showAsync();
if (result.confirmed) {
    console.log(result.data);   // the dialog's form values
}
```

**Arguments**

| Argument | Type | Description |
|----------|------|-------------|
| `selector` | `string \| HTMLElement` | A CSS selector or the element itself. |

**Wrapper methods**

| Method | Description |
|--------|-------------|
| `showAsync(): Promise<Result>` | Opens the dialog as a modal; resolves when it closes. |
| `confirm(data?): void` | Closes the open dialog and resolves with `confirmed: true`. With `data` omitted, the dialog's form data is serialized instead. Throws if no dialog is open. |
| `cancel(): void` | Closes the open dialog and resolves with `confirmed: false`. Throws if no dialog is open. |

**Result object**

| Property | Type | Description |
|----------|------|-------------|
| `confirmed` | `boolean` | `false` when dismissed with `Esc` or an outside press, closed with no `returnValue` (e.g. an `<sa-dialog-close>` without a `value`, or a sheet's close button), or when `returnValue` is `"cancel"`. `true` otherwise. |
| `returnValue` | `string` | The `value` of the close part or submit button that closed the dialog; `""` when it had none. |
| `reason` | `string` | Why it closed, from ui-sdk: `"close-press"` for a close part or `<form method="dialog">`, `"escape-key"`, `"outside-press"`, or `"imperative"` for `confirm()`, `cancel()` and other calls from code. |
| `data` | `object \| null` | The dialog's form values via `FormData` when confirmed; `null` when cancelled or when there is no form. |

Set `returnValue` from markup with `<sa-dialog-close value="…">`, or a `<form method="dialog">` whose submit buttons carry a `value`.

## `window.stellarAdmin.alertDialog(selector)`

A confirmation-focused wrapper over `dialog()`, for `<sa-alert-dialog>`. `selector` takes the same `string | HTMLElement` as `dialog()`. Because an alert dialog exists to await a yes/no, it resolves to a plain boolean.

```js
const alertDialog = window.stellarAdmin.alertDialog("#delete-confirm");
if (await alertDialog.confirmAsync()) {
    // perform the confirmed action
}
```

| Method | Description |
|--------|-------------|
| `confirmAsync(): Promise<boolean>` | Opens as a modal; resolves `true` when confirmed, `false` when cancelled or dismissed with `Esc`. |
| `confirm(data?): void` | Closes and resolves `true`. Throws if no dialog is open. |
| `cancel(): void` | Closes and resolves `false`. Throws if no dialog is open. |

`<sa-alert-dialog-action>` confirms; `<sa-alert-dialog-cancel>` and `Esc` cancel.

## `window.stellarAdmin.toast`

Shows toasts in the page's `<sa-toaster>` (add one to the layout; every method throws without it). For toasts raised on the server with `IToastNotifier`, see components/toaster.md.

```js
window.stellarAdmin.toast.success("Booking confirmed", "Your trip to Lisbon departs 14 October.");

const id = window.stellarAdmin.toast.add({ title: "Uploading documents...", type: "loading" });
window.stellarAdmin.toast.update(id, { title: "Documents uploaded", type: "success", duration: 5000 });

window.stellarAdmin.toast.promise(saveItinerary(), {
    loading: "Saving itinerary...",
    success: "Itinerary saved",
    error: (e) => `Couldn't save: ${e.message}`,
});
```

| Method | Description |
|--------|-------------|
| `add(options): string` | Shows a toast and returns its id. |
| `success` / `info` / `warning` / `error(title, details?): string` | Typed shortcuts. `details` is a description string or the remaining options. |
| `update(id, options): void` | Changes an open toast; omitted options keep their values. |
| `close(id): Promise<void>` | Closes a toast; resolves after its exit animation. |
| `promise(promise, { loading, success, error }): Promise<T>` | Loading toast that becomes success or error. `success` and `error` can be functions of the result or error. Returns the original promise. |
| `fromResponse(source): string[]` | Shows the toasts in the `SA-Toasts` response header. Takes a `Response`, `Headers`, an `XMLHttpRequest`, the header string, or `null`; a missing header does nothing. |

Options: `title` (required), `description`, `type` (`"default"`, `"success"`, `"info"`, `"warning"`, `"error"`, `"loading"`), `duration` in milliseconds (`0` keeps it open; defaults to the toaster's duration, and loading toasts stay open), `action: { label, href }` (a link), and `id`.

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

These are part of the public contract and change only as a breaking change: the `window.stellarAdmin` object with `dialog()`, `alertDialog()` and `toast`, the name of the `SA-Toasts` response header, and the CSS layer names and order ([setup](setup.md#optional-tailwind-utilities-in-your-own-markup)).

These are internal and may change in any version: the `<sel-*>` element names, the runtime `data-*` attributes they set, and the JSON inside the `SA-Toasts` header. Read the header only through `toast.fromResponse(...)`.
