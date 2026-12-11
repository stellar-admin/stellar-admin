# JavaScript and interactivity

Most StellarAdmin components are pure server-rendered HTML and CSS. Interactive tag helpers load their own ES modules automatically when rendered.

## Contents

- [Automatic per-component ES modules](#automatic-per-component-es-modules)
- [Client-side component APIs and events](#client-side-component-apis-and-events)
- [Trigger parts](#trigger-parts)
- [Driving a dialog from JavaScript](#driving-a-dialog-from-javascript)
- [`window.stellarAdmin.alertDialog(selector)`](#windowstellaradminalertdialogselector)
- [`window.stellarAdmin.toast`](#windowstellaradmintoast)
- [Stability](#stability)

## Automatic per-component ES modules

There is no monolithic `stellar-admin.js` to add to `_Layout.cshtml`. Each interactive tag helper emits a `<script type="module">` for `_content/StellarAdmin.UI/js/<component>.js` once per HTTP request, sharing content-hashed chunks under `_content/StellarAdmin.UI/js/chunks/`.

- Static-only pages download **0 KB** of JavaScript, and repeated components emit one `<script type="module">` per request.
- htmx fragments emit scripts for components in the fragment, and the browser's ES module map skips modules already loaded.
- Entry URLs resolve via `MapStaticAssets()` (falling back to `?v=...` under `UseStaticFiles()`).
- Interactive components render in the **light DOM** (no shadow root), so CSS, Tailwind utilities, and your scripts see the rendered markup directly.

Custom elements upgrade after the document parses. Before reading properties or calling `.api`, wait for definition:

```js
const el = document.getElementById("bookings-table");
await customElements.whenDefined(el.localName);
console.log(el.selectedValues);
```

## Client-side component APIs and events

Author only `<sa-*>` tags, attach an `id`, and hook into the element's properties, `api`, or events. Unless noted as bubbling, component events do not bubble — attach listeners directly to the component element.

| Component | Public properties, `api`, and events |
|-----------|--------------------------------------|
| `<sa-carousel>` | `page`, `api` (`next()`, `previous()`, `setPage()`, `play()`, `pause()`), `pagechange`, `pagechangecomplete`, `playingchange`. |
| `<sa-command>`, `<sa-command-dialog>` | `status` attribute (`idle`/`loading`/`error`), `api.pop()`, `action` (`detail.value`, `detail.waitUntil()`), `pageschange`. |
| `<sa-dialog>`, `<sa-alert-dialog>`, `<sa-sheet>` | `open`, `api.open()`, `api.close({ returnValue })`, `openchange`, `openchangecomplete`. `<sa-alert-dialog>` attaches `window.stellarAdmin.alertDialog()`. |
| `<sa-icon-picker>` | `value`, `open`, `api` (`getValue()`, `setValue()`, `clear()`, `isOpen()`, `setOpen()`, `open()`, `close()`, `toggle()`, `focus()`, `search()`), `valuechange`, `openchange`. |
| `<sa-image>` | Loaded/broken states, hover previews, and lazy dialog loading on click for `interaction="ImageInteraction.Lightbox"`. |
| `<sa-menu>`, `<sa-menubar>` | `select` (item), `action` (menu: `detail.value`, `detail.waitUntil()`), `openchange`, `dismissattempt`. |
| `<sa-message-scroller>` | `api` (`scrollToEnd()`, `scrollToStart()`, `isAtEnd()`, `isAtStart()`, `isSticking()`). |
| `<sa-popover>` | `open`, `api` (`open()`, `close()`, `toggle()`, `setOpen()`, `isOpen()`, `getPayload()`, `focus()`), `openchange`, `openchangecomplete`, `payloadchange`, `dismissattempt`. |
| `<sa-select>` | Popup or sheet (`presentation="SelectPresentation.Sheet"` / `SelectPresentation.Auto`). `value`, `open`, `query`, `api` (`open()`, `close()`, `toggle()`, `setOpen()`, `isOpen()`, `getValue()`, `setValue()`, `clear()`, `getQuery()`, `setQuery()`, `focus()`), `valuechange`, `openchange`, `querychange`, `highlight`, `loadmore`, `dismissattempt`. |
| `<sa-segmented-control>` | `value`, `api` (`getValue()`, `setValue()`, `focus()`), `valuechange`. Form-associated via `ElementInternals`. |
| `<sa-sidebar-wrapper>` | `open`, `openMobile`, `isMobile`, `api` (`isOpen()`, `setOpen()`, `open()`, `close()`, `isOpenMobile()`, `setOpenMobile()`, `openMobile()`, `closeMobile()`, `isMobile()`, `toggle()`), `openchange`, `openmobilechange`. |
| `<sa-slider>` | Form-associated via `ElementInternals`. Set `format` (`Intl.NumberFormat` options or formatter function) to format `<sa-slider-value>`. |
| `<sa-table>` (`selection` / `row-details`), `<sa-data-grid>` | `selectedValues`, `detailRows`, `api` (`getSelectedValues()`, `setSelectedValues()`, `selectAll()`, `clearSelection()`, `expand()`, `collapse()`, `toggle()`, `expandAll()`, `collapseAll()`), bubbling `rowselectionchange`, `rowdetailexpand`, `rowdetailcollapse`. |
| `<sa-tabs>` | `valuechange` (`detail.value` is the active panel `id`) for lazy-loading panel content. |
| `<sa-toaster>` | Renders server-queued toasts and attaches `window.stellarAdmin.toast`. |

Other interactive controls (`<sa-accordion>`, `<sa-collapsible>`, `<sa-input-otp>`, `<sa-list-editor>`, `<sa-dictionary-editor>`, `<sa-repeater>`, `<sa-image-upload>`, `<sa-rich-text-editor>`, `<sa-questionnaire>`, `<sa-progress>`, `<sa-tooltip>`) follow the same `value` / `open` / `api` pattern. See their component reference files for specifics.

## Trigger parts

Components do not use Invoker Commands or `interestfor`. Place trigger/action parts inside the component or link them externally with `for="<id>"` (see [conventions.md §7](conventions.md#7-overlays-open-declaratively--never-with-onclick)).

## Driving a dialog from JavaScript

Set `dialog.open` to toggle a `<sa-dialog>`, or await `dialog.api.open()`, which resolves with `{ reason, returnValue }` and never rejects (`returnValue` comes from the close part or `<form method="dialog">` button, and `reason` is `"close-press"`, `"escape-key"`, `"outside-press"`, or `"imperative"`). Content stays in the DOM after closing:

```js
const dialog = document.getElementById("booking-dialog");
const { returnValue } = await dialog.api.open();
if (returnValue === "confirm") {
    const data = Object.fromEntries(new FormData(dialog.querySelector("form")));
}
```

Close from code with `dialog.api.close({ returnValue })`.

## `window.stellarAdmin.alertDialog(selector)`

A confirmation wrapper over `api.open()` for `<sa-alert-dialog>`, attached when `<sa-alert-dialog>` renders. `selector` accepts a CSS selector or `HTMLElement` and throws if not found or not an alert dialog.

```js
const alertDialog = window.stellarAdmin.alertDialog("#delete-confirm");
if (await alertDialog.confirmAsync()) {
    // perform the confirmed action
}
```

| Method | Description |
|--------|-------------|
| `confirmAsync(): Promise<boolean>` | Opens modally. Resolves `true` on `<sa-alert-dialog-close value="confirm">`, `false` on other close parts or `Esc`. |
| `confirm(): void` | Closes and resolves `true`. Throws if closed. |
| `cancel(): void` | Closes and resolves `false`. Throws if closed. |

### Keeping the dialog open while the action runs

Set `action="true"` on the confirming `<sa-alert-dialog-close>` and `pending-announcement` on `<sa-alert-dialog>`. Pressing it raises a non-bubbling `action` event on the close part — pass a promise to `event.detail.waitUntil()` to show a spinner (`data-pending`, `aria-busy`) and block dismissal until it resolves (rejection keeps the dialog open so you can show an error):

```js
const close = document.querySelector("#delete-trip [value='confirm']");
close.addEventListener("action", (event) => {
    event.detail.waitUntil(
        fetch("/trips/42", { method: "DELETE" }).then((r) => {
            if (!r.ok) throw new Error("The trip couldn't be deleted.");
        })
    );
});
```

## `window.stellarAdmin.toast`

Shows toasts in the page's first `<sa-toaster>` (required in the layout), attached when `<sa-toaster>` renders. For server-side toasts via `IToastNotifier`, see [components/toaster.md](components/toaster.md).

```js
window.stellarAdmin.toast.success("Booking confirmed", { description: "Departs 14 October." });
const id = window.stellarAdmin.toast.loading("Uploading...");
window.stellarAdmin.toast.update(id, { title: "Uploaded", type: "success", duration: 5000 });
window.stellarAdmin.toast.promise(saveItinerary(), {
    loading: "Saving...",
    success: "Saved",
    error: (e) => `Failed: ${e.message}`,
});
```

| Method | Description |
|--------|-------------|
| `toast(title, options?)` / `toast(options): string` | Shows a toast and returns its id. |
| `success` / `info` / `warning` / `error` / `loading(title, options?): string` | Shows a typed toast and returns its id. |
| `update(id, options): boolean` | Updates an open toast (omitted options stay unchanged) and returns whether it was open. |
| `dismiss(id?): void` | Closes one toast by id, or all toasts when omitted. |
| `promise(promise, { loading, success, error }): string` | Loading toast transitioning to success/error (`success` and `error` accept functions). |
| `fromResponse(source): string[]` | Reads the `SA-Toasts` header from a `Response`, `Headers`, `XMLHttpRequest`, header string, or `null`. |

Options: `title`, `description`, `type` (`"default"`, `"success"`, `"info"`, `"warning"`, `"error"`, `"loading"`), `duration` in ms (`Infinity` stays open), `action: { label, href }` (always a link), `priority` (`"polite"` or `"assertive"`), `dismissible`, `onDismiss`, `id`.

### Server toasts in AJAX responses

StellarAdmin does not intercept requests. Call `fromResponse` once per response from a layout listener or fetch helper:

```js
// htmx 4
document.addEventListener("htmx:after:request", (e) =>
    window.stellarAdmin.toast.fromResponse(e.detail.ctx.response.headers));
// htmx 2
document.addEventListener("htmx:afterRequest", (e) =>
    window.stellarAdmin.toast.fromResponse(e.detail.xhr));
// fetch (follows redirects, so pre-redirect toasts arrive on the redirected response)
const response = await fetch(url, options);
window.stellarAdmin.toast.fromResponse(response);
```

## Stability

**Public contract** (breaking-change guarded): `window.stellarAdmin` (`alertDialog()`, `toast`), the `SA-Toasts` response header name, and the CSS layer names and order ([setup.md](setup.md#optional-tailwind-utilities-in-your-own-markup)).

**Internal** (may change in any version): the underlying `<ui-*>` and `<ui-sa-*>` custom element tag names, runtime `data-*` attributes, and the JSON structure inside `SA-Toasts` (always read via `toast.fromResponse(...)`).
