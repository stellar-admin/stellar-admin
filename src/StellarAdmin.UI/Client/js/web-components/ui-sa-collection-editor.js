import {
  announce,
  bindDrag,
  createAutoScroll,
  createChange,
  definePrimitive,
  dragThreshold,
  keepFocus,
  prepareAnnouncements,
} from "@ui-sdk/core";
import { createParts, wrappedButton } from "@ui-sdk/web";

/** @typedef {HTMLInputElement | HTMLSelectElement} Control */
/** @typedef {{ key: string; value: string }} DictionaryEntry */
/** @typedef {"input" | "add" | "remove" | "reorder" | "paste" | "drop-blank" | "imperative"} CollectionEditorChangeReason */
/** @typedef {import("@ui-sdk/core").ChangeSource} ChangeSource */
/** @typedef {import("@ui-sdk/core").ChangeDetails<CollectionEditorChangeReason>} CollectionEditorChangeDetails */

/**
 * @typedef {{
 *   name?: string;
 *   minItems?: number;
 *   maxItems?: number;
 *   numbered?: boolean;
 *   disabled?: boolean;
 *   readOnly?: boolean;
 *   texts?: Record<string, string>;
 *   onValueChange?: (value: unknown, details: CollectionEditorChangeDetails) => void;
 * }} DictionaryEditorOptions
 */

/**
 * @typedef {DictionaryEditorOptions & {
 *   sortable?: boolean;
 *   unique?: boolean;
 * }} ListEditorOptions
 */

/** @typedef {ListEditorOptions} CollectionEditorOptions */

/**
 * @typedef {{
 *   value: unknown[];
 *   count: number;
 *   empty: boolean;
 *   full: boolean;
 *   reordering: boolean;
 *   disabled: boolean;
 *   formDisabled: boolean;
 *   readOnly: boolean;
 *   numbered: boolean;
 *   sortable: boolean;
 *   unique: boolean;
 * }} CollectionEditorState
 */

/**
 * @typedef {{
 *   reason?: CollectionEditorChangeReason;
 *   event?: Event;
 *   source?: ChangeSource;
 * }} CollectionEditorChangeOptions
 */

/**
 * @typedef {CollectionEditorChangeOptions & {
 *   after?: HTMLElement | null;
 *   focus?: boolean;
 * }} CollectionEditorAddOptions
 */

const SLIDE = { duration: 150, easing: "cubic-bezier(0.2, 0, 0, 1)" };
const SCROLL_EDGE = 48;
const SCROLL_SPEED = 12;
let nextErrorId = 0;

/** @returns {boolean} */
const prefersReducedMotion = () =>
  typeof window !== "undefined" &&
  typeof window.matchMedia === "function" &&
  window.matchMedia("(prefers-reduced-motion: reduce)").matches;

/**
 * @param {string | null} raw
 * @returns {Record<string, string> | undefined}
 */
function parseTexts(raw) {
  if (!raw) return undefined;
  try {
    const parsed = JSON.parse(raw);
    return parsed && typeof parsed === "object" ? parsed : undefined;
  } catch {
    return undefined;
  }
}

/** @param {HTMLInputElement} input */
function applyCasing(input) {
  const casing = input.dataset.casing;
  if (!casing) return;

  const value =
    casing === "upper" ? input.value.toLocaleUpperCase() : input.value.toLocaleLowerCase();
  if (value !== input.value) {
    const { selectionStart, selectionEnd } = input;
    input.value = value;
    input.setSelectionRange(selectionStart, selectionEnd);
  }
}

// Focuses the first invalid control a submit reports in the editors, once every invalid event of
// the submit has fired (a microtask would run after each one), unless an earlier control in the
// form is invalid and has the browser's message.
/** @type {HTMLElement[]} */
let claims = [];

/** @param {HTMLElement} element */
function claimFocus(element) {
  claims.push(element);
  if (claims.length > 1) return;

  setTimeout(() => {
    const [first] = claims;
    claims = [];
    const form = first.closest("form");
    const earlier = form
      ? [...form.querySelectorAll(":invalid")].find(
          (candidate) =>
            !candidate.closest("ui-sa-list-editor, ui-sa-dictionary-editor") &&
            candidate.compareDocumentPosition(first) & Node.DOCUMENT_POSITION_FOLLOWING,
        )
      : null;
    if (!earlier) {
      first.focus();
    }
  });
}

/**
 * Builds a plain-DOM visual copy of a row for the floating drag ghost so live input/select values
 * are preserved without instantiating detached custom elements inside `document.body`.
 * @param {HTMLElement} row
 * @param {Control[]} liveControls
 * @returns {HTMLElement}
 */
function cloneRowForGhost(row, liveControls) {
  const copy = document.createElement("div");
  copy.className = row.className;

  for (const child of row.children) {
    if (child.classList.contains("sa-collection-editor-item-error")) continue;
    const cloned = /** @type {HTMLElement} */ (child.cloneNode(true));
    // Unwrap custom element tags inside the clone so they don't register without an owner.
    for (const custom of cloned.querySelectorAll(
      "ui-sa-list-editor-handle, ui-sa-list-editor-remove, ui-sa-dictionary-editor-remove",
    )) {
      const replacement = document.createElement("span");
      replacement.style.display = "contents";
      replacement.append(...custom.childNodes);
      custom.replaceWith(replacement);
    }
    copy.append(cloned);
  }

  const copyControls = [...copy.querySelectorAll("[data-part]")].filter(
    (el) => el instanceof HTMLInputElement || el instanceof HTMLSelectElement,
  );
  copyControls.forEach((control, index) => {
    if (liveControls[index]) {
      control.value = liveControls[index].value;
    }
    control.removeAttribute("name");
    control.tabIndex = -1;
  });

  return copy;
}

/**
 * Builds the initial state for either `"list"` or `"dictionary"`.
 * @param {CollectionEditorOptions} options
 * @param {"list" | "dictionary"} kind
 * @returns {CollectionEditorState}
 */
function createInitialState(options, kind) {
  const isDictionary = kind === "dictionary";
  const disabled = Boolean(options.disabled);
  const readOnly = !disabled && Boolean(options.readOnly);
  return {
    value: [],
    count: 0,
    empty: true,
    full: false,
    reordering: false,
    disabled,
    formDisabled: false,
    readOnly,
    numbered: Boolean(options.numbered),
    sortable: !isDictionary && !readOnly && Boolean(options.sortable),
    unique: isDictionary || Boolean(options.unique),
  };
}

/**
 * Syncs reactive options onto state for either `"list"` or `"dictionary"`.
 * @param {CollectionEditorOptions} options
 * @param {"list" | "dictionary"} kind
 * @returns {Partial<CollectionEditorState>}
 */
function syncEditorState(options, kind) {
  const isDictionary = kind === "dictionary";
  const disabled = Boolean(options.disabled);
  const readOnly = !disabled && Boolean(options.readOnly);
  return {
    disabled,
    readOnly,
    numbered: Boolean(options.numbered),
    sortable: !isDictionary && !readOnly && Boolean(options.sortable),
    unique: isDictionary || Boolean(options.unique),
  };
}

/**
 * Creates the shared controller API for either `"list"` or `"dictionary"`.
 * @param {import("@ui-sdk/core").PrimitiveContext<CollectionEditorOptions, CollectionEditorState, any>} context
 * @param {"list" | "dictionary"} kind
 */
function createCollectionEditorApi(context, kind) {
  const isDictionary = kind === "dictionary";
  const prefix = isDictionary ? "ui-sa-dictionary-editor" : "ui-sa-list-editor";
  const itemTag = `${prefix}-item`;
  const itemsTag = `${prefix}-items`;
  const handleTag = `${prefix}-handle`;

  const { store, options, onDestroy } = context;
  const change = createChange(context);

  /** @type {HTMLElement | null} */
  let rootEl = null;
  /** @type {HTMLElement | null} */
  let itemsEl = null;
  /** @type {HTMLButtonElement | null} */
  let addButtonEl = null;
  /** @type {HTMLElement | null} */
  let countEl = null;
  /** @type {HTMLInputElement | null} */
  let validityInput = null;
  /** @type {WeakSet<Control>} */
  const shown = new WeakSet();
  let countShown = false;
  /** @type {Set<string>} */
  let disabledKeys = new Set();
  /** @type {(() => void) | null} */
  let deferred = null;
  /** @type {(() => void) | null} */
  let cancelActiveDrag = null;

  /** @returns {Record<string, string>} */
  const getTexts = () => {
    const fromOption = options().texts;
    if (fromOption && typeof fromOption === "object") return fromOption;
    return parseTexts(rootEl?.dataset.texts ?? null) ?? {};
  };

  /**
   * @param {string} key
   * @param {Record<string, string>} [values]
   */
  const text = (key, values = {}) =>
    Object.entries(values).reduce(
      (result, [name, value]) => result.replaceAll(`{${name}}`, value),
      getTexts()[key] ?? "",
    );

  const getName = () => options().name ?? rootEl?.dataset.name ?? "";

  const getMinItems = () => {
    const value = options().minItems;
    return typeof value === "number" && Number.isFinite(value) && value > 0 ? value : 0;
  };

  const getMaxItems = () => {
    const value = options().maxItems;
    return typeof value === "number" && Number.isFinite(value) && value >= 0 ? value : Infinity;
  };

  const isDisabled = () => {
    const state = store.get();
    return state.disabled || state.formDisabled || Boolean(rootEl?.matches(":disabled"));
  };

  const isReadOnly = () => !isDisabled() && store.get().readOnly;

  const isSortable = () => !isDictionary && !isReadOnly() && store.get().sortable;

  const isUnique = () => isDictionary || store.get().unique;

  /** @returns {HTMLElement | null} */
  const getItemsEl = () => {
    if (itemsEl?.isConnected) return itemsEl;
    return (
      /** @type {HTMLElement | null} */ (
        rootEl?.querySelector(`:scope > ${itemsTag}`) ??
        rootEl?.querySelector(":scope > .sa-collection-editor-items") ??
        null
      )
    );
  };

  /** @returns {HTMLElement[]} */
  const rows = () => {
    const list = getItemsEl();
    if (!list) return [];
    return /** @type {HTMLElement[]} */ ([...list.children]);
  };

  /** @returns {HTMLTemplateElement | null} */
  const template = () =>
    /** @type {HTMLTemplateElement | null} */ (rootEl?.querySelector(":scope > template") ?? null);

  /** @param {Element} row @returns {Control[]} */
  const controlsOf = (row) =>
    [...row.querySelectorAll("[data-part]")].filter(
      (element) => element instanceof HTMLInputElement || element instanceof HTMLSelectElement,
    );

  /** @param {Element} row @param {string} part */
  const controlOf = (row, part) => controlsOf(row).find((control) => control.dataset.part === part);

  /** @param {Element} row */
  const isBlank = (row) => controlsOf(row).every((control) => control.value.trim() === "");

  /** @param {EventTarget | null} target @returns {HTMLElement | null} */
  const rowOf = (target) => {
    const list = getItemsEl();
    if (!list || !(target instanceof Element)) return null;
    const row = target.closest(`${itemTag}, .sa-collection-editor-item`);
    return row instanceof HTMLElement && row.parentElement === list ? row : null;
  };

  /** @returns {HTMLButtonElement | null} */
  const getAddButton = () => {
    const inside = rootEl?.querySelector(".sa-collection-editor-add");
    if (inside instanceof HTMLButtonElement) return inside;
    return addButtonEl?.isConnected ? addButtonEl : null;
  };

  /** @returns {unknown[]} */
  const readValue = () => {
    if (isDictionary) {
      return rows().map((row) => ({
        key: controlOf(row, "key")?.value ?? "",
        value: controlOf(row, "value")?.value ?? "",
      }));
    }
    return rows().map((row) => controlOf(row, "value")?.value ?? "");
  };

  /** @returns {Record<string, string>} */
  const toObject = () => {
    /** @type {Record<string, string>} */
    const result = {};
    if (!isDictionary) return result;
    for (const entry of /** @type {DictionaryEntry[]} */ (readValue())) {
      if (entry.key.trim() !== "") {
        result[entry.key] = entry.value;
      }
    }
    return result;
  };

  /**
   * @param {HTMLElement} row
   * @param {string} [part]
   * @param {boolean} [end]
   */
  const focusRow = (row, part, end = true) => {
    const control = (part && controlOf(row, part)) || controlsOf(row)[0];
    if (!control) return;

    control.focus();
    if (end && control instanceof HTMLInputElement && control.type === "text") {
      control.setSelectionRange(control.value.length, control.value.length);
    }
  };

  /**
   * @param {HTMLElement} row
   * @param {string} part
   * @param {string} raw
   */
  const fillControl = (row, part, raw) => {
    const control = controlOf(row, part);
    const value = raw.trim();
    if (control instanceof HTMLSelectElement) {
      const lower = value.toLocaleLowerCase();
      const option = [...control.options].find(
        (opt) =>
          opt.value !== "" &&
          (opt.value.toLocaleLowerCase() === lower || opt.text.toLocaleLowerCase() === lower),
      );
      control.value = option?.value ?? "";
    } else if (control) {
      control.value = value;
      applyCasing(control);
    }
  };

  /** @param {Control} control */
  const comparable = (control) => {
    const value = control.value.trim();
    if (control instanceof HTMLInputElement && control.type === "number") {
      return value === "" ? "" : String(Number(value));
    }
    return control instanceof HTMLSelectElement ? value : value.toLocaleLowerCase();
  };

  /** @param {Control} control */
  const displayOf = (control) =>
    control instanceof HTMLSelectElement
      ? (control.selectedOptions[0]?.text ?? control.value)
      : control.value.trim();

  /** @param {Control} control */
  const messageOf = (control) =>
    control.validity.patternMismatch && control.dataset.patternMessage
      ? control.dataset.patternMessage
      : control.validationMessage;

  /** @returns {HTMLElement | null} */
  const fieldError = () => {
    const ids = (rootEl?.getAttribute("aria-describedby") ?? "").split(/\s+/).filter(Boolean);
    return (
      ids
        .map((id) => document.getElementById(id))
        .find((element) => element?.dataset.slot === "field-error") ?? null
    );
  };

  const ensureValidityInput = () => {
    if (!rootEl || isReadOnly()) return null;
    if (validityInput?.isConnected) return validityInput;
    const input = document.createElement("input");
    input.type = "text";
    input.tabIndex = -1;
    input.setAttribute("aria-hidden", "true");
    input.className = "sa-collection-editor-validity";
    input.dataset.saValidity = "";
    input.disabled = isDisabled();
    rootEl.append(input);
    validityInput = input;
    return input;
  };

  /** @param {HTMLElement[]} currentRows */
  const disableUsedKeys = (currentRows) => {
    const selects = currentRows
      .map((row) => controlOf(row, "key"))
      .filter((control) => control instanceof HTMLSelectElement);
    if (selects.length === 0) return;

    const used = selects.map((select) => select.value);
    selects.forEach((select, index) => {
      for (const option of select.options) {
        option.disabled =
          option.value !== "" &&
          (disabledKeys.has(option.value) ||
            used.some((value, other) => other !== index && value === option.value));
      }
    });
  };

  /** @param {HTMLElement[]} currentRows */
  const validateRows = (currentRows) => {
    const filled = currentRows.filter((row) => !isBlank(row));
    for (const row of currentRows) {
      for (const control of controlsOf(row)) {
        control.setCustomValidity("");
      }
    }

    if (isDictionary) {
      for (const row of filled) {
        for (const part of ["key", "value"]) {
          const control = controlOf(row, part);
          if (control && control.validity.valid && control.value.trim() === "") {
            control.setCustomValidity(text(`${part}Required`));
          }
        }
      }
    }

    if (isUnique()) {
      const part = isDictionary ? "key" : "value";
      const seen = new Set();
      for (const row of filled) {
        const control = controlOf(row, part);
        const value = control ? comparable(control) : "";
        if (!control || value === "") continue;

        if (seen.has(value) && control.validity.valid) {
          control.setCustomValidity(text("duplicate", { value: displayOf(control) }));
        }
        seen.add(value);
      }
    }

    const min = getMinItems();
    const minMessage = getTexts().minItems;
    if (min > 0 && minMessage) {
      const proxy = ensureValidityInput();
      if (proxy) {
        proxy.disabled = isDisabled();
        proxy.setCustomValidity(filled.length < min ? minMessage : "");
      }
    } else if (validityInput) {
      validityInput.setCustomValidity("");
    }
  };

  /** @param {HTMLElement} row */
  const showRowError = (row) => {
    const controls = controlsOf(row);
    if (!controls.some((control) => shown.has(control))) return;

    const failing = controls.filter((control) => shown.has(control) && !control.validity.valid);
    let error = /** @type {HTMLElement | null} */ (
      row.querySelector(".sa-collection-editor-item-error")
    );
    if (failing.length === 0) {
      error?.remove();
      row.removeAttribute("data-invalid");
      for (const control of controls) {
        control.removeAttribute("aria-invalid");
        control.removeAttribute("aria-describedby");
      }
      return;
    }

    if (!error) {
      error = document.createElement("p");
      error.className = "sa-collection-editor-item-error";
      error.dataset.slot = "collection-editor-item-error";
      error.id = `${rootEl?.id || context.id}-e${++nextErrorId}-error`;
      row.append(error);
    }

    error.textContent = messageOf(failing[0]);
    row.setAttribute("data-invalid", "true");
    for (const control of controls) {
      if (failing.includes(control)) {
        control.setAttribute("aria-invalid", "true");
        control.setAttribute("aria-describedby", error.id);
      } else {
        control.removeAttribute("aria-invalid");
        control.removeAttribute("aria-describedby");
      }
    }
  };

  const showCount = () => {
    if (!countShown || !rootEl) return;

    const element = fieldError();
    const message =
      validityInput && !validityInput.validity.valid ? validityInput.validationMessage : "";
    if (message) {
      rootEl.setAttribute("aria-invalid", "true");
    } else {
      rootEl.removeAttribute("aria-invalid");
    }

    rootEl.closest('[data-slot="field"]')?.toggleAttribute("data-invalid", message !== "");
    if (element) {
      element.textContent = message;
      element.classList.toggle("field-validation-error", message !== "");
      element.classList.toggle("field-validation-valid", message === "");
    }

    if (!message) {
      countShown = false;
    }
  };

  /**
   * @param {HTMLElement} row
   * @param {Control[]} [controls]
   */
  const revealRow = (row, controls = controlsOf(row)) => {
    controls.forEach((control) => shown.add(control));
    showRowError(row);
  };

  /**
   * Syncs MVC indexed names, aria labels, row numbers, disabled keys, count badge, validation,
   * and primitive state from the current DOM rows.
   */
  const syncAll = () => {
    if (!rootEl || isReadOnly()) return;

    const currentRows = rows();
    const name = getName();
    const disabled = isDisabled();

    currentRows.forEach((row, index) => {
      const n = String(index + 1);
      for (const control of controlsOf(row)) {
        const part = control.dataset.part ?? "value";
        control.name = isDictionary
          ? `${name}[${index}].${part === "key" ? "Key" : "Value"}`
          : `${name}[${index}]`;
        control.setAttribute("aria-label", text(part, { n }));
        control.disabled = disabled;
      }

      const number = row.querySelector(".sa-collection-editor-number");
      if (number) number.textContent = n;

      row
        .querySelector(".sa-collection-editor-handle")
        ?.setAttribute("aria-label", text("move", { n }));
      row
        .querySelector(".sa-collection-editor-remove")
        ?.setAttribute("aria-label", text("remove", { n }));
    });

    const count = currentRows.length;
    const empty = count === 0;
    const full = count >= getMaxItems();

    const countNode = countEl?.isConnected
      ? countEl
      : /** @type {HTMLElement | null} */ (rootEl.querySelector(".sa-collection-editor-count"));
    if (countNode) {
      countNode.textContent = text("count", { count: String(count) });
    }

    disableUsedKeys(currentRows);
    validateRows(currentRows);
    currentRows.forEach((row) => showRowError(row));
    showCount();

    store.set({
      value: readValue(),
      count,
      empty,
      full,
    });
  };

  const dispatchNativeChange = () => {
    rootEl?.dispatchEvent(new Event("change", { bubbles: true }));
  };

  /**
   * Emits `valuechange` via `createChange` and optionally dispatches a bubbling native `change`.
   * @param {unknown[]} nextValue
   * @param {CollectionEditorChangeReason} reason
   * @param {CollectionEditorChangeOptions} [opts]
   * @param {boolean} [emitNativeChange]
   */
  const commitValue = (nextValue, reason, opts, emitNativeChange = false) => {
    const accepted = change("value", nextValue, {
      reason: opts?.reason ?? reason,
      event: opts?.event,
      source: opts?.source,
    });
    if (accepted && emitNativeChange) {
      dispatchNativeChange();
    }
    return accepted;
  };

  /**
   * Inserts a blank cloned row after `after` (or at the end), without updating state yet.
   * @param {HTMLElement | null} [after]
   * @returns {HTMLElement | null}
   */
  const insertBlankRow = (after = null) => {
    const tpl = template();
    const list = getItemsEl();
    if (!tpl || !list || rows().length >= getMaxItems()) return null;

    const row = /** @type {HTMLElement | null} */ (tpl.content.firstElementChild?.cloneNode(true));
    if (!row) return null;

    if (after) {
      after.after(row);
    } else {
      list.append(row);
    }
    return row;
  };

  /**
   * Adds a new row (optionally prefilled), emitting cancelable `valuechange`.
   * @param {string | DictionaryEntry} [first]
   * @param {string | CollectionEditorAddOptions} [second]
   * @param {CollectionEditorAddOptions} [third]
   */
  const addRow = (first, second, third) => {
    if (isDisabled() || isReadOnly()) return false;
    const currentRows = rows();
    if (currentRows.length >= getMaxItems() || !template()) return false;

    /** @type {string} */
    let keyVal = "";
    /** @type {string} */
    let valueVal = "";
    /** @type {CollectionEditorAddOptions} */
    let opts = {};

    if (isDictionary) {
      if (first && typeof first === "object") {
        keyVal = first.key ?? "";
        valueVal = first.value ?? "";
        opts = typeof second === "object" && second ? second : {};
      } else {
        keyVal = typeof first === "string" ? first : "";
        if (typeof second === "string") {
          valueVal = second;
          opts = third ?? {};
        } else {
          opts = typeof second === "object" && second ? second : {};
        }
      }
    } else {
      valueVal = typeof first === "string" ? first : "";
      opts = typeof second === "object" && second ? second : {};
    }

    const after = opts.after ?? null;
    const insertIndex = after ? currentRows.indexOf(after) + 1 : currentRows.length;
    const preview = [...readValue()];
    preview.splice(insertIndex, 0, isDictionary ? { key: keyVal, value: valueVal } : valueVal);

    if (!commitValue(preview, opts.reason ?? "add", opts, false)) return false;

    const row = insertBlankRow(after);
    if (!row) return false;

    if (isDictionary) {
      if (keyVal) fillControl(row, "key", keyVal);
      if (valueVal) fillControl(row, "value", valueVal);
    } else if (valueVal) {
      fillControl(row, "value", valueVal);
    }

    syncAll();
    dispatchNativeChange();

    if (opts.focus !== false) {
      focusRow(row);
    }
    return true;
  };

  /**
   * Removes the row at `index` (or a specific row element).
   * @param {number | HTMLElement} indexOrRow
   * @param {CollectionEditorChangeOptions & { discard?: boolean; focus?: boolean }} [opts]
   */
  const removeRow = (indexOrRow, opts = {}) => {
    if (isDisabled() || isReadOnly()) return false;
    const currentRows = rows();
    const index = typeof indexOrRow === "number" ? indexOrRow : currentRows.indexOf(indexOrRow);
    if (index < 0 || index >= currentRows.length) return false;

    const row = currentRows[index];
    const preview = [...readValue()];
    preview.splice(index, 1);

    if (!commitValue(preview, opts.reason ?? "remove", opts, false)) return false;

    const activeEl = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const part = opts.discard ? "value" : (activeEl?.dataset.part ?? "value");
    const previous = /** @type {HTMLElement | null} */ (row.previousElementSibling);
    const next = /** @type {HTMLElement | null} */ (row.nextElementSibling);

    row.remove();
    syncAll();
    dispatchNativeChange();

    if (opts.focus !== false) {
      const target = opts.discard ? (previous ?? next) : (next ?? previous);
      if (target) {
        focusRow(target, part);
      } else {
        getAddButton()?.focus();
      }
    }
    return true;
  };

  /** @param {HTMLElement} [skip] */
  const measure = (skip) =>
    new Map(
      rows()
        .filter((row) => row !== skip)
        .map((row) => [row, row.getBoundingClientRect().top]),
    );

  /**
   * @param {Map<HTMLElement, number>} before
   * @param {HTMLElement} [skip]
   */
  const slide = (before, skip) => {
    if (prefersReducedMotion()) return;

    for (const row of rows()) {
      const from = before.get(row);
      const offset =
        row === skip || from === undefined ? 0 : from - row.getBoundingClientRect().top;
      if (offset) {
        row.animate([{ transform: `translateY(${offset}px)` }, { transform: "none" }], SLIDE);
      }
    }
  };

  /**
   * Announces a completed move to screen readers.
   * @param {number} position 1-based new position
   * @param {number} total total row count
   */
  const announceMove = (position, total) => {
    const message = getTexts().moved
      ? text("moved", { position: String(position), total: String(total) })
      : `Moved item to position ${position} of ${total}.`;
    announce(message, { doc: rootEl?.ownerDocument });
  };

  /**
   * Moves the row at `fromIndex` to `toIndex`.
   * @param {number} fromIndex
   * @param {number} toIndex
   * @param {CollectionEditorChangeOptions & { restoreFocus?: HTMLElement | null }} [opts]
   */
  const moveRow = (fromIndex, toIndex, opts = {}) => {
    if (!isSortable() || isDisabled()) return false;
    const currentRows = rows();
    if (
      fromIndex < 0 ||
      fromIndex >= currentRows.length ||
      toIndex < 0 ||
      toIndex >= currentRows.length ||
      fromIndex === toIndex
    ) {
      return false;
    }

    const preview = [...readValue()];
    const [moved] = preview.splice(fromIndex, 1);
    preview.splice(toIndex, 0, moved);

    if (!commitValue(preview, opts.reason ?? "reorder", opts, false)) return false;

    const row = currentRows[fromIndex];
    const before = measure();
    const target = currentRows[toIndex];
    if (toIndex < fromIndex) {
      target.before(row);
    } else {
      target.after(row);
    }

    syncAll();
    slide(before);
    dispatchNativeChange();
    announceMove(toIndex + 1, currentRows.length);

    if (opts.restoreFocus) {
      const targetFocus = opts.restoreFocus;
      keepFocus(() => (targetFocus.isConnected ? targetFocus : undefined));
    }
    return true;
  };

  /**
   * Replaces all rows programmatically.
   * @param {unknown[]} nextValues
   * @param {CollectionEditorChangeOptions} [opts]
   */
  const setValue = (nextValues, opts = {}) => {
    if (!Array.isArray(nextValues) || !rootEl || isReadOnly()) return false;
    const limit = getMaxItems();
    const normalized = nextValues.slice(0, limit).map((entry) => {
      if (isDictionary) {
        const pair = /** @type {Partial<DictionaryEntry> | null} */ (
          entry && typeof entry === "object" ? entry : null
        );
        return {
          key: String(pair?.key ?? ""),
          value: String(pair?.value ?? ""),
        };
      }
      return String(entry ?? "");
    });

    if (!commitValue(normalized, opts.reason ?? "imperative", opts, false)) return false;

    const list = getItemsEl();
    if (!list) return false;
    list.replaceChildren();

    for (const entry of normalized) {
      const row = insertBlankRow();
      if (!row) break;
      if (isDictionary) {
        const pair = /** @type {DictionaryEntry} */ (entry);
        if (pair.key) fillControl(row, "key", pair.key);
        if (pair.value) fillControl(row, "value", pair.value);
      } else {
        const str = /** @type {string} */ (entry);
        if (str) fillControl(row, "value", str);
      }
    }

    syncAll();
    dispatchNativeChange();
    return true;
  };

  /** @param {CollectionEditorChangeOptions} [opts] */
  const clear = (opts = {}) => setValue([], { reason: "imperative", ...opts });

  /**
   * Drops rows left blank so they don't post on form submit.
   */
  const dropBlankRows = () => {
    if (isReadOnly()) return;
    const blank = rows().filter((row) => isBlank(row));
    if (blank.length === 0) return;

    blank.forEach((row) => row.remove());
    syncAll();
    commitValue(readValue(), "drop-blank", undefined, false);
  };

  const validate = () => {
    const currentRows = rows();
    validateRows(currentRows);
    for (const row of currentRows) {
      revealRow(row);
    }
    if (validityInput && !validityInput.validity.valid) {
      countShown = true;
      showCount();
    }
    const rowsValid = currentRows.every((row) =>
      controlsOf(row).every((control) => control.validity.valid),
    );
    const countValid = !validityInput || validityInput.validity.valid;
    return rowsValid && countValid;
  };

  /**
   * @param {number} [index]
   * @param {string} [part]
   */
  const focus = (index = 0, part) => {
    const currentRows = rows();
    const row = currentRows[index];
    if (row) {
      focusRow(row, part);
    } else {
      getAddButton()?.focus();
    }
  };

  /**
   * Starts a pointer drag from a row's drag handle using `@ui-sdk/core`'s `bindDrag` and
   * `createAutoScroll`.
   * @param {HTMLElement} handle
   * @param {PointerEvent} downEvent
   */
  const startHandleDrag = (handle, downEvent) => {
    if (!isSortable() || isDisabled() || downEvent.button !== 0) return;
    const row = rowOf(handle);
    const list = getItemsEl();
    if (!row || !list || !rootEl) return;

    cancelActiveDrag?.();

    /** @type {HTMLElement | null} */
    let ghost = null;
    let border = 0;
    let offsetY = 0;
    let lastY = downEvent.clientY;
    let fromIndex = -1;
    /** @type {HTMLElement[]} */
    let originalOrder = [];
    /** @type {ReturnType<typeof createAutoScroll> | null} */
    let autoScroll = null;

    /** @param {number} clientY */
    const reorderAt = (clientY) => {
      const others = rows().filter((candidate) => candidate !== row);
      const next =
        others.find((candidate) => {
          const box = candidate.getBoundingClientRect();
          return clientY < box.top + box.height / 2;
        }) ?? null;
      if (next !== row.nextElementSibling) {
        const before = measure(row);
        list.insertBefore(row, next);
        slide(before, row);
      }
    };

    const cleanup = bindDrag(handle, downEvent, {
      threshold: dragThreshold,
      cancelOnEscape: true,
      onStart: () => {
        if (!rootEl || !row.isConnected) return false;

        const box = row.getBoundingClientRect();
        border = parseFloat(getComputedStyle(rootEl).borderLeftWidth) || 0;
        offsetY = downEvent.clientY - box.top + border;
        originalOrder = rows();
        fromIndex = originalOrder.indexOf(row);

        ghost = document.createElement("div");
        ghost.className = "sa-collection-editor sa-collection-editor-ghost";
        ghost.setAttribute("aria-hidden", "true");
        for (const attr of ["data-kind", "data-numbered", "data-sortable"]) {
          const attrVal = rootEl.getAttribute(attr);
          if (attrVal !== null) ghost.setAttribute(attr, attrVal);
        }

        ghost.style.left = `${box.left - border}px`;
        ghost.style.top = `${box.top - border}px`;
        ghost.style.width = `${box.width + 2 * border}px`;

        const ghostList = document.createElement("div");
        ghostList.className = "sa-collection-editor-items";
        ghostList.append(cloneRowForGhost(row, controlsOf(row)));
        ghost.append(ghostList);
        document.body.append(ghost);

        row.setAttribute("data-dragging", "");
        store.set({ reordering: true });

        autoScroll = createAutoScroll({
          edge: SCROLL_EDGE,
          speed: SCROLL_SPEED,
          ignore: () => ghost,
          onScroll: () => reorderAt(lastY),
        });
        return true;
      },
      onMove: ({ x, y }) => {
        lastY = y;
        if (ghost) {
          ghost.style.top = `${y - offsetY}px`;
        }
        reorderAt(y);
        autoScroll?.update(x, y);
      },
      onEnd: (endEvent, canceled) => {
        cancelActiveDrag = null;
        autoScroll?.stop();
        autoScroll = null;
        store.set({ reordering: false });

        if (!ghost) return;

        const toIndex = rows().indexOf(row);
        const moved = !canceled && fromIndex !== -1 && toIndex !== -1 && toIndex !== fromIndex;
        let shouldRevert = canceled;

        if (moved) {
          const accepted = commitValue(readValue(), "reorder", { event: endEvent }, false);
          if (!accepted) {
            shouldRevert = true;
          }
        }

        if (shouldRevert && originalOrder.length > 0) {
          const before = measure(row);
          list.append(...originalOrder);
          slide(before, row);
        }

        const activeGhost = ghost;
        ghost = null;

        const finish = () => {
          activeGhost.remove();
          row.removeAttribute("data-dragging");
          syncAll();
          if (moved && !shouldRevert) {
            dispatchNativeChange();
            announceMove(toIndex + 1, rows().length);
          }
          keepFocus(() => (handle.isConnected ? handle : undefined));
        };

        if (prefersReducedMotion() || !rootEl?.isConnected) {
          finish();
          return;
        }

        const top = `${row.getBoundingClientRect().top - border}px`;
        activeGhost.animate([{ top: activeGhost.style.top }, { top }], SLIDE).onfinish = finish;
        activeGhost.style.top = top;
      },
    });

    cancelActiveDrag = () => {
      cleanup();
      autoScroll?.stop();
      autoScroll = null;
      ghost?.remove();
      ghost = null;
      row.removeAttribute("data-dragging");
      store.set({ reordering: false });
      cancelActiveDrag = null;
    };
  };

  /** @param {Event} event */
  const onInput = (event) => {
    if (isReadOnly()) return;
    const control = /** @type {Control} */ (event.target);
    const row = rowOf(control);
    if (!row || control instanceof HTMLSelectElement) return;

    if (!row.hasAttribute("data-invalid")) {
      controlsOf(row).forEach((part) => shown.delete(part));
    }

    applyCasing(/** @type {HTMLInputElement} */ (control));
    syncAll();
    commitValue(readValue(), "input", { event }, false);
  };

  /** @param {Event} event */
  const onChange = (event) => {
    if (isReadOnly()) return;
    const control = event.target;
    const row = rowOf(control);
    if (!row || !(control instanceof HTMLSelectElement)) return;

    shown.add(control);
    syncAll();
    commitValue(readValue(), "input", { event }, false);
  };

  /** @param {FocusEvent} event */
  const onFocusOut = (event) => {
    if (isReadOnly()) return;
    const row = rowOf(event.target);
    if (!row || !(event.target instanceof HTMLElement) || !event.target.dataset.part) return;

    const leaving = rowOf(event.relatedTarget) !== row;
    const targets = leaving ? controlsOf(row) : [/** @type {Control} */ (event.target)];
    const reveal = () => {
      if (row.isConnected) {
        validateRows(rows());
        revealRow(row, targets);
      }
    };

    if (deferred) {
      deferred = reveal;
    } else {
      reveal();
    }
  };

  /** @param {KeyboardEvent} event */
  const onKeyDown = (event) => {
    if (isReadOnly() || isDisabled()) return;
    const target = /** @type {HTMLElement} */ (event.target);
    const row = rowOf(target);
    if (!row) return;

    // Handle keydown is owned by the handle slot; ignore handle events here.
    if (target.closest(handleTag) || target.classList.contains("sa-collection-editor-handle")) {
      return;
    }

    const part = target.dataset.part;
    if (!part) return;

    const select = target instanceof HTMLSelectElement;
    const input = /** @type {HTMLInputElement} */ (target);

    if (event.altKey && (event.key === "ArrowUp" || event.key === "ArrowDown")) {
      if (isSortable()) {
        event.preventDefault();
        const currentRows = rows();
        const index = currentRows.indexOf(row);
        const nextIndex = index + (event.key === "ArrowUp" ? -1 : 1);
        moveRow(index, nextIndex, { event, restoreFocus: target });
      }
    } else if (event.key === "Enter" && !select) {
      event.preventDefault();
      if (isDictionary && part === "key") {
        focusRow(row, "value");
        return;
      }

      const next = /** @type {HTMLElement | null} */ (row.nextElementSibling);
      if (next) {
        focusRow(next, isDictionary ? "key" : "value");
        return;
      }

      if (isBlank(row)) return;

      revealRow(row);
      addRow(undefined, { after: row, event, reason: "add" });
    } else if (event.key === "Backspace" && !select && isBlank(row)) {
      if (input.type === "number" || input.selectionStart === 0) {
        event.preventDefault();
        removeRow(row, { discard: true, event, reason: "remove" });
      }
    } else if (event.key === "Escape" && isBlank(row)) {
      event.preventDefault();
      event.stopPropagation();
      removeRow(row, { discard: true, event, reason: "remove" });
    } else if ((event.key === "ArrowUp" || event.key === "ArrowDown") && input.type === "text") {
      const sibling = event.key === "ArrowUp" ? row.previousElementSibling : row.nextElementSibling;
      if (sibling instanceof HTMLElement) {
        event.preventDefault();
        focusRow(sibling, part);
      }
    }
  };

  /** @param {ClipboardEvent} event */
  const onPaste = (event) => {
    if (isReadOnly() || isDisabled()) return;
    const control = /** @type {HTMLElement} */ (event.target);
    const row = rowOf(control);
    if (!row || !control.dataset.part) return;

    const lines = (event.clipboardData?.getData("text") ?? "")
      .split(/\r?\n/)
      .map((line) => line.trim())
      .filter(Boolean);
    const pairs = isDictionary && lines.some((line) => /\t|=|:\s/.test(line));
    if (lines.length < 2 && !pairs) return;

    event.preventDefault();

    const currentRows = rows();
    const rowIndex = currentRows.indexOf(row);
    const replaceCurrent = isBlank(row);
    const max = getMaxItems();

    /** @type {unknown[]} */
    const preview = [...readValue()];
    let cursor = rowIndex;
    let pastedCount = 0;

    for (const line of lines) {
      const isReplacing = pastedCount === 0 && replaceCurrent;
      if (!isReplacing && preview.length >= max) break;

      const entry = isDictionary
        ? (() => {
            const match = line.match(/^(.*?)(?:\t|\s*=\s*|:\s+)(.*)$/);
            return { key: match ? match[1] : line, value: match ? match[2] : "" };
          })()
        : line;

      if (isReplacing) {
        preview[cursor] = entry;
      } else {
        cursor += 1;
        preview.splice(cursor, 0, entry);
      }
      pastedCount += 1;
    }

    if (pastedCount === 0) return;
    if (!commitValue(preview, "paste", { event }, false)) return;

    /** @type {HTMLElement | null} */
    let after = row;
    /** @type {HTMLElement | null} */
    let target = replaceCurrent ? row : null;
    /** @type {HTMLElement | null} */
    let last = null;
    let addedCount = 0;

    for (const line of lines) {
      const added = target ?? insertBlankRow(after);
      target = null;
      if (!added) break;

      if (isDictionary) {
        const match = line.match(/^(.*?)(?:\t|\s*=\s*|:\s+)(.*)$/);
        fillControl(added, "key", match ? match[1] : line);
        fillControl(added, "value", match ? match[2] : "");
      } else {
        fillControl(added, "value", line);
      }

      after = added;
      last = added;
      addedCount += 1;
    }

    syncAll();
    for (const pasted of rows().filter((r) => !isBlank(r))) {
      revealRow(pasted);
    }
    dispatchNativeChange();

    if (addedCount > 1) {
      announce(isDictionary ? `Pasted ${addedCount} entries.` : `Pasted ${addedCount} items.`, {
        doc: rootEl?.ownerDocument,
      });
    }

    if (last) {
      focusRow(last, "value");
    }
  };

  /** @param {PointerEvent} _event */
  const onPointerDown = (_event) => {
    if (isReadOnly()) return;
    deferred = () => {};
    document.addEventListener(
      "pointerup",
      () => {
        setTimeout(() => {
          const reveal = deferred;
          deferred = null;
          reveal?.();
        });
      },
      { once: true },
    );
  };

  /** @param {Event} event */
  const onInvalid = (event) => {
    if (isReadOnly()) return;
    const row = rowOf(event.target);
    if (row) {
      event.preventDefault();
      revealRow(row);
      claimFocus(/** @type {HTMLElement} */ (event.target));
      return;
    }

    if (event.target === validityInput && fieldError()) {
      event.preventDefault();
      countShown = true;
      showCount();
      claimFocus(getAddButton() ?? /** @type {HTMLElement} */ (rootEl));
    }
  };

  /** @param {boolean} disabled */
  const setFormDisabled = (disabled) => {
    store.set({ formDisabled: Boolean(disabled) });
    if (!rootEl) return;
    for (const control of rootEl.querySelectorAll("input, select, button")) {
      /** @type {HTMLInputElement | HTMLSelectElement | HTMLButtonElement} */ (control).disabled =
        Boolean(disabled);
    }
    if (!isReadOnly() && getItemsEl()) {
      syncAll();
    }
  };

  /** @param {HTMLElement} el */
  const bindRoot = (el) => {
    rootEl = el;
    prepareAnnouncements(el.ownerDocument);

    disabledKeys = new Set(
      [...(template()?.content.querySelectorAll('[data-part="key"] option:disabled') ?? [])].map(
        (option) => /** @type {HTMLOptionElement} */ (option).value,
      ),
    );

    el.addEventListener("invalid", onInvalid, true);

    const syncFieldsetDisabled = () => {
      const fieldsetDisabled = Boolean(el.closest("fieldset:disabled"));
      if (fieldsetDisabled !== store.get().formDisabled) {
        setFormDisabled(fieldsetDisabled);
      }
    };

    /** @type {MutationObserver | null} */
    let fieldsetObserver = null;
    const scopeRoot = el.closest("form") ?? el.ownerDocument.body;
    if (scopeRoot && typeof MutationObserver !== "undefined") {
      fieldsetObserver = new MutationObserver((records) => {
        if (
          records.some(
            (record) => record.target instanceof HTMLFieldSetElement && record.target.contains(el),
          )
        ) {
          syncFieldsetDisabled();
        }
      });
      fieldsetObserver.observe(scopeRoot, {
        subtree: true,
        attributes: true,
        attributeFilter: ["disabled"],
      });
    }

    if (el.closest("fieldset:disabled")) {
      setFormDisabled(true);
    } else if (!isReadOnly()) {
      syncAll();
    } else {
      const currentRows = rows();
      store.set({
        value: readValue(),
        count: currentRows.length,
        empty: currentRows.length === 0,
        full: currentRows.length >= getMaxItems(),
      });
    }

    let lastDisabled = store.get().disabled;
    const unsub = store.subscribe(() => {
      const disabled = store.get().disabled;
      if (disabled !== lastDisabled) {
        lastDisabled = disabled;
        if (!isReadOnly() && getItemsEl()) {
          syncAll();
        }
      }
    });

    return () => {
      unsub();
      fieldsetObserver?.disconnect();
      el.removeEventListener("invalid", onInvalid, true);
      cancelActiveDrag?.();
      validityInput?.remove();
      validityInput = null;
      rootEl = null;
      itemsEl = null;
      addButtonEl = null;
      countEl = null;
    };
  };

  onDestroy(() => {
    cancelActiveDrag?.();
  });

  const publicApi = {
    getValue: readValue,
    setValue,
    getCount: () => store.get().count,
    add: addRow,
    remove: removeRow,
    clear,
    dropBlankRows,
    validate,
    focus,
    internal: {
      bindRoot,
      moveRow,
      toObject,
      setItemsEl: (/** @type {HTMLElement | null} */ el) => {
        itemsEl = el;
      },
      setAddButtonEl: (/** @type {HTMLButtonElement | null} */ el) => {
        addButtonEl = el;
      },
      setCountEl: (/** @type {HTMLElement | null} */ el) => {
        countEl = el;
      },
      setFormDisabled,
      startHandleDrag,
      moveFromHandle: (
        /** @type {HTMLElement} */ handle,
        /** @type {-1 | 1} */ delta,
        /** @type {KeyboardEvent} */ event,
      ) => {
        const row = rowOf(handle);
        if (!row) return;
        const currentRows = rows();
        const index = currentRows.indexOf(row);
        moveRow(index, index + delta, { event, restoreFocus: handle });
      },
      removeFromButton: (
        /** @type {HTMLElement | null} */ button,
        /** @type {Event | undefined} */ event,
      ) => {
        const row = rowOf(button);
        if (row) {
          removeRow(row, { event, reason: "remove" });
        }
      },
      getFullTitle: () => getTexts().full,
      onInput,
      onChange,
      onFocusOut,
      onKeyDown,
      onPaste,
      onPointerDown,
    },
  };

  return publicApi;
}

/**
 * Creates the slots shared by both List Editor and Dictionary Editor.
 * @template {import("@ui-sdk/core").SlotFactory<CollectionEditorState, ReturnType<typeof createCollectionEditorApi>>} S
 * @param {S} slot
 * @param {"list" | "dictionary"} kind
 */
function createSharedSlots(slot, kind) {
  return {
    root: slot({
      role: "group",
      attrs: (state) => ({
        "data-kind": kind,
        "data-numbered": state.numbered ? "" : undefined,
        "data-sortable": state.sortable ? "" : undefined,
        "data-unique": state.unique ? "" : undefined,
        "data-readonly": state.readOnly ? "" : undefined,
        "data-disabled": state.disabled || state.formDisabled ? "" : undefined,
        "data-empty": state.empty ? "" : undefined,
        "data-full": state.full ? "" : undefined,
        "data-reordering": state.reordering ? "" : undefined,
      }),
      on: {
        input: (event, { api }) => api.internal.onInput(event),
        change: (event, { api }) => api.internal.onChange(event),
        focusout: (event, { api }) => api.internal.onFocusOut(event),
        keydown: (event, { api }) => api.internal.onKeyDown(event),
        paste: (event, { api }) => api.internal.onPaste(event),
        pointerdown: (event, { api }) => api.internal.onPointerDown(event),
      },
      bind: (el, { api }) => api.internal.bindRoot(el),
    }),
    items: slot({
      role: "list",
      attrs: (state) => ({
        hidden: state.empty ? "" : undefined,
      }),
      bind: (el, { api }) => {
        api.internal.setItemsEl(el);
        return () => api.internal.setItemsEl(null);
      },
    }),
    item: slot({
      role: "listitem",
    }),
    remove: slot({
      attrs: (state) => ({
        type: "button",
        disabled: state.disabled || state.formDisabled ? "" : undefined,
      }),
      press: ({ api }, event) => {
        const target = event?.currentTarget instanceof HTMLElement ? event.currentTarget : null;
        api.internal.removeFromButton(target, event);
      },
    }),
    empty: slot({
      attrs: (state) => ({
        hidden: state.empty ? undefined : "",
      }),
    }),
    add: slot({
      attrs: (state, { api }) => {
        const disabled = state.full || state.disabled || state.formDisabled;
        const fullTitle = state.full ? api.internal.getFullTitle() : undefined;
        return {
          type: "button",
          disabled: disabled ? "" : undefined,
          title: fullTitle || undefined,
        };
      },
      bind: (el, { api }) => {
        if (el instanceof HTMLButtonElement) {
          api.internal.setAddButtonEl(el);
        }
        return () => api.internal.setAddButtonEl(null);
      },
      press: ({ api }, event) => {
        api.add(undefined, { event, reason: "add" });
      },
    }),
    count: slot({
      attrs: (state) => ({
        hidden: state.empty ? "" : undefined,
      }),
      bind: (el, { api }) => {
        api.internal.setCountEl(el);
        return () => api.internal.setCountEl(null);
      },
    }),
  };
}

/**
 * Adds `count` and `dropBlankRows` onto a `createParts`-generated collection editor root class.
 * @param {CustomElementConstructor | undefined} RootClass
 */
function enhanceRootClass(RootClass) {
  if (!RootClass) return;

  Object.defineProperty(RootClass.prototype, "count", {
    get() {
      return this.api?.getCount?.() ?? 0;
    },
    configurable: true,
  });

  RootClass.prototype.dropBlankRows = function dropBlankRows() {
    this.api?.dropBlankRows?.();
  };
}

export const listEditor = definePrimitive({
  name: "list-editor",
  options: {
    name: "string",
    minItems: "number",
    maxItems: "number",
    numbered: "boolean",
    sortable: "boolean",
    unique: "boolean",
    disabled: "boolean",
    readOnly: "boolean",
    texts: "value",
    onValueChange: "callback",
  },
  /** @param {ListEditorOptions} options */
  state: (options) => createInitialState(options, "list"),
  /** @param {ListEditorOptions} options */
  sync: (options) => syncEditorState(options, "list"),
  api: (context) => {
    const shared = createCollectionEditorApi(context, "list");
    return { ...shared, move: shared.internal.moveRow };
  },
  slots: (slot) => ({
    ...createSharedSlots(slot, "list"),
    handle: slot({
      attrs: (state) => ({
        type: "button",
        disabled: state.disabled || state.formDisabled ? "" : undefined,
      }),
      on: {
        pointerdown: (event, { el, api }) => {
          if (el) api.internal.startHandleDrag(el, event);
        },
        keydown: (event, { el, api }) => {
          if (!el) return;
          if (event.key === "ArrowUp" || event.key === "ArrowDown") {
            event.preventDefault();
            api.internal.moveFromHandle(el, event.key === "ArrowUp" ? -1 : 1, event);
          }
        },
      },
    }),
  }),
  agent: {
    actions: ["add", "remove", "move", "setValue", "clear"],
  },
});

export const listEditorParts = createParts(listEditor, {
  root: {
    tag: "ui-sa-list-editor",
    display: "block",
    formAssociated: true,
    kinds: { texts: parseTexts },
    properties: ["texts"],
    state: {
      value: {
        get: (api) => api.getValue(),
        set: (api, value) => api.setValue(Array.isArray(value) ? value : []),
      },
    },
    api: [
      "getValue",
      "setValue",
      "getCount",
      "add",
      "remove",
      "move",
      "clear",
      "dropBlankRows",
      "validate",
      "focus",
    ],
  },
  items: {
    tag: "ui-sa-list-editor-items",
    display: "block",
  },
  item: {
    tag: "ui-sa-list-editor-item",
    display: "block",
  },
  handle: {
    tag: "ui-sa-list-editor-handle",
    target: wrappedButton,
    display: "contents",
  },
  remove: {
    tag: "ui-sa-list-editor-remove",
    target: wrappedButton,
    display: "contents",
  },
  empty: {
    tag: "ui-sa-list-editor-empty",
    display: "block",
  },
  add: {
    tag: "ui-sa-list-editor-add",
    target: wrappedButton,
    display: "contents",
  },
  count: "ui-sa-list-editor-count",
});

enhanceRootClass(listEditorParts.Root);

export const dictionaryEditor = definePrimitive({
  name: "dictionary-editor",
  options: {
    name: "string",
    minItems: "number",
    maxItems: "number",
    numbered: "boolean",
    disabled: "boolean",
    readOnly: "boolean",
    texts: "value",
    onValueChange: "callback",
  },
  /** @param {DictionaryEditorOptions} options */
  state: (options) => createInitialState(options, "dictionary"),
  /** @param {DictionaryEditorOptions} options */
  sync: (options) => syncEditorState(options, "dictionary"),
  api: (context) => {
    const shared = createCollectionEditorApi(context, "dictionary");
    return { ...shared, toObject: shared.internal.toObject };
  },
  slots: (slot) => ({
    ...createSharedSlots(slot, "dictionary"),
    head: slot({
      attrs: (state) => ({
        hidden: state.empty ? "" : undefined,
        "aria-hidden": "true",
      }),
    }),
  }),
  agent: {
    actions: ["add", "remove", "setValue", "clear"],
  },
});

export const dictionaryEditorParts = createParts(dictionaryEditor, {
  root: {
    tag: "ui-sa-dictionary-editor",
    display: "block",
    formAssociated: true,
    kinds: { texts: parseTexts },
    properties: ["texts"],
    state: {
      value: {
        get: (api) => api.getValue(),
        set: (api, value) => api.setValue(Array.isArray(value) ? value : []),
      },
    },
    api: [
      "getValue",
      "setValue",
      "toObject",
      "getCount",
      "add",
      "remove",
      "clear",
      "dropBlankRows",
      "validate",
      "focus",
    ],
  },
  head: {
    tag: "ui-sa-dictionary-editor-head",
    display: "block",
  },
  items: {
    tag: "ui-sa-dictionary-editor-items",
    display: "block",
  },
  item: {
    tag: "ui-sa-dictionary-editor-item",
    display: "block",
  },
  remove: {
    tag: "ui-sa-dictionary-editor-remove",
    target: wrappedButton,
    display: "contents",
  },
  empty: {
    tag: "ui-sa-dictionary-editor-empty",
    display: "block",
  },
  add: {
    tag: "ui-sa-dictionary-editor-add",
    target: wrappedButton,
    display: "contents",
  },
  count: "ui-sa-dictionary-editor-count",
});

enhanceRootClass(dictionaryEditorParts.Root);

// Rows left blank don't post. A capturing listener runs before the form's own submit listeners,
// such as htmx's.
if (typeof document !== "undefined") {
  document.addEventListener(
    "submit",
    (event) => {
      if (event.target instanceof HTMLFormElement) {
        for (const editor of event.target.querySelectorAll(
          "ui-sa-list-editor, ui-sa-dictionary-editor",
        )) {
          /** @type {HTMLElement & { dropBlankRows?: () => void }} */ (editor).dropBlankRows?.();
        }
      }
    },
    true,
  );
}
