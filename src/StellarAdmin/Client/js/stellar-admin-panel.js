// Lookup editors: the lookup picker loads into a sheet, and the server renders search results with htmx into its
// sa-command, which handles the keyboard; selecting or clearing an item only updates the field's hidden values and
// shows either the selection or the empty buttons. New loads the referenced resource's create form into a sheet, and
// a created item is selected like a search result.

// A level of the sheet stack. A button with data-sheet-open adds a level from the layout's template and loads the URL
// it names into the level with htmx; a create form's lookups open further levels in turn. A level opened from inside
// a sheet or dialog nests in it, so ui-sdk stacks it: Esc closes the top level only, closing a level closes those
// above it, and focus goes back to the button that opened it. The sheet is modal, so only that opener's request, or a
// request from the content, can be in flight; closing the sheet cancels them and removes the level once it has slid
// out, so a late response never fills it. A failed load shows the sheet's error, and Retry repeats the opener's
// request. Covered levels recede behind the top one, and a click on a covered level's visible edge closes the levels
// above it.
class AdminRemoteSheet extends HTMLElement {
  static #count = 0;
  #opener = null;
  #url = null;

  // Each level replaces the template's id with its own, so its content has a unique target
  static open(opener, url = null) {
    const level = ++AdminRemoteSheet.#count;
    const fragment = document.importNode(
      document.getElementById("admin-sheet-template").content,
      true,
    );
    const sheet = fragment.querySelector("admin-remote-sheet");
    for (const element of sheet.querySelectorAll("[id^='admin-sheet']")) {
      element.id = element.id.replace("admin-sheet", `admin-sheet-${level}`);
    }

    // Outside the level's content, which htmx swaps
    (opener.closest("ui-dialog-content") ?? document.body).append(sheet);
    sheet.#opener = opener;
    sheet.#url = dependentSheetUrl(opener, url);

    // Focus goes back to the opener, which ui-sdk finds by a selector
    opener.id ||= `admin-sheet-${level}-opener`;

    // ui-sdk stacks a dialog on the one it's in only when a trigger opens it, so the level opens through a hidden one,
    // once ui-sdk has connected it
    const trigger = document.createElement("ui-dialog-trigger");
    trigger.hidden = true;
    trigger.innerHTML = '<button type="button" tabindex="-1"></button>';
    sheet.#dialog.prepend(trigger);
    // Without a transition, ui-sdk skips finalFocus and returns focus to the element focused before the level opened,
    // so the opener takes focus first, as it does when it's clicked or opened from the keyboard
    queueMicrotask(() => {
      levelContent(sheet.#dialog).finalFocus = `#${CSS.escape(opener.id)}`;
      opener.focus({ preventScroll: true });
      trigger.querySelector("button").click();
    });
    sheet.#load();
  }

  // The open levels' dialogs, bottom first
  static get levels() {
    return [...document.querySelectorAll("admin-remote-sheet > ui-dialog")].filter(
      (dialog) => dialog.open,
    );
  }

  // The covered level under the pointer: its visible edge is covered by its ::after, so the event's target is its
  // content
  static coveredAt(event) {
    const levels = AdminRemoteSheet.levels;
    if (matchMedia("(width < 40rem)").matches) {
      return -1;
    }

    const index = levels.findIndex((dialog) => event.target === levelContent(dialog));
    return index < levels.length - 1 ? index : -1;
  }

  constructor() {
    super();

    // ui-sdk's events don't bubble, and a nested level's pass through on the way down
    this.addEventListener(
      "openchange",
      (event) => {
        if (event.target !== this.#dialog || event.detail.value) {
          return;
        }

        for (const dialog of AdminRemoteSheet.levels) {
          levelContent(dialog).removeAttribute("data-hover");
        }

        for (const element of [
          this.#opener,
          ...this.#content.querySelectorAll("[data-htmx-powered]"),
        ]) {
          if (element) {
            htmx.trigger(element, "htmx:abort");
          }
        }
      },
      { capture: true },
    );
    this.addEventListener(
      "openchangecomplete",
      (event) => {
        if (event.target === this.#dialog && !event.detail.value) {
          this.remove();
        }
      },
      { capture: true },
    );

    this.addEventListener("click", (event) => {
      if (event.target.closest("admin-remote-sheet") !== this) {
        return;
      }

      if (event.target.closest("[data-sheet='retry']")) {
        this.#show("loading");
        this.#load();
      }
    });
  }

  // The opener is outside the sheet, so its request's errors only reach the document
  connectedCallback() {
    for (const name of ["htmx:response:error", "htmx:error"]) {
      document.addEventListener(name, this.#onError);
    }
  }

  disconnectedCallback() {
    for (const name of ["htmx:response:error", "htmx:error"]) {
      document.removeEventListener(name, this.#onError);
    }
  }

  #onError = (event) => {
    const ctx = event.detail.ctx;
    if (ctx.sourceElement !== this.#opener || event.detail.error?.name === "AbortError") {
      return;
    }

    ctx.swap = "none";
    this.#show("error");
  };

  get #dialog() {
    return this.querySelector(":scope > ui-dialog");
  }

  get #content() {
    return this.querySelector("[data-sheet='content']");
  }

  // The opener can sit where it inherits htmx attributes, such as a row of the index grid, so the load sets its own
  // swap and drops any inherited selection and history
  #load() {
    htmx.ajax("GET", this.#url, {
      source: this.#opener,
      target: this.#content,
      swap: "innerHTML",
      select: undefined,
      selectOOB: undefined,
      push: undefined,
      replace: undefined,
    });
  }

  #show(name) {
    this.#content.replaceChildren(
      this.querySelector(`template[data-sheet='${name}']`).content.cloneNode(true),
    );
  }
}

function levelContent(dialog) {
  return dialog.querySelector(":scope > ui-dialog-content");
}

// Closes the sheet or dialog an element is in. Setting its open property sends no openchange, which the stack and the
// lookup editors close on, so this asks its controller.
function closeSheet(element) {
  element.closest("ui-dialog")?.api.close();
}

document.addEventListener("click", (event) => {
  const opener = event.target.closest("[data-sheet-open]");
  if (opener) {
    AdminRemoteSheet.open(opener);
  }
});

// ui-sdk cancels a press outside the top level, so no click follows it. Closing the level above the covered one closes
// the levels nested in it.
document.addEventListener("pointerdown", (event) => {
  const covered = event.button === 0 ? AdminRemoteSheet.coveredAt(event) : -1;
  if (covered >= 0) {
    AdminRemoteSheet.levels[covered + 1].api.close();
  }
});

// The user menu's log out and a card's delete are submit buttons bound to menu items. ui-sdk runs a bound button on
// Enter or Space without clicking it, so its form wouldn't submit: those keys click it instead.
document.addEventListener(
  "keydown",
  (event) => {
    if (event.key !== "Enter" && event.key !== " ") {
      return;
    }

    const button = event.target;
    if (
      !button.matches?.("ui-menu-item[as-child] > button[type='submit']") ||
      !button.closest("#sa-user-menu, [data-resource-delete]")
    ) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();
    button.click();
  },
  { capture: true },
);

// Ctrl, or Cmd, in the shortcuts the server renders shows as ⌘ on a Mac
const mac = /mac|iphone|ipad/i.test(navigator.userAgentData?.platform ?? navigator.platform);

function showModKeys(root) {
  if (!mac) {
    return;
  }

  for (const key of root.querySelectorAll("[data-mod-key]")) {
    key.textContent = "⌘";
  }
}

showModKeys(document);

// Create and edit pages: Ctrl+Enter or Cmd+Enter saves, and Ctrl+Shift+Enter or Cmd+Shift+Enter saves and adds
// another. The add another button comes before the submit button, so a plain Enter in a field, which would press the
// first, presses the submit button instead. After adding another, the form's first field has focus. The buttons sit
// in the page header, outside the form, and belong to it through their form attribute, so they're among its elements
const formControl = (form, selector) =>
  Array.from(form.elements).find((element) => element.matches(selector));

document.addEventListener("keydown", (event) => {
  const form = event.target.closest?.("form[data-resource-form]");
  if (!form || event.key !== "Enter" || event.defaultPrevented || event.isComposing) {
    return;
  }

  const another = formControl(form, "[data-form-add-another]");
  const modified = event.ctrlKey || event.metaKey;
  const button =
    modified && event.shiftKey
      ? another
      : modified ||
          (another &&
            !event.shiftKey &&
            !event.altKey &&
            event.target.matches(
              "input:not([type='checkbox'], [type='radio'], [type='button'], [type='submit'], [type='reset'], [type='file'], .sa-select-input)",
            ))
        ? formControl(form, "[data-form-submit]")
        : null;
  if (button) {
    event.preventDefault();
    form.requestSubmit(button);
  }
});

// Pages with a sticky header: its page container holds the header's height, so a form's widget column sticks under
// the header. A boosted navigation swaps in a new header, which is measured as it loads
const stickyHeaders = new ResizeObserver((entries) => {
  for (const { target } of entries) {
    target.parentElement?.style.setProperty("--_page-header-height", `${target.offsetHeight}px`);
  }
});
const measureStickyHeaders = (root) =>
  root
    .querySelectorAll?.(".sa-page-header[data-sticky]")
    .forEach((header) => stickyHeaders.observe(header));
measureStickyHeaders(document);
document.addEventListener("htmx:load", (event) => measureStickyHeaders(event.target));

document
  .querySelector("form[data-focus-first-field='true']")
  ?.querySelector(
    "input:not([type='hidden'], [disabled], [hidden] *), select:not([disabled], [hidden] *), textarea:not([disabled], [hidden] *), [data-slot='select-trigger']:not([disabled], [hidden] *), [data-lookup='open']:not([hidden] *)",
  )
  ?.focus();

// Index grid inline rows. One row is edited at a time: Edit or Add cancels the row being edited first. In the row,
// Enter in a text field or Ctrl+Enter saves and Escape cancels, focusing the row's Edit button or the Add button again.
// A row's message, which follows it with the errors no cell shows, goes when the row is cancelled or a save's response
// replaces the row, which brings the message back if the save is rejected again. So does the count of rows added
// with add another, which a new row's response brings back.
function removeRowMessage(row) {
  let next = row?.nextElementSibling;
  while (next?.matches(".sa-row-message, .sa-add-another-status")) {
    const following = next.nextElementSibling;
    next.remove();
    next = following;
  }
}

// The grid's own Add button while it shows, or else the page header's
function addButton() {
  return (
    document.querySelector("#index-page-grid .sa-table-add-row [data-row-add]") ??
    document.querySelector("[data-row-add]")
  );
}

// The first field of a row in edit mode, or its first field with an error
function focusRow(row, { invalid = false, select = false } = {}) {
  const field =
    (invalid ? row.querySelector("[aria-invalid='true']:not([hidden] *)") : null) ??
    row.querySelector(
      "input:not([type='hidden'], [disabled], [hidden] *), select:not([disabled], [hidden] *), textarea:not([disabled], [hidden] *), [data-slot='select-trigger']:not([disabled], [hidden] *), ui-segmented-control-item[tabindex='0']:not([hidden] *), [data-lookup='open']:not([hidden] *)",
    );
  field?.focus({ preventScroll: true });
  if (select && field instanceof HTMLInputElement) {
    field.select();
  }
}

// While a row is edited or added and the grid dims the other rows for that operation (data-inline-dim lists "edit"
// and "create"), the other rows, the Add buttons, the scopes, the search, the sort links and the pager step back and
// can't be used until the row is saved or cancelled. The edited row's message and details stay usable
function unlockInlineRow() {
  for (const locked of document.querySelectorAll("[data-inline-locked]")) {
    locked.removeAttribute("data-inline-locked");
    locked.inert = false;
  }
}

function lockInlineRow() {
  unlockInlineRow();
  const grid = document.getElementById("index-page-grid");
  const editing = grid?.querySelector(".sa-table-body > tr[data-editing]");
  const dim = (grid?.dataset.inlineDim ?? "").split(" ");
  if (!editing || !dim.includes(editing.dataset.key === "new" ? "create" : "edit")) {
    return;
  }

  // The edited row's message and details follow it, up to the next row or the add row
  const kept = [editing];
  let next = editing.nextElementSibling;
  while (next && !next.matches("[data-key], .sa-table-add-row")) {
    kept.push(next);
    next = next.nextElementSibling;
  }

  // Rows added with add another stay next to the new row, and usable
  const locked = [
    ...[...editing.parentElement.children].filter(
      (row) => !kept.includes(row) && !row.matches("[data-empty], [data-added]"),
    ),
    ...document.querySelectorAll(
      "[data-row-add]:not(#index-page-grid *), #index-page-scopes, #index-page-search, " +
        "#index-page-grid [data-slot='data-grid-sort-link'], #index-page-grid [data-slot='card-footer']",
    ),
  ];
  for (const element of locked) {
    element.setAttribute("data-inline-locked", "");
    element.inert = true;
  }
}

// Add another keeps a new row open after each save, with the rows it added next to it. Saving the new row, or
// cancelling it, ends the run: the grid reloads once, unless saved rows stay where they were added. Edit or Add, which
// open another row straight away, leave the added rows in place
function endAddAnother({ reload = true } = {}) {
  const grid = document.getElementById("index-page-grid");
  const added = [...(grid?.querySelectorAll(".sa-table-body > tr[data-added]") ?? [])];
  if (added.length === 0) {
    return;
  }

  for (const row of added) {
    row.removeAttribute("data-added");
  }

  if (!reload || grid.dataset.addAnother !== "reload") {
    return;
  }

  const keys = added.map((row) => row.dataset.key);
  const container = document.getElementById("index-page-data-grid");
  Promise.resolve(
    htmx.ajax("GET", location.href, {
      source: container,
      target: container,
      swap: "outerHTML",
      select: "#index-page-data-grid",
      selectOOB: undefined,
      push: undefined,
      replace: undefined,
    }),
  )
    .then(() => {
      const body = document.querySelector("#index-page-grid .sa-table-body");
      for (const key of keys) {
        const row = body?.querySelector(`:scope > tr[data-key="${CSS.escape(key)}"]`);
        if (row) {
          flashRow(row, { focus: false });
        }
      }
      addButton()?.focus({ preventScroll: true });
    })
    .catch(() => {});
}

let switchingRow = false;

document.addEventListener(
  "click",
  (event) => {
    if (event.target.closest("[data-row-edit], [data-row-add]")) {
      switchingRow = true;
      document.querySelector("#index-page-grid tr[data-editing] [data-row-cancel]")?.click();
      switchingRow = false;
    }

    // Cancel ends the edit; ui-sa-table restores the row, and stops the click
    const cancelled = event.target
      .closest("#index-page-grid tr[data-editing] [data-row-cancel]")
      ?.closest("tr");
    if (cancelled) {
      removeRowMessage(cancelled);
      unlockInlineRow();
      if (cancelled.dataset.key === "new") {
        endAddAnother({ reload: !switchingRow });
      }
    }
  },
  { capture: true },
);

document.addEventListener("keydown", (event) => {
  const row = event.target.closest?.("#index-page-grid tr[data-editing]");
  if (!row || event.defaultPrevented || event.isComposing) {
    return;
  }

  // Ctrl+Shift+Enter or Cmd+Shift+Enter saves a new row and adds another; Ctrl+Enter or Cmd+Enter saves from any field
  const modified = event.ctrlKey || event.metaKey;
  if (event.key === "Enter" && modified && event.shiftKey) {
    const another = row.querySelector("[data-row-save-another]");
    if (another) {
      event.preventDefault();
      another.click();
    }
  } else if (
    event.key === "Enter" &&
    (modified ||
      event.target.matches(
        "input:not([type='checkbox'], [type='radio'], [type='button'], [type='submit'], [type='reset'], .sa-select-input)",
      ))
  ) {
    event.preventDefault();
    row.querySelector("[data-row-save]")?.click();
  } else if (event.key === "Escape") {
    event.preventDefault();
    const key = row.dataset.key;
    const body = row.parentElement;
    row.querySelector("[data-row-cancel]")?.click();
    const display = key === "new" ? null : body.querySelector(`tr[data-key="${CSS.escape(key)}"]`);
    (display ? display.querySelector("[data-row-edit]") : addButton())?.focus();
  }
});

function flashRow(row, { focus = true } = {}) {
  row.setAttribute("data-saved", "");
  setTimeout(() => row.removeAttribute("data-saved"), 1400);
  if (focus) {
    row.querySelector("[data-row-edit]")?.focus({ preventScroll: true });
  }
}

// The grid's footer, with its record count, as the page's address shows it
function reloadGridFooter() {
  const selector = "#index-page-grid [data-slot='card-footer']";
  const footer = document.querySelector(selector);
  if (footer) {
    htmx.ajax("GET", location.href, {
      source: footer,
      target: footer,
      swap: "outerHTML",
      select: selector,
      selectOOB: undefined,
      push: undefined,
      replace: undefined,
    });
  }
}

// A response swaps out the row it came from, and htmx sends the swap's end for the detached row's button to the
// document: the work after the swap is set up before it, by request, with the rows around the one replaced to find
// what came in its place
const rowSwaps = new WeakMap();

document.addEventListener("htmx:after:swap", (event) => {
  const ctx = event.detail?.ctx;
  showModKeys(document);
  lockInlineRow();
  rowSwaps.get(ctx)?.();
  rowSwaps.delete(ctx);
});

document.addEventListener("htmx:before:swap", (event) => {
  const source = event.target;
  if (!(source instanceof Element)) {
    return;
  }

  const save = source.closest("[data-row-save]");
  const another = source.closest("[data-row-save-another]");
  const row = source.closest("tr");
  if (save || another) {
    removeRowMessage(row);
  }

  const kind = another
    ? "another"
    : save
      ? "save"
      : source.matches("[data-row-edit]")
        ? "edit"
        : source.matches("[data-row-add]")
          ? "add"
          : null;
  if (!kind) {
    return;
  }

  const body = row?.parentElement;
  const previous = row?.previousElementSibling;
  const ctx = event.detail.ctx;
  rowSwaps.set(ctx, () => {
    const grid = document.getElementById("index-page-grid");
    const editing = grid?.querySelector("tr[data-editing]");
    if (kind === "another") {
      // The saved row joins the rows added in the run, and the new row takes the focus, or its first field with an
      // error when the save was rejected. The pager's count may have changed when the rows stay in place
      const key = ctx.response?.headers.get("SA-Saved-Row");
      const saved = key
        ? grid?.querySelector(`.sa-table-body > tr[data-key="${CSS.escape(key)}"]`)
        : null;
      if (saved) {
        saved.setAttribute("data-added", "");
        flashRow(saved, { focus: false });
        lockInlineRow();
        if (grid.dataset.addAnother === "keep") {
          reloadGridFooter();
        }
      }
      if (editing) {
        editing.scrollIntoView({ block: "nearest", behavior: "smooth" });
        focusRow(editing, { invalid: true });
      }
    } else if (kind === "add" && editing) {
      editing.scrollIntoView({ block: "nearest", behavior: "smooth" });
      focusRow(editing);
    } else if (kind === "edit" && editing) {
      focusRow(editing, { select: true });
    } else if (kind === "save" && editing) {
      focusRow(editing, { invalid: true });
    } else if (kind === "save" && ctx.response?.headers.has("HX-Retarget")) {
      // A save that reloaded the grid names the saved row when the page shows it. Without it, focus goes to the Add
      // button after adding, or else to the first row
      const key = ctx.response.headers.get("SA-Saved-Row");
      const display = key
        ? grid?.querySelector(`.sa-table-body > tr[data-key="${CSS.escape(key)}"]`)
        : null;
      if (display) {
        flashRow(display);
      } else {
        (row?.dataset.key === "new"
          ? addButton()
          : grid?.querySelector(".sa-table-body [data-row-edit]")
        )?.focus();
      }
    } else if (kind === "save") {
      // Saving the new row ends a run of add another; its rows stay where they were added
      endAddAnother({ reload: false });

      // A saved row takes the place of the editing row, after the row that was before it. The pager's count may have
      // changed, so the footer is reloaded
      const saved = previous?.isConnected ? previous.nextElementSibling : body?.firstElementChild;
      const display = saved?.matches("tr[data-key]")
        ? saved
        : grid?.querySelector(`tr[data-key="${CSS.escape(row?.dataset.key ?? "")}"]`);
      if (display) {
        flashRow(display);
      }
      reloadGridFooter();
    }
  });
});

// An editing row saves with htmx rather than by submitting a form, so it waits here for its images to finish uploading,
// as a form does: until then the row's value is still the old image. Cancelling the row still works.
// htmx's hx-include reads custom elements' .value directly and appends null as the literal string "null"; drop entries
// for cleared single ui-select controls so their __sa_select marker clears the field to null.
document.addEventListener("htmx:config:request", (event) => {
  if (event.detail?.ctx?.request?.method?.toUpperCase() === "GET") return;
  const row = event.target instanceof Element ? event.target.closest("tr") : null;
  if (!row) return;

  const uploading = [...row.querySelectorAll("ui-sa-image-upload")].some(
    (upload) => upload.uploading,
  );
  if (uploading) {
    event.preventDefault();
    window.stellarAdmin?.toast?.warning("Wait for the upload to finish, then save again.");
    return;
  }

  const body = event.detail?.ctx?.request?.body;
  if (body instanceof FormData) {
    for (const select of row.querySelectorAll("ui-select:not([multiple])[name]")) {
      if (
        !select.matches(":disabled") &&
        !select.hasAttribute("disabled") &&
        select.value === null
      ) {
        const name = select.getAttribute("name");
        if (name) {
          body.delete(name);
        }
      }
    }
  }
});

// Toasts the server queued for an htmx request, such as a row added in the index grid
document.addEventListener("htmx:after:request", (event) => {
  const headers = event.detail?.ctx?.response?.headers;
  if (headers) {
    window.stellarAdmin?.toast?.fromResponse(headers);
  }
});

// The index page's delete confirmation stays open while the delete runs. A row's delete form asks for confirmation:
// that request is dropped while the dialog asks, and the dialog's Delete action submits the form again, which goes
// through and settles the action. A failed delete returns the index with its errors, which the dialog shows instead
let deleteForm = null;
let deleteRun = null;

function deleteDialog() {
  return document.getElementById("--delete-confirmation-dialog");
}

document.addEventListener("htmx:confirm", (event) => {
  const form =
    event.target instanceof Element ? event.target.closest("[data-resource-delete]") : null;
  const dialog = deleteDialog();
  if (!(form instanceof HTMLFormElement) || !dialog) return;

  event.preventDefault();
  if (deleteRun && !deleteRun.ctx && form === deleteForm) {
    deleteRun.ctx = event.detail.ctx;
    event.detail.issueRequest();
    return;
  }

  event.detail.dropRequest();
  deleteForm = form;
  dialog.querySelector("[data-delete-error]").hidden = true;
  dialog.open = true;
});

// The dialog's events don't bubble, so this listens as they pass the document on their way down
document.addEventListener(
  "action",
  (event) => {
    const close =
      event.target instanceof Element ? event.target.closest("[data-delete-confirm]") : null;
    const form = deleteForm;
    if (!close || !form) return;

    deleteDialog().querySelector("[data-delete-error]").hidden = true;
    const done = new Promise((resolve, reject) => {
      deleteRun = { ctx: null, error: null, resolve, reject };
    });
    event.detail.waitUntil(done);
    done.then(
      () => (deleteForm = null),
      () => {},
    );
    form.requestSubmit();
  },
  true,
);

document.addEventListener("htmx:after:request", (event) => {
  const ctx = event.detail?.ctx;
  if (!deleteRun || ctx !== deleteRun.ctx) return;

  const errors =
    ctx.response.status >= 400
      ? []
      : [
          ...new DOMParser()
            .parseFromString(ctx.text, "text/html")
            .querySelectorAll("#index-page-data-grid .validation-summary-errors li"),
        ].map((item) => item.textContent.trim());
  if (ctx.response.status >= 400 || errors.length > 0) {
    ctx.swap = "none";
    deleteRun.error = errors;
  }
});

document.addEventListener("htmx:finally:request", (event) => {
  const ctx = event.detail?.ctx;
  const run = deleteRun;
  if (!run || ctx !== run.ctx) return;

  deleteRun = null;
  if (run.error === null && ctx.status === "swapped") {
    run.resolve();
    return;
  }

  const alert = deleteDialog().querySelector("[data-delete-error]");
  const messages = run.error?.length ? run.error : [alert.dataset.deleteError];
  alert.querySelector("[data-slot='alert-description']").textContent = messages.join(" ");
  alert.hidden = false;
  run.reject(new Error(messages.join(" ")));
});

document.addEventListener("mousemove", (event) => {
  const levels = AdminRemoteSheet.levels;
  const covered = AdminRemoteSheet.coveredAt(event);
  levels.forEach((dialog, index) =>
    levelContent(dialog).toggleAttribute("data-hover", index === covered),
  );
});

customElements.define("admin-remote-sheet", AdminRemoteSheet);

// A lookup's picker in a sheet: a search and the results to choose from; for names the editor that results belong to,
// its hidden input for a single-select lookup. It only handles events from its own elements, so htmx events dispatched
// on the document for elements already removed from the page never reach it, and removing it cancels its requests.
// A multi-select picker toggles items in its editor and stays open: All | Selected switches to searching only the
// selected items, where an unchecked item leaves the list, and Done or Ctrl+Enter (⌘↵ on a Mac) closes the sheet.
// New, or Alt+N (⌥N), opens the create form as the next level, and the created item comes back checked at the top of
// the results, with the search kept.
class AdminLookupPicker extends HTMLElement {
  static #mac = /mac|iphone|ipad/i.test(navigator.userAgentData?.platform ?? navigator.platform);
  #enter = false;

  constructor() {
    super();

    // Selecting a result closes the sheet, then passes the selection to the editor. ui-sdk's action doesn't bubble, so
    // it's caught on the way down; Load more has no value, so it matches no result.
    this.addEventListener(
      "action",
      (event) => {
        const item = this.#item(event.detail.value);
        if (!item) {
          return;
        }

        if (this.#multiple) {
          this.#toggle(item);
          return;
        }

        const selection = item.querySelector("template[data-lookup='selection']");
        closeSheet(this);
        this.#editor.dispatchEvent(
          new CustomEvent("lookupselect", {
            bubbles: true,
            detail: { value: event.detail.value, selection },
          }),
        );
      },
      { capture: true },
    );

    // Searches send the editor's current values, so the server marks the selected results
    this.addEventListener("htmx:config:request", (event) => {
      const body = event.detail.ctx.request.body;
      body.delete("selected");
      for (const value of this.#selected) {
        body.append("selected", value);
      }

      if (this.#selectedOnly) {
        body.set("selectedOnly", "true");
      }
    });

    // Load more swaps itself out, which sends ui-sdk's highlight back to the first result, so the first result it loaded
    // takes the highlight
    this.addEventListener("htmx:before:swap", (event) => {
      if (!event.target.matches?.("[data-lookup='more']")) {
        return;
      }

      const previous = event.target.previousElementSibling;
      const command = event.target.closest("ui-command");
      rowSwaps.set(event.detail.ctx, () => {
        const first = previous?.nextElementSibling;
        if (first?.matches("[data-lookup='item']")) {
          command.value = first.getAttribute("value");
        }
      });
    });

    // A failed search shows the error in the results, and a failed Load more in its place; cancelled requests show nothing
    for (const name of ["htmx:response:error", "htmx:error"]) {
      this.addEventListener(name, (event) => {
        if (event.detail.error?.name === "AbortError") {
          return;
        }

        event.detail.ctx.swap = "none";
        const error = this.#template("error");
        if (event.target.matches("[data-lookup='more']")) {
          event.target.replaceWith(error);
        } else {
          this.querySelector("[data-lookup='results']").replaceChildren(error);
        }
      });
    }

    // Retry shows the loading rows again and repeats the search; typing keeps the current results until the new ones arrive
    this.addEventListener("click", (event) => {
      if (event.target.closest("[data-lookup='retry']")) {
        this.#search();
      } else if (event.target.closest("[data-lookup='clear-all']")) {
        this.#clearAll();
      }
    });

    this.addEventListener(
      "valuechange",
      (event) => {
        if (event.target instanceof Element && event.target.matches("[data-lookup='view']")) {
          queueMicrotask(() => {
            if (event.defaultPrevented) {
              return;
            }
            this.querySelector("[data-lookup='clear-all']").hidden = !this.#selectedOnly;
            this.#update();
            this.#search();
          });
        }
      },
      { capture: true },
    );

    // Ctrl+Enter presses Done, a close part, before the command list sees the Enter; a plain Enter marks the toggle as made from the
    // keyboard, so the search text is selected for the next search. Alt+N is matched by its key's position, since ⌥N
    // types a character on a Mac.
    this.addEventListener(
      "keydown",
      (event) => {
        if (!this.#multiple || event.isComposing) {
          return;
        }

        const create = this.querySelector("[data-sheet-open][data-lookup='create']");
        if (event.altKey && event.code === "KeyN" && !event.ctrlKey && !event.metaKey && create) {
          event.preventDefault();
          event.stopPropagation();
          create.click();
          return;
        }

        if (event.key !== "Enter") {
          return;
        }

        if (AdminLookupPicker.#mac ? event.metaKey : event.ctrlKey) {
          event.preventDefault();
          event.stopPropagation();
          this.querySelector("[data-lookup='done']").click();
        } else {
          this.#enter = true;
          setTimeout(() => (this.#enter = false));
        }
      },
      { capture: true },
    );
  }

  // A multi-select editor sends one change when the sheet closes, if its values changed. A lookup whose items depend
  // on other fields names their values under the title
  connectedCallback() {
    showDependentFilter(this, this.#editor);
    if (!this.#multiple) {
      return;
    }

    const editor = this.#editor;
    editor.beginEdit();
    editor.addEventListener("lookupcreated", this.#onCreated);
    const dialog = this.closest("ui-dialog");
    const onClose = (event) => {
      if (event.target !== dialog || event.detail.value) {
        return;
      }

      dialog.removeEventListener("openchange", onClose);
      editor.removeEventListener("lookupcreated", this.#onCreated);
      editor.endEdit();
    };
    dialog?.addEventListener("openchange", onClose);

    if (AdminLookupPicker.#mac) {
      this.querySelector("[data-lookup='done-key'] kbd").textContent = "⌘";
      this.querySelector("[data-lookup='done']").setAttribute("aria-keyshortcuts", "Meta+Enter");
      const newKey = this.querySelector("[data-lookup='new-key'] kbd");
      if (newKey) {
        newKey.textContent = "⌥";
      }
    }

    this.#update();
  }

  disconnectedCallback() {
    for (const element of this.querySelectorAll("[data-htmx-powered]")) {
      element.dispatchEvent(new Event("htmx:abort"));
    }
  }

  get #editor() {
    return document.getElementById(this.getAttribute("for"));
  }

  // The server renders the created item's row, checked, as the Selected view does, along with the value the form
  // posts for it. If that fails, the key is selected without a row.
  #onCreated = async (event) => {
    const key = event.detail.key;
    const search = this.querySelector("[data-lookup='search']");
    const url = new URL(search.getAttribute("hx-get"), document.baseURI);
    url.searchParams.set("selectedOnly", "true");
    url.searchParams.append("selected", key);

    let row = null;
    try {
      const response = await fetch(url);
      if (response.ok) {
        const parsed = document.createElement("template");
        parsed.innerHTML = await response.text();
        row = parsed.content.querySelector("[data-lookup='item']");
      }
    } catch {
      // The key is selected below
    }

    const value = row?.getAttribute("value") ?? key;
    if (!this.#selected.includes(value)) {
      this.#editor.toggle(value);
    }

    if (row) {
      for (const element of this.#results.querySelectorAll(
        `[data-lookup='message'], [data-lookup='item'][value="${CSS.escape(value)}"]`,
      )) {
        element.remove();
      }

      this.#results.prepend(row);
    }

    this.#update();
    search.focus();
    search.select();
  };

  get #multiple() {
    return this.hasAttribute("multiple");
  }

  get #selected() {
    return this.#multiple ? this.#editor.values : [this.#editor.value];
  }

  get #selectedOnly() {
    return this.querySelector("[data-lookup='view']")?.value === "selected";
  }

  get #results() {
    return this.querySelector("[data-lookup='results']");
  }

  #item(value) {
    return this.#results.querySelector(`[data-lookup='item'][value="${CSS.escape(value)}"]`);
  }

  #toggle(item) {
    const checked = this.#editor.toggle(item.getAttribute("value"));
    if (checked) {
      item.setAttribute("data-checked", "true");
    } else {
      item.removeAttribute("data-checked");
    }

    if (!checked && this.#selectedOnly) {
      item.remove();
      if (!this.#results.querySelector("[data-lookup='item']")) {
        this.#search();
      }
    }

    this.#update();
    if (this.#enter) {
      this.querySelector("[data-lookup='search']").select();
    }
  }

  // No undo: the Selected view empties, and searches again to show that nothing is selected
  #clearAll() {
    this.#editor.clearAll();
    for (const item of this.#results.querySelectorAll("[data-lookup='item']")) {
      item.removeAttribute("data-checked");
    }

    this.#update();
    if (this.#selectedOnly) {
      this.#search();
    }

    this.querySelector("[data-lookup='search']").focus();
  }

  #search() {
    this.#results.replaceChildren(this.#template("loading"));
    this.querySelector("[data-lookup='search']").dispatchEvent(new Event("lookupretry"));
  }

  // The count, and the Selected view and Clear all are only enabled with a selection, though the Selected view stays
  // reachable while it shows
  #update() {
    const count = this.#selected.length;
    this.querySelector("[data-lookup='count']").textContent = count;
    this.querySelector(
      "[data-lookup='view'] ui-segmented-control-item[value='selected']",
    ).disabled = count === 0 && !this.#selectedOnly;
    this.querySelector("[data-lookup='clear-all']").disabled = count === 0;
  }

  #template(name) {
    return this.querySelector(`template[data-lookup='${name}']`).content.cloneNode(true);
  }
}

customElements.define("admin-lookup-picker", AdminLookupPicker);

// A resource's create form in a sheet, for a lookup editor's New button. It posts with htmx into the sheet, so a
// rejected form comes back with its errors and a created item comes back as admin-lookup-created. A post that
// fails shows the form's error and keeps what was typed.
class AdminCreateSheet extends HTMLElement {
  constructor() {
    super();

    this.addEventListener("htmx:config:request", () => {
      this.querySelector("[data-create-sheet='error']").hidden = true;
    });

    for (const name of ["htmx:response:error", "htmx:error"]) {
      this.addEventListener(name, (event) => {
        if (event.detail.error?.name === "AbortError") {
          return;
        }

        event.detail.ctx.swap = "none";
        this.querySelector("[data-create-sheet='error']").hidden = false;
      });
    }
  }

  // The first field with an error has focus, or else the first field. After a swap, htmx puts focus back on the
  // element with the previously focused id, so this waits until it has.
  connectedCallback() {
    queueMicrotask(() => {
      const field =
        this.querySelector("[aria-invalid='true'], .input-validation-error") ??
        this.querySelector(
          "input:not([type='hidden'], [disabled], [hidden] *), select:not([disabled], [hidden] *), textarea:not([disabled], [hidden] *), [data-slot='select-trigger']:not([disabled], [hidden] *), [data-lookup='open']:not([hidden] *)",
        );
      field?.focus();
    });
  }
}

customElements.define("admin-create-sheet", AdminCreateSheet);

// Replaces the create form once the item is created: it closes its level and sends lookupcreated with the new
// item's key from the hidden input it names, in the level below. The editor that owns the input decides what to do
// with it; a single-select editor selects it in place of its value. Without a key, the level only closes.
class AdminLookupCreated extends HTMLElement {
  connectedCallback() {
    const input = document.getElementById(this.getAttribute("for"));
    const key = this.getAttribute("value");

    closeSheet(this);
    if (key) {
      input?.dispatchEvent(new CustomEvent("lookupcreated", { bubbles: true, detail: { key } }));
    }
  }
}

customElements.define("admin-lookup-created", AdminLookupCreated);

// A lookup editor: the picker sends a selection to its hidden input as lookupselect, a create form sends a created
// item's key as lookupcreated, and Clear empties it. It shows either the selection or the empty buttons, and moves
// focus to the button that is still shown.
class AdminLookupSheetEditor extends HTMLElement {
  constructor() {
    super();

    this.addEventListener("lookupselect", (event) => {
      this.#setValue(event.detail.value, event.detail.selection);
      this.querySelector("[data-lookup='selected'] [data-lookup='open']").focus();
    });

    this.addEventListener("lookupcreated", (event) => this.#selectCreated(event.detail.key));

    this.addEventListener("click", (event) => {
      if (event.target.closest("[data-lookup='clear']")) {
        this.#setValue("", null);
        this.querySelector("[data-lookup='empty'] [data-lookup='open']").focus();
      }
    });
  }

  // The server renders the created item's display from the field's settings, and the value the form posts for it.
  // If that fails, the key stands in for the title, as it does for a value the items no longer have.
  async #selectCreated(key) {
    const url = new URL(this.getAttribute("selection-url"), document.baseURI);
    url.searchParams.set("value", key);

    let selection = null;
    try {
      const response = await fetch(url);
      if (response.ok) {
        const parsed = document.createElement("template");
        parsed.innerHTML = await response.text();
        selection = parsed.content.querySelector("template[data-lookup='selection']");
      }
    } catch {
      // The fallback below shows the key
    }

    this.dispatchEvent(
      new CustomEvent("lookupselect", {
        detail: {
          value: selection?.dataset.value ?? key,
          selection: selection ?? this.#keySelection(key),
        },
      }),
    );
  }

  #keySelection(key) {
    const selected = this.querySelector("[data-lookup='selected']");
    const media = selected.querySelector("[data-lookup='media']").cloneNode(false);
    const text = selected.querySelector("[data-lookup='text']").cloneNode(true);
    media.hidden = true;
    text.querySelector("[data-slot='item-description']")?.remove();
    text.querySelector("[data-lookup='title']").textContent = key;

    const template = document.createElement("template");
    template.content.append(media, text);
    return template;
  }

  #setValue(value, template) {
    const input = this.querySelector("[data-lookup='value']");
    const selected = this.querySelector("[data-lookup='selected']");
    if (template) {
      for (const part of [...template.content.cloneNode(true).children]) {
        selected.querySelector(`[data-lookup='${part.dataset.lookup}']`).replaceWith(part);
      }
    }

    selected.hidden = value === "";
    this.querySelector("[data-lookup='empty']").hidden = value !== "";

    if (input.value !== value) {
      input.value = value;
      input.dispatchEvent(new Event("change", { bubbles: true }));
    }
  }
}

customElements.define("admin-lookup-sheet-editor", AdminLookupSheetEditor);

// A multi-select lookup editor: a hidden input per selected value, and the items that display them. The picker toggles
// values and clears them all, and the server renders the items again from the values, the latest request winning.
// Remove takes an item and its value out, and Clear takes them all. It shows either the selection or the empty
// buttons, and moves focus to a button that is still shown. It fires change on itself when Remove or Clear changes
// the value, and once when the sheet closes if the value changed while it was open.
class AdminMultiLookupSheetEditor extends HTMLElement {
  #initial = null;
  #request = null;

  constructor() {
    super();

    this.addEventListener("click", (event) => {
      const remove = event.target.closest("[data-lookup='remove']");
      if (remove) {
        this.#remove(remove.closest("[data-lookup='item']"));
      } else if (event.target.closest("[data-lookup='clear']")) {
        this.#clear();
      }
    });
  }

  get values() {
    return this.#values.map((input) => input.value);
  }

  beginEdit() {
    this.#initial = this.values.join("\n");
  }

  clearAll() {
    for (const input of this.#values) {
      input.remove();
    }

    this.#show();
    this.#render();
  }

  endEdit() {
    const changed = this.#initial !== null && this.#initial !== this.values.join("\n");
    this.#initial = null;
    this.#openButton()?.focus();
    if (changed) {
      this.dispatchEvent(new Event("change", { bubbles: true }));
    }
  }

  // Adds a value at the end, or removes it, and returns whether it is selected
  toggle(value) {
    const input = this.#values.find((element) => element.value === value);
    if (input) {
      input.remove();
    } else {
      const added = document.createElement("input");
      added.type = "hidden";
      added.name = this.getAttribute("name");
      added.value = value;
      this.querySelector("[data-lookup='values']").append(added);
    }

    this.#show();
    this.#render();
    return !input;
  }

  get #items() {
    return [...this.querySelectorAll("[data-lookup='item']")];
  }

  get #values() {
    return [...this.querySelectorAll("[data-lookup='values'] input")];
  }

  // Focus moves to the next item's Remove, or the previous one's after the last item, or else the add button
  #remove(item) {
    const items = this.#items;
    const index = items.indexOf(item);
    const next = items[index + 1] ?? items[index - 1];

    this.#values.find((input) => input.value === item.dataset.value)?.remove();
    item.remove();
    this.#changed();
    (next?.querySelector("[data-lookup='remove']") ?? this.#openButton())?.focus();
  }

  #clear() {
    for (const element of [...this.#values, ...this.#items]) {
      element.remove();
    }

    this.#changed();
    this.#openButton()?.focus();
  }

  // A rendering still on its way has older values, so it is replaced
  #changed() {
    this.#show();
    if (this.#request) {
      this.#render();
    }

    this.dispatchEvent(new Event("change", { bubbles: true }));
  }

  #openButton() {
    return this.querySelector("[data-lookup='open']:not([hidden] *)");
  }

  // Removed items leave straight away; if the rendering fails, added items show when the form is next rendered
  async #render() {
    const values = this.values;
    for (const item of this.#items) {
      if (!values.includes(item.dataset.value)) {
        item.remove();
      }
    }

    this.#request?.abort();
    const request = new AbortController();
    this.#request = request;

    const url = new URL(this.getAttribute("selection-url"), document.baseURI);
    for (const value of values) {
      url.searchParams.append("selected", value);
    }

    try {
      const response = await fetch(url, { signal: request.signal });
      if (!response.ok) {
        return;
      }

      const html = await response.text();
      if (this.#request !== request) {
        return;
      }

      const container = this.querySelector("[data-lookup='items']");
      const focused = container.contains(document.activeElement);
      container.innerHTML = html;
      if (focused) {
        this.#openButton()?.focus();
      }
    } catch {
      // A cancelled or failed rendering keeps the items shown
    } finally {
      if (this.#request === request) {
        this.#request = null;
      }
    }
  }

  #show() {
    const empty = this.#values.length === 0;
    this.querySelector("[data-lookup='selected']").hidden = empty;
    this.querySelector("[data-lookup='empty']").hidden = !empty;
  }
}

customElements.define("admin-multi-lookup-sheet-editor", AdminMultiLookupSheetEditor);

// A server-backed lookup select editor built on ui-select (filter="false"). Lazily loads pages on open, debounces
// server search on querychange, appends pages via an in-list Load more button, scrolling when the list overflows, or
// pressing ArrowDown past the last item, caches selected labels so the trigger stays hydrated even when selected items
// aren't in the current page, and integrates with CreateSheet for EnableCreate().
class AdminLookupSelect extends HTMLElement {
  #debounce = null;
  #highlightNextAppended = false;
  #labels = new Map();
  #lastTerm = "";
  #loadMoreFailed = false;
  #loaded = false;
  #loading = false;
  #loadingMore = false;
  #nextUrl = null;
  #request = null;
  #slowTimer = null;
  #stateKind = null;

  constructor() {
    super();

    // ui-select emits openchange, querychange, and valuechange without bubbling, so capture them.
    this.addEventListener(
      "openchange",
      (event) => {
        if (event.target !== this.#select) {
          return;
        }

        if (event.detail?.value) {
          this.#updateFilterBanner();
          if (this.#minSearchLength > 0) {
            this.#showTooShort();
          } else if (!this.#loaded) {
            this.#fetch("", null, false, { showSkeleton: true });
          }
        } else {
          this.#cancelPending();
          if (this.#lastTerm !== "") {
            this.#loaded = false;
          }
        }
      },
      { capture: true },
    );

    this.addEventListener(
      "querychange",
      (event) => {
        if (event.target !== this.#select) {
          return;
        }

        const term = (event.detail?.value ?? "").trim();
        if (!this.#select.open) {
          if (this.#lastTerm !== "") {
            this.#loaded = false;
          }
          return;
        }

        if (this.#minSearchLength > 0 && term.length < this.#minSearchLength) {
          this.#showTooShort();
          return;
        }

        clearTimeout(this.#debounce);
        this.#debounce = setTimeout(() => {
          if (this.#select?.open && (term !== this.#lastTerm || !this.#loaded)) {
            this.#fetch(term, null, false);
          }
        }, 250);
      },
      { capture: true },
    );

    this.addEventListener(
      "valuechange",
      (event) => {
        if (event.target !== this.#select) {
          return;
        }

        if (this.#multiple) {
          this.#loaded = false;
        }
      },
      { capture: true },
    );

    // Auto-load the next page only when the list actually overflows and scrolls near the bottom. Short pages that
    // fit without a scrollbar show the Load more button instead of firing on hover over the last item.
    this.addEventListener(
      "scroll",
      (event) => {
        const list = this.#list;
        if (event.target !== list || !this.#select?.open) {
          return;
        }

        if (
          this.#nextUrl &&
          !this.#loading &&
          !this.#loadingMore &&
          !this.#loadMoreFailed &&
          list.scrollHeight > list.clientHeight + 2 &&
          list.scrollTop + list.clientHeight >= list.scrollHeight - 40
        ) {
          this.#fetch(this.#lastTerm, this.#nextUrl, true);
        }
      },
      { capture: true, passive: true },
    );

    // Pressing ArrowDown past the last enabled item loads the next page instead of looping back to the first item,
    // then highlights the first newly appended item.
    this.addEventListener(
      "keydown",
      (event) => {
        if (
          event.key !== "ArrowDown" ||
          event.altKey ||
          event.ctrlKey ||
          event.metaKey ||
          event.shiftKey ||
          !this.#select?.open ||
          !this.#nextUrl
        ) {
          return;
        }

        const list = this.#list;
        if (!list) {
          return;
        }

        const enabledItems = [...list.querySelectorAll("ui-select-item:not([data-disabled])")];
        const last = enabledItems.at(-1);
        const highlighted = list.querySelector("ui-select-item[data-highlighted]");
        if (!last || highlighted !== last) {
          return;
        }

        event.preventDefault();
        event.stopPropagation();
        this.#highlightNextAppended = true;
        if (!this.#loading && !this.#loadingMore) {
          this.#loadMoreFailed = false;
          this.#fetch(this.#lastTerm, this.#nextUrl, true);
        }
      },
      { capture: true },
    );

    // Keep focus inside the search input when pressing in-list Load more or Retry buttons so replacing the button
    // never drops focus to document.body and closes the popup.
    for (const type of ["pointerdown", "mousedown"]) {
      this.addEventListener(type, (event) => {
        if (
          event.target.closest("[data-lookup-select='load-more'], [data-lookup-select='retry']")
        ) {
          event.preventDefault();
        }
      });
    }

    this.addEventListener("lookupcreated", (event) => {
      this.#selectCreated(event.detail.key);
    });

    this.addEventListener("click", (event) => {
      const loadMore = event.target.closest("[data-lookup-select='load-more']");
      if (loadMore) {
        event.preventDefault();
        if (this.#nextUrl && !this.#loading && !this.#loadingMore) {
          this.#loadMoreFailed = false;
          this.#fetch(this.#lastTerm, this.#nextUrl, true);
        }
        return;
      }

      const retry = event.target.closest("[data-lookup-select='retry']");
      if (retry) {
        event.preventDefault();
        if (retry.dataset.retryKind === "more" && this.#nextUrl) {
          this.#loadMoreFailed = false;
          this.#fetch(this.#lastTerm, this.#nextUrl, true);
        } else {
          this.#fetch(this.#lastTerm, null, false, { showSkeleton: true });
        }
        return;
      }

      // A create button inside the open select popup closes the popup first and anchors the sheet to the select's
      // trigger so closing the sheet restores focus to the visible trigger.
      const create = event.target.closest("[data-lookup-select='create']");
      if (create && create.closest("ui-select-content")) {
        event.preventDefault();
        event.stopPropagation();
        const url = create.dataset.sheetOpen;
        const trigger = this.#trigger;
        this.#select?.api?.close();
        if (url && trigger) {
          AdminRemoteSheet.open(trigger, url);
        }
      }
    });
  }

  connectedCallback() {
    const select = this.#select;
    if (!select) {
      return;
    }

    this.#captureLabels(select);

    // Defer installing itemToLabel by a microtask so ui-select's initial mount still runs prepare() and clones any
    // initially selected item's icon into ui-select-value-icon before itemToLabel takes over label lookup.
    queueMicrotask(() => {
      if (!select.isConnected) {
        return;
      }

      select.itemToLabel = (value) => {
        const key = String(value);
        return this.#labels.get(key) ?? key;
      };
    });
  }

  disconnectedCallback() {
    this.#cancelPending();
  }

  get #list() {
    return this.querySelector("ui-select-list");
  }

  get #minSearchLength() {
    return Number.parseInt(this.getAttribute("min-search-length") ?? "0", 10) || 0;
  }

  get #multiple() {
    return this.getAttribute("multiple") === "true";
  }

  get #select() {
    return this.querySelector("ui-select");
  }

  get #state() {
    return this.querySelector("[data-lookup-select='state']");
  }

  get #status() {
    return this.querySelector("[data-lookup-select='status']");
  }

  get #trigger() {
    return this.querySelector("[data-slot='select-trigger']");
  }

  #cancelPending() {
    clearTimeout(this.#debounce);
    this.#debounce = null;
    clearTimeout(this.#slowTimer);
    this.#slowTimer = null;
    this.removeAttribute("data-searching");
    this.#request?.abort();
    this.#request = null;
    this.#loading = false;
    this.#loadingMore = false;
    this.#highlightNextAppended = false;
  }

  #showTooShort() {
    this.#cancelPending();
    this.#nextUrl = null;
    this.#lastTerm = "";
    this.#loaded = true;
    this.#select?.setAttribute("status", "idle");
    if (this.#stateKind === "too-short") {
      return;
    }

    const list = this.#list;
    const state = this.#state;
    const template = this.querySelector("template[data-lookup-select='too-short']");
    if (!list || !state || !template) {
      return;
    }

    list.replaceChildren();
    list.hidden = true;
    state.replaceChildren(template.content.cloneNode(true));
    state.hidden = false;
    this.#stateKind = "too-short";
  }

  #captureLabels(root) {
    for (const item of root.querySelectorAll("ui-select-item")) {
      const value = item.getAttribute("value");
      if (value == null) {
        continue;
      }

      const label =
        item.getAttribute("label") ||
        item.querySelector("ui-select-item-text")?.textContent?.trim() ||
        item.textContent.trim();
      if (label) {
        this.#labels.set(value, label);
      }
    }
  }

  #setMore(mode) {
    const list = this.#list;
    if (!list) {
      return;
    }

    const current = list.querySelector("[data-lookup-select='more']");
    if (mode === "none") {
      current?.remove();
      return;
    }

    const templateName =
      mode === "loading" ? "loading-more" : mode === "error" ? "more-error" : "more";
    const template = this.querySelector(`template[data-lookup-select='${templateName}']`);
    if (!template) {
      current?.remove();
      return;
    }

    const next = template.content.cloneNode(true);
    if (current) {
      current.replaceWith(next);
    } else {
      list.append(next);
    }
  }

  #announce(text) {
    const status = this.#status;
    if (status) {
      status.textContent = text;
    }
  }

  #selectedValues() {
    const value = this.#select?.value;
    if (Array.isArray(value)) {
      return value.filter((item) => item != null && item !== "").map(String);
    }

    return value != null && value !== "" ? [String(value)] : [];
  }

  #updateFilterBanner() {
    const banner = this.querySelector("[data-lookup-select='filter']");
    const field = this.closest("admin-dependent-field");
    if (!banner || !field) {
      return;
    }

    const scope = dependentScope(field);
    const values = field.parents
      .map((parent) => [parent.label, displayedValue(scope, parent.name)])
      .filter(([, value]) => value)
      .map(([label, value]) => `${label}: ${value}`);
    if (values.length > 0) {
      banner.textContent = `${banner.dataset.prefix} ${values.join(", ")}`;
      banner.hidden = false;
    } else {
      banner.hidden = true;
    }
  }

  async #fetch(term, nextUrl, append, { showSkeleton = false } = {}) {
    const baseUrl = nextUrl ?? this.getAttribute("results-url");
    const select = this.#select;
    const list = this.#list;
    const state = this.#state;
    if (!baseUrl || !select || !list || !state) {
      return;
    }

    this.#request?.abort();
    clearTimeout(this.#slowTimer);
    this.#slowTimer = null;
    this.removeAttribute("data-searching");
    const request = new AbortController();
    this.#request = request;

    const url = new URL(baseUrl, document.baseURI);
    if (!append) {
      if (term) {
        url.searchParams.set("term", term);
      } else {
        url.searchParams.delete("term");
      }

      const dependent = this.closest("admin-dependent-field");
      if (dependent) {
        appendParentValues(dependentScope(dependent), [dependent], (name, value) =>
          url.searchParams.append(name, value),
        );
      }
    }

    url.searchParams.delete("selected");
    for (const value of this.#selectedValues()) {
      url.searchParams.append("selected", value);
    }

    if (append) {
      this.#loadingMore = true;
      this.#loadMoreFailed = false;
      select.setAttribute("status", "loading");
      this.#setMore("loading");
      this.#announce(
        list.querySelector("[data-lookup-select='more']")?.textContent?.trim() || "Loading more...",
      );
    } else {
      this.#loading = true;
      this.#loadingMore = false;
      this.#loadMoreFailed = false;
      this.#highlightNextAppended = false;
      select.setAttribute("status", "loading");
      this.#announce("");
      if (showSkeleton) {
        const loadingTemplate = this.querySelector("template[data-lookup-select='loading']");
        if (loadingTemplate) {
          state.replaceChildren(loadingTemplate.content.cloneNode(true));
          state.hidden = false;
          list.hidden = true;
          this.#stateKind = "loading";
        }
      } else {
        // Keep the current results visible while typing; only dim gently if the request is noticeably slow.
        this.#slowTimer = setTimeout(() => {
          if (this.#request === request) {
            this.setAttribute("data-searching", "");
          }
        }, 150);
      }
    }

    try {
      const response = await fetch(url, { signal: request.signal });
      if (!response.ok) {
        throw new Error(`Lookup failed (${response.status}).`);
      }

      const html = await response.text();
      if (this.#request !== request) {
        return;
      }

      const lookupState = response.headers.get("X-Lookup-State") ?? "items";
      const nextHeader = response.headers.get("X-Lookup-Next-Url");
      const parsed = document.createElement("template");
      parsed.innerHTML = html;
      this.#captureLabels(parsed.content);

      if (append) {
        list.querySelector("[data-lookup-select='more']")?.remove();
        const existing = new Set(
          [...list.querySelectorAll("ui-select-item")].map((item) => item.getAttribute("value")),
        );
        let firstAdded = null;
        for (const node of [...parsed.content.childNodes]) {
          if (
            node instanceof Element &&
            node.matches("ui-select-item") &&
            existing.has(node.getAttribute("value"))
          ) {
            continue;
          }
          if (
            !firstAdded &&
            node instanceof Element &&
            node.matches("ui-select-item:not([data-disabled])")
          ) {
            firstAdded = node;
          }
          list.append(node);
        }
        this.#nextUrl = nextHeader || null;
        this.#setMore(this.#nextUrl ? "idle" : "none");
        this.#announce("");

        if (this.#highlightNextAppended) {
          this.#highlightNextAppended = false;
          if (firstAdded) {
            requestAnimationFrame(() => {
              if (!select.isConnected || !select.open || !firstAdded.isConnected) {
                return;
              }
              firstAdded.dispatchEvent(new PointerEvent("pointermove", { pointerType: "mouse" }));
              firstAdded.scrollIntoView({ block: "nearest" });
            });
          }
        }
      } else {
        this.#lastTerm = term;
        this.#nextUrl = nextHeader || null;
        this.#loaded = true;
        if (lookupState === "items") {
          state.hidden = true;
          state.replaceChildren();
          list.replaceChildren(...parsed.content.childNodes);
          list.scrollTop = 0;
          this.#setMore(this.#nextUrl ? "idle" : "none");
          list.hidden = false;
          this.#stateKind = "items";
        } else {
          list.replaceChildren();
          list.hidden = true;
          state.replaceChildren(...parsed.content.childNodes);
          state.hidden = false;
          this.#stateKind = lookupState;
        }
      }

      select.setAttribute("status", "idle");
    } catch (error) {
      if (error.name === "AbortError" || this.#request !== request) {
        return;
      }

      select.setAttribute("status", "error");
      if (append) {
        this.#loadMoreFailed = true;
        this.#highlightNextAppended = false;
        this.#setMore("error");
        this.#announce(
          list.querySelector("[data-lookup-select='more'] span")?.textContent?.trim() ||
            "The results could not be loaded.",
        );
      } else {
        this.#loaded = false;
        const errorTemplate = this.querySelector("template[data-lookup-select='error']");
        if (errorTemplate) {
          list.hidden = true;
          state.replaceChildren(errorTemplate.content.cloneNode(true));
          state.hidden = false;
          this.#stateKind = "error";
        }
      }
    } finally {
      if (this.#request === request) {
        clearTimeout(this.#slowTimer);
        this.#slowTimer = null;
        this.removeAttribute("data-searching");
        this.#request = null;
        this.#loading = false;
        this.#loadingMore = false;
      }
    }
  }

  async #selectCreated(key) {
    const select = this.#select;
    const list = this.#list;
    const selectionUrl = this.getAttribute("selection-url");
    if (!select) {
      return;
    }

    let itemEl = null;
    if (selectionUrl) {
      try {
        const url = new URL(selectionUrl, document.baseURI);
        url.searchParams.set("value", key);
        const response = await fetch(url);
        if (response.ok) {
          const parsed = document.createElement("template");
          parsed.innerHTML = await response.text();
          itemEl = parsed.content.querySelector("ui-select-item");
        }
      } catch {
        // Falls back to selecting the key directly
      }
    }

    const value = itemEl?.getAttribute("value") ?? key;
    if (itemEl) {
      const label =
        itemEl.getAttribute("label") ||
        itemEl.querySelector("ui-select-item-text")?.textContent?.trim() ||
        value;
      this.#labels.set(value, label);
      if (list) {
        for (const existing of list.querySelectorAll(
          `ui-select-item[value="${CSS.escape(value)}"]`,
        )) {
          existing.remove();
        }
        list.append(itemEl);
      }
    } else {
      this.#labels.set(value, value);
    }

    this.#loaded = false;
    if (this.#multiple) {
      const current = this.#selectedValues();
      if (!current.includes(value)) {
        select.value = [...current, value];
      }
    } else {
      select.value = value;
    }

    this.#trigger?.focus();
  }
}

customElements.define("admin-lookup-select", AdminLookupSelect);

// Fields whose items depend on other fields. admin-dependent-field names its field, the inputs and labels of the fields it
// depends on, and the URL that renders it again. When one of those fields changes, the fields that depend on it,
// directly or through other dependents, keep their controls under a skeleton while the server renders them again with
// their values cleared, and each replaces its element. The request sends only the values of the fields they depend on;
// a newer change of the same field cancels it, and a failed one leaves the fields as they were.
class AdminDependentField extends HTMLElement {
  get parents() {
    try {
      return JSON.parse(this.getAttribute("parents") ?? "[]");
    } catch {
      return [];
    }
  }
}

customElements.define("admin-dependent-field", AdminDependentField);

const dependentRefreshes = new WeakMap();

// The fields of the form, or of the grid row, that an element is in
function dependentScope(element) {
  return element.closest("tr[data-editing], form") ?? document;
}

// The values an input name posts in a scope, as the form would post them
function postedValues(scope, name) {
  const values = [];
  for (const input of scope.querySelectorAll(`[name="${CSS.escape(name)}"]`)) {
    // A control in a disabled fieldset doesn't post either
    if (
      input.matches(":disabled") ||
      !("value" in input) ||
      input.matches("button, [type='button'], [type='submit']")
    ) {
      continue;
    }

    if (input instanceof HTMLSelectElement) {
      values.push(...[...input.selectedOptions].map((option) => option.value));
    } else if (Array.isArray(input.value)) {
      values.push(...input.value.filter((value) => value != null));
    } else if (
      (!(input.type === "checkbox" || input.type === "radio") || input.checked) &&
      input.value != null
    ) {
      values.push(input.value);
    }
  }

  return values;
}

// The values of the fields a field depends on, as Model.Field, which the server binds to the form's model
function appendParentValues(scope, fields, append) {
  const seen = new Set();
  for (const field of fields) {
    for (const parent of field.parents) {
      if (!seen.has(parent.name)) {
        seen.add(parent.name);
        for (const value of postedValues(scope, parent.name)) {
          append(`Model.${parent.field}`, value);
        }
      }
    }
  }
}

// A lookup's sheet loads its items with the values of the fields they depend on
function dependentSheetUrl(opener, explicitUrl = null) {
  const url = explicitUrl ?? opener.dataset.sheetOpen;
  const field = opener.closest("admin-dependent-field");
  if (!field) {
    return url;
  }

  const resolved = new URL(url, document.baseURI);
  appendParentValues(dependentScope(field), [field], (name, value) =>
    resolved.searchParams.append(name, value),
  );
  return resolved.pathname + resolved.search;
}

// The text a field shows for its value: a select's chosen option, a lookup's selection, or the labels of the checked
// choices
function displayedValue(scope, name) {
  const titles = [];
  for (const input of scope.querySelectorAll(`[name="${CSS.escape(name)}"]`)) {
    if (input.matches(":disabled")) {
      continue;
    }

    if (input instanceof HTMLSelectElement) {
      titles.push(
        ...[...input.selectedOptions]
          .filter((option) => option.value)
          .map((option) => option.text.trim()),
      );
    } else if (input.matches("[data-lookup='value']")) {
      const title = input
        .closest("admin-lookup-sheet-editor")
        ?.querySelector("[data-lookup='selected'] [data-lookup='title']");
      if (input.value && title) {
        titles.push(title.textContent.trim());
      }
    } else if (input.matches("admin-multi-lookup-sheet-editor")) {
      const items = [...input.querySelectorAll("[data-lookup='items'] [data-lookup='item']")];
      const shown = items.length > 0 ? items : [...input.querySelectorAll("[data-lookup='items']")];
      titles.push(
        ...shown.map((item) =>
          (item.querySelector("[data-lookup='title']") ?? item).textContent
            .trim()
            .replace(/\s+/g, " "),
        ),
      );
    } else if (input.matches("ui-segmented-control")) {
      if (input.value) {
        const selected = input.querySelector("ui-segmented-control-item[data-checked]");
        titles.push(selected?.textContent.trim().replace(/\s+/g, " ") ?? input.value);
      }
    } else if (input.matches("ui-select")) {
      const selected = [...input.querySelectorAll("ui-select-item[data-selected]")];
      if (selected.length > 0) {
        titles.push(
          ...selected.map((item) => {
            const label =
              item.getAttribute("label") ||
              item.querySelector("ui-select-item-text")?.textContent ||
              item.textContent;
            return label.trim().replace(/\s+/g, " ");
          }),
        );
      } else if (input.value != null && input.value !== "") {
        const values = Array.isArray(input.value) ? input.value : [input.value];
        const toLabel = typeof input.itemToLabel === "function" ? input.itemToLabel : String;
        titles.push(...values.filter((value) => value != null && value !== "").map(toLabel));
      }
    } else if (input.type === "checkbox" || input.type === "radio") {
      if (input.checked && input.value) {
        titles.push(
          (input.labels?.[0] ?? input.closest("label"))?.textContent.trim() ?? input.value,
        );
      }
    } else if (input.type !== "hidden" && input.value) {
      titles.push(input.value);
    }
  }

  return titles.filter(Boolean).join(", ");
}

// Under a lookup sheet's title: "Filtered by Country: Japan, Star rating: 4"
function showDependentFilter(picker, editor) {
  const field = editor?.closest("admin-dependent-field");
  const description = picker
    .closest("[data-sheet='content']")
    ?.querySelector("[data-lookup='filter']");
  if (!field || !description) {
    return;
  }

  const scope = dependentScope(field);
  const values = field.parents
    .map((parent) => [parent.label, displayedValue(scope, parent.name)])
    .filter(([, value]) => value)
    .map(([label, value]) => `${label}: ${value}`);
  if (values.length > 0) {
    description.textContent = `${description.dataset.prefix} ${values.join(", ")}`;
    description.hidden = false;
  }
}

async function refreshDependents(scope, name) {
  const fields = [...scope.querySelectorAll("admin-dependent-field")];
  const direct = fields.filter((field) => field.parents.some((parent) => parent.name === name));
  if (direct.length === 0) {
    return;
  }

  // The fields that depend on the changed field, and on those in turn
  const names = new Set([name]);
  const affected = new Set();
  let grew = true;
  while (grew) {
    grew = false;
    for (const field of fields) {
      if (!affected.has(field) && field.parents.some((parent) => names.has(parent.name))) {
        affected.add(field);
        names.add(field.getAttribute("field"));
        grew = true;
      }
    }
  }

  let requests = dependentRefreshes.get(scope);
  if (!requests) {
    requests = new Map();
    dependentRefreshes.set(scope, requests);
  }

  requests.get(name)?.abort();
  const request = new AbortController();
  requests.set(name, request);
  for (const field of affected) {
    field.setAttribute("data-dependent", "refreshing");
  }

  const body = new FormData();
  body.set("changed", direct[0].parents.find((parent) => parent.name === name).field);
  const token =
    (scope === document ? document : scope).querySelector(
      "input[name='__RequestVerificationToken']",
    ) ?? document.querySelector("input[name='__RequestVerificationToken']");
  if (token) {
    body.set(token.name, token.value);
  }
  appendParentValues(scope, fields, (key, value) => body.append(key, value));

  try {
    const response = await fetch(direct[0].getAttribute("refresh-url"), {
      method: "POST",
      body,
      signal: request.signal,
    });
    if (!response.ok) {
      throw new Error(`The fields couldn't be refreshed (${response.status}).`);
    }

    const parsed = document.createElement("template");
    parsed.innerHTML = await response.text();
    for (const replacement of parsed.content.querySelectorAll("admin-dependent-field")) {
      const current = [...affected].find(
        (field) => field.getAttribute("field") === replacement.getAttribute("field"),
      );
      if (current?.isConnected) {
        current.replaceWith(replacement);
        window.htmx?.process?.(replacement);
      }
    }
  } catch (error) {
    if (error.name === "AbortError") {
      return;
    }

    window.stellarAdmin?.toast?.warning(
      "The fields that depend on this one couldn't be updated. Try again.",
    );
  } finally {
    if (requests.get(name) === request) {
      requests.delete(name);
      for (const field of affected) {
        field.removeAttribute("data-dependent");
      }
    }
  }
}

// A change of a field that others depend on, whether a native input or an editor that names its field, such as the
// multi-select lookup
document.addEventListener("change", (event) => {
  const target = event.target;
  const name = target instanceof Element ? (target.getAttribute("name") ?? "") : "";
  if (name) {
    refreshDependents(dependentScope(target), name);
  }
});

// ui-segmented-control emits non-bubbling valuechange rather than change
document.addEventListener(
  "valuechange",
  (event) => {
    const target = event.target;
    if (!(target instanceof Element) || !target.matches("ui-segmented-control")) {
      return;
    }

    const name = target.getAttribute("name") ?? "";
    if (!name || event.detail?.reason === "reset" || event.detail?.reason === "restore") {
      return;
    }

    queueMicrotask(() => {
      if (!event.defaultPrevented && target.isConnected) {
        refreshDependents(dependentScope(target), name);
      }
    });
  },
  { capture: true },
);
