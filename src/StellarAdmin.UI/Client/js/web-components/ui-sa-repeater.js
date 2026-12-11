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

/** @typedef {"table" | "cards" | "stacked"} RepeaterLayout */
/** @typedef {"add" | "duplicate" | "remove" | "reorder" | "imperative"} RepeaterChangeReason */
/** @typedef {import("@ui-sdk/core").ChangeSource} ChangeSource */
/** @typedef {import("@ui-sdk/core").ChangeDetails<RepeaterChangeReason>} RepeaterChangeDetails */
/** @typedef {HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement} FieldControl */

/**
 * @typedef {{
 *   name?: string;
 *   layout?: RepeaterLayout;
 *   minItems?: number;
 *   maxItems?: number;
 *   numbered?: boolean;
 *   sortable?: boolean;
 *   duplicatable?: boolean;
 *   disabled?: boolean;
 *   readOnly?: boolean;
 *   texts?: Record<string, string>;
 *   onCountChange?: (count: number, details: RepeaterChangeDetails) => void;
 * }} RepeaterOptions
 */

/**
 * @typedef {{
 *   layout: RepeaterLayout;
 *   count: number;
 *   empty: boolean;
 *   full: boolean;
 *   atMin: boolean;
 *   reordering: boolean;
 *   disabled: boolean;
 *   formDisabled: boolean;
 *   readOnly: boolean;
 *   numbered: boolean;
 *   sortable: boolean;
 *   duplicatable: boolean;
 * }} RepeaterState
 */

/**
 * @typedef {{
 *   reason?: RepeaterChangeReason;
 *   event?: Event;
 *   source?: ChangeSource;
 * }} RepeaterChangeOptions
 */

const SLIDE = { duration: 150, easing: "cubic-bezier(0.2, 0, 0, 1)" };
const SCROLL_EDGE = 48;
const SCROLL_SPEED = 12;
const ID_REF_ATTRS = [
  "id",
  "for",
  "aria-describedby",
  "aria-labelledby",
  "aria-controls",
  "aria-errormessage",
  "list",
];
const REPEATER_PART_SELECTOR =
  "ui-sa-repeater-handle, ui-sa-repeater-duplicate, ui-sa-repeater-remove";
const FOCUSABLE_CONTROL_SELECTOR =
  'input:not([type="hidden"]):not(:disabled), select:not(:disabled), textarea:not(:disabled)';

/** @returns {boolean} */
const prefersReducedMotion = () =>
  typeof window !== "undefined" &&
  typeof window.matchMedia === "function" &&
  window.matchMedia("(prefers-reduced-motion: reduce)").matches;

/**
 * @param {string} value
 * @returns {string}
 */
function escapeRegExp(value) {
  return value.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

/**
 * @param {string} name
 * @returns {string}
 */
function sanitizeIdPrefix(name) {
  return name.replace(/[^A-Za-z0-9\-_]/g, "_");
}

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

/**
 * @param {string | undefined} raw
 * @returns {RepeaterLayout}
 */
function normalizeLayout(raw) {
  return raw === "table" || raw === "stacked" ? raw : "cards";
}

/**
 * Copies live values of form controls from `source` to `target` in DOM order.
 * @param {Element} source
 * @param {Element} target
 */
function copyControlValuesInOrder(source, target) {
  const sourceControls = [...source.querySelectorAll("input, select, textarea")];
  const targetControls = [...target.querySelectorAll("input, select, textarea")];

  targetControls.forEach((control, index) => {
    const src = sourceControls[index];
    if (!src) return;
    if (control instanceof HTMLInputElement && src instanceof HTMLInputElement) {
      if (control.type === "checkbox" || control.type === "radio") {
        control.checked = src.checked;
      } else if (control.type !== "file") {
        control.value = src.value;
      }
    } else if (control instanceof HTMLSelectElement && src instanceof HTMLSelectElement) {
      for (let i = 0; i < control.options.length && i < src.options.length; i++) {
        control.options[i].selected = src.options[i].selected;
      }
    } else if (control instanceof HTMLTextAreaElement && src instanceof HTMLTextAreaElement) {
      control.value = src.value;
    }
  });
}

/**
 * Copies live form control values from `sourceRow` into a freshly cloned `targetRow`, matching
 * controls by their field name suffix after the row's indexed prefix.
 * @param {HTMLElement} sourceRow
 * @param {HTMLElement} targetRow
 * @param {string} prefix
 */
function copyRowFieldValues(sourceRow, targetRow, prefix) {
  const prefixPattern = prefix
    ? new RegExp(`^${escapeRegExp(prefix)}\\[(?:\\d+|__index__)\\]`)
    : null;

  /**
   * @param {FieldControl} control
   * @returns {string}
   */
  const suffixOf = (control) => {
    if (!control.name) return "";
    return prefixPattern ? control.name.replace(prefixPattern, "") : control.name;
  };

  /** @type {Map<string, FieldControl[]>} */
  const sourceBySuffix = new Map();
  for (const el of sourceRow.querySelectorAll("input, select, textarea")) {
    if (
      !(
        el instanceof HTMLInputElement ||
        el instanceof HTMLSelectElement ||
        el instanceof HTMLTextAreaElement
      )
    ) {
      continue;
    }
    const key = suffixOf(el);
    if (!key) continue;
    const list = sourceBySuffix.get(key) ?? [];
    list.push(el);
    sourceBySuffix.set(key, list);
  }

  /** @type {Map<string, number>} */
  const cursorBySuffix = new Map();
  for (const el of targetRow.querySelectorAll("input, select, textarea")) {
    if (
      !(
        el instanceof HTMLInputElement ||
        el instanceof HTMLSelectElement ||
        el instanceof HTMLTextAreaElement
      )
    ) {
      continue;
    }
    const key = suffixOf(el);
    if (!key) continue;
    const candidates = sourceBySuffix.get(key);
    if (!candidates || candidates.length === 0) continue;

    if (el instanceof HTMLInputElement && el.type === "radio") {
      const match = candidates.find(
        (c) => c instanceof HTMLInputElement && c.type === "radio" && c.value === el.value,
      );
      if (match instanceof HTMLInputElement) {
        el.checked = match.checked;
      }
      continue;
    }

    if (el instanceof HTMLInputElement && el.type === "checkbox") {
      const match = candidates.find(
        (c) => c instanceof HTMLInputElement && c.type === "checkbox" && c.value === el.value,
      );
      if (match instanceof HTMLInputElement) {
        el.checked = match.checked;
      }
      continue;
    }

    const idx = cursorBySuffix.get(key) ?? 0;
    const src = candidates[idx] ?? candidates[0];
    cursorBySuffix.set(key, idx + 1);

    if (el instanceof HTMLInputElement && src instanceof HTMLInputElement) {
      if (el.type !== "file" && el.type !== "hidden") {
        el.value = src.value;
      }
    } else if (el instanceof HTMLSelectElement && src instanceof HTMLSelectElement) {
      for (let i = 0; i < el.options.length; i++) {
        const opt = el.options[i];
        const srcOpt = [...src.options].find((o) => o.value === opt.value);
        if (srcOpt) {
          opt.selected = srcOpt.selected;
        }
      }
    } else if (el instanceof HTMLTextAreaElement && src instanceof HTMLTextAreaElement) {
      el.value = src.value;
    }
  }
}

/**
 * Unwraps repeater custom element wrappers inside a detached clone so they never register without
 * an owning `<ui-sa-repeater>`, and neutralizes ids, names, and tab stops.
 * @param {HTMLElement} clone
 */
function neutralizeGhostClone(clone) {
  for (const custom of clone.querySelectorAll(REPEATER_PART_SELECTOR)) {
    const replacement = document.createElement("span");
    replacement.style.display = "contents";
    replacement.append(...custom.childNodes);
    custom.replaceWith(replacement);
  }
  for (const el of clone.querySelectorAll("[id], [name]")) {
    el.removeAttribute("id");
    el.removeAttribute("name");
  }
  for (const el of clone.querySelectorAll("input, select, textarea, button, a")) {
    /** @type {HTMLElement} */ (el).tabIndex = -1;
  }
}

/**
 * Builds a plain-DOM visual copy of a row for the floating drag ghost so live control values are
 * preserved without instantiating detached custom elements inside `document.body`.
 * @param {HTMLElement} rootEl
 * @param {HTMLElement} row
 * @param {RepeaterLayout} layout
 * @returns {HTMLElement}
 */
function buildGhost(rootEl, row, layout) {
  const ghost = document.createElement("div");
  ghost.className = "sa-repeater sa-repeater-ghost";
  ghost.setAttribute("aria-hidden", "true");
  ghost.setAttribute("data-layout", layout);

  for (const attr of ["data-numbered", "data-sortable", "data-duplicatable"]) {
    const val = rootEl.getAttribute(attr);
    if (val !== null) ghost.setAttribute(attr, val);
  }

  if (layout === "table") {
    const table = document.createElement("table");
    table.className = "sa-repeater-table";
    const tbody = document.createElement("tbody");
    const clonedRow = /** @type {HTMLTableRowElement} */ (row.cloneNode(true));
    clonedRow.removeAttribute("data-dragging");

    const liveCells = [...row.children];
    const clonedCells = [...clonedRow.children];
    liveCells.forEach((cell, index) => {
      const targetCell = /** @type {HTMLElement | undefined} */ (clonedCells[index]);
      if (targetCell) {
        targetCell.style.width = `${cell.getBoundingClientRect().width}px`;
      }
    });

    copyControlValuesInOrder(row, clonedRow);
    neutralizeGhostClone(clonedRow);
    tbody.append(clonedRow);
    table.append(tbody);
    ghost.append(table);
    return ghost;
  }

  const copy = document.createElement("div");
  copy.className = row.className;
  for (const child of row.children) {
    copy.append(child.cloneNode(true));
  }
  copyControlValuesInOrder(row, copy);
  neutralizeGhostClone(copy);
  ghost.append(copy);
  return ghost;
}

/**
 * @param {RepeaterOptions} options
 * @returns {RepeaterState}
 */
function createInitialState(options) {
  const disabled = Boolean(options.disabled);
  const readOnly = !disabled && Boolean(options.readOnly);
  return {
    layout: normalizeLayout(options.layout),
    count: 0,
    empty: true,
    full: false,
    atMin: false,
    reordering: false,
    disabled,
    formDisabled: false,
    readOnly,
    numbered: Boolean(options.numbered),
    sortable: !readOnly && Boolean(options.sortable),
    duplicatable: !readOnly && Boolean(options.duplicatable),
  };
}

/**
 * @param {RepeaterOptions} options
 * @returns {Partial<RepeaterState>}
 */
function syncRepeaterState(options) {
  const disabled = Boolean(options.disabled);
  const readOnly = !disabled && Boolean(options.readOnly);
  return {
    layout: normalizeLayout(options.layout),
    disabled,
    readOnly,
    numbered: Boolean(options.numbered),
    sortable: !readOnly && Boolean(options.sortable),
    duplicatable: !readOnly && Boolean(options.duplicatable),
  };
}

/**
 * @param {import("@ui-sdk/core").PrimitiveContext<RepeaterOptions, RepeaterState, any>} context
 */
function createRepeaterApi(context) {
  const { store, options, onDestroy } = context;
  const change = createChange(context);

  /** @type {HTMLElement | null} */
  let rootEl = null;
  /** @type {HTMLElement | null} */
  let itemsSlotEl = null;
  /** @type {HTMLButtonElement | null} */
  let addButtonEl = null;
  /** @type {HTMLElement | null} */
  let countEl = null;
  /** @type {HTMLInputElement | null} */
  let validityInput = null;
  let countShown = false;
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

  const getName = () =>
    options().name ?? rootEl?.getAttribute("name") ?? rootEl?.dataset.name ?? "";

  const getLayout = () => store.get().layout;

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

  const isSortable = () => !isReadOnly() && store.get().sortable;

  const isDuplicatable = () => !isReadOnly() && store.get().duplicatable;

  /** @returns {HTMLElement | null} */
  const getItemsSlotEl = () => {
    if (itemsSlotEl?.isConnected) return itemsSlotEl;
    return (
      /** @type {HTMLElement | null} */ (
        rootEl?.querySelector(":scope > ui-sa-repeater-items") ?? null
      )
    );
  };

  /**
   * Returns the element whose direct children are the item rows (`tbody` in table layout, or
   * `<ui-sa-repeater-items>` in cards/stacked layouts).
   * @returns {HTMLElement | null}
   */
  const getRowsContainer = () => {
    const slot = getItemsSlotEl();
    if (!slot) return null;
    const tbody = slot.querySelector(":scope > table > tbody");
    return tbody instanceof HTMLElement ? tbody : slot;
  };

  /** @returns {HTMLElement[]} */
  const rows = () => {
    const container = getRowsContainer();
    if (!container) return [];
    return /** @type {HTMLElement[]} */ ([...container.children]);
  };

  /** @returns {HTMLTemplateElement | null} */
  const template = () =>
    /** @type {HTMLTemplateElement | null} */ (rootEl?.querySelector(":scope > template") ?? null);

  /** @param {EventTarget | null} target @returns {HTMLElement | null} */
  const rowOf = (target) => {
    const container = getRowsContainer();
    if (!container || !(target instanceof Element)) return null;
    const row = target.closest('[data-slot="repeater-item"], ui-sa-repeater-item');
    return row instanceof HTMLElement && row.parentElement === container ? row : null;
  };

  /** @returns {HTMLButtonElement | null} */
  const getAddButton = () => {
    if (addButtonEl?.isConnected) return addButtonEl;
    const btn = rootEl?.querySelector('[data-slot="repeater-add"]');
    return btn instanceof HTMLButtonElement && btn.closest("ui-sa-repeater") === rootEl
      ? btn
      : null;
  };

  /** @param {HTMLElement} row */
  const focusFirstControl = (row) => {
    const control = row.querySelector(FOCUSABLE_CONTROL_SELECTOR);
    if (control instanceof HTMLElement) {
      control.focus();
    }
  };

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
    input.className = "sa-repeater-validity";
    input.dataset.saValidity = "";
    input.disabled = isDisabled();
    rootEl.append(input);
    validityInput = input;
    return input;
  };

  const showCountError = () => {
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
   * Reindexes a single row's `name`, `data-valmsg-for`, `id`, `for`, and ARIA ID-reference
   * attributes to match its 0-based `index`, plus its number badge and action button labels.
   * @param {HTMLElement} row
   * @param {number} index
   * @param {string} prefix
   * @param {RegExp | null} nameRegex
   * @param {RegExp | null} markerRegex
   * @param {RegExp | null} idRegex
   * @param {string} sanitizedPrefix
   */
  const reindexRow = (row, index, prefix, nameRegex, markerRegex, idRegex, sanitizedPrefix) => {
    const n = String(index + 1);

    if (nameRegex && idRegex) {
      const nextNamePrefix = `${prefix}[${index}]`;
      const nextMarkerPrefix = `__sa_collection.${prefix}[${index}]`;
      const nextIdPrefix = `${sanitizedPrefix}_${index}_`;

      for (const el of row.querySelectorAll("*")) {
        if (el.closest("template")) continue;

        const name = el.getAttribute("name");
        if (name) {
          if (nameRegex.test(name)) {
            el.setAttribute("name", name.replace(nameRegex, nextNamePrefix));
          } else if (markerRegex?.test(name)) {
            el.setAttribute("name", name.replace(markerRegex, nextMarkerPrefix));
          } else if (
            name === "__Invariant" &&
            el instanceof HTMLInputElement &&
            el.type === "hidden" &&
            nameRegex.test(el.value)
          ) {
            const nextValue = el.value.replace(nameRegex, nextNamePrefix);
            el.value = nextValue;
            el.setAttribute("value", nextValue);
          }
        }

        const valmsg = el.getAttribute("data-valmsg-for");
        if (valmsg && nameRegex.test(valmsg)) {
          el.setAttribute("data-valmsg-for", valmsg.replace(nameRegex, nextNamePrefix));
        }

        for (const attr of ID_REF_ATTRS) {
          const val = el.getAttribute(attr);
          if (val && idRegex.test(val)) {
            idRegex.lastIndex = 0;
            el.setAttribute(attr, val.replace(idRegex, nextIdPrefix));
          }
        }
      }
    }

    for (const num of row.querySelectorAll(".sa-repeater-number")) {
      if (num.closest('[data-slot="repeater-item"], ui-sa-repeater-item') === row) {
        num.textContent = n;
      }
    }

    const handle = row.querySelector(".sa-repeater-handle");
    if (handle && handle.closest('[data-slot="repeater-item"], ui-sa-repeater-item') === row) {
      const label = text("move", { n });
      if (label) handle.setAttribute("aria-label", label);
    }

    const dup = row.querySelector('[data-slot="repeater-duplicate"]');
    if (dup && dup.closest('[data-slot="repeater-item"], ui-sa-repeater-item') === row) {
      const label = text("duplicate", { n });
      if (label) dup.setAttribute("aria-label", label);
    }

    const rem = row.querySelector('[data-slot="repeater-remove"]');
    if (rem && rem.closest('[data-slot="repeater-item"], ui-sa-repeater-item') === row) {
      const label = text("remove", { n });
      if (label) rem.setAttribute("aria-label", label);
    }
  };

  /**
   * Reindexes all rows, updates count badge, min-items validity, and reactive primitive state.
   */
  const syncAll = () => {
    if (!rootEl) return;

    const currentRows = rows();
    const count = currentRows.length;
    const min = getMinItems();
    const max = getMaxItems();
    const empty = count === 0;
    const full = count >= max;
    const atMin = min > 0 && count <= min;

    if (!isReadOnly()) {
      const prefix = getName();
      const escapedPrefix = prefix ? escapeRegExp(prefix) : "";
      const nameRegex = prefix ? new RegExp(`^${escapedPrefix}\\[(?:\\d+|__index__)\\]`) : null;
      const markerRegex = prefix
        ? new RegExp(`^__sa_collection\\.${escapedPrefix}\\[(?:\\d+|__index__)\\]`)
        : null;
      const sanitized = prefix ? sanitizeIdPrefix(prefix) : "";
      const idRegex = prefix
        ? new RegExp(`${escapeRegExp(sanitized)}_(?:\\d+|__index__)_`, "g")
        : null;

      currentRows.forEach((row, index) => {
        reindexRow(row, index, prefix, nameRegex, markerRegex, idRegex, sanitized);
      });

      const minMessage = getTexts().minItems;
      if (min > 0 && minMessage) {
        const proxy = ensureValidityInput();
        if (proxy) {
          proxy.disabled = isDisabled();
          proxy.setCustomValidity(count < min ? minMessage : "");
        }
      } else if (validityInput) {
        validityInput.setCustomValidity("");
      }

      showCountError();
    }

    const countNode = countEl?.isConnected
      ? countEl
      : /** @type {HTMLElement | null} */ (
          [...rootEl.querySelectorAll(".sa-repeater-count")].find(
            (el) => el.closest("ui-sa-repeater") === rootEl,
          ) ?? null
        );
    if (countNode) {
      const formatted = text("count", { count: String(count) });
      if (formatted) countNode.textContent = formatted;
    }

    store.set({
      count,
      empty,
      full,
      atMin,
    });
  };

  const dispatchNativeChange = () => {
    rootEl?.dispatchEvent(new Event("change", { bubbles: true }));
  };

  /**
   * Dispatches a cancelable `reorder` event; returns `false` if a listener prevented it.
   * @param {number} fromIndex
   * @param {number} toIndex
   */
  const commitReorder = (fromIndex, toIndex) => {
    if (!rootEl) return true;
    return rootEl.dispatchEvent(
      new CustomEvent("reorder", {
        bubbles: true,
        cancelable: true,
        detail: { fromIndex, toIndex },
      }),
    );
  };

  /**
   * @param {number} nextCount
   * @param {RepeaterChangeReason} reason
   * @param {RepeaterChangeOptions} [opts]
   */
  const commitCount = (nextCount, reason, opts) =>
    change("count", nextCount, {
      reason: opts?.reason ?? reason,
      event: opts?.event,
      source: opts?.source,
    });

  /**
   * Clones the `<template>` row and inserts it after `after` (or at the end).
   * @param {HTMLElement | null} [after]
   * @returns {HTMLElement | null}
   */
  const insertTemplateRow = (after = null) => {
    const tpl = template();
    const container = getRowsContainer();
    if (!tpl || !container || rows().length >= getMaxItems()) return null;

    const row = /** @type {HTMLElement | null} */ (tpl.content.firstElementChild?.cloneNode(true));
    if (!row) return null;

    if (after) {
      after.after(row);
    } else {
      container.append(row);
    }
    return row;
  };

  /**
   * Adds a new item from `<template>`.
   * @param {RepeaterChangeOptions & { after?: HTMLElement | null; focus?: boolean }} [opts]
   */
  const addRow = (opts = {}) => {
    if (isDisabled() || isReadOnly()) return false;
    const currentRows = rows();
    if (currentRows.length >= getMaxItems() || !template()) return false;

    if (!commitCount(currentRows.length + 1, opts.reason ?? "add", opts)) return false;

    const row = insertTemplateRow(opts.after ?? null);
    if (!row) return false;

    syncAll();
    dispatchNativeChange();

    if (opts.focus !== false) {
      focusFirstControl(row);
    }
    return true;
  };

  /**
   * Duplicates the row at `indexOrRow` by inserting a clean `<template>` row immediately after it
   * and copying live form control values from the source row.
   * @param {number | HTMLElement} indexOrRow
   * @param {RepeaterChangeOptions & { focus?: boolean }} [opts]
   */
  const duplicateRow = (indexOrRow, opts = {}) => {
    if (isDisabled() || isReadOnly() || !isDuplicatable()) return false;
    const currentRows = rows();
    const index = typeof indexOrRow === "number" ? indexOrRow : currentRows.indexOf(indexOrRow);
    if (index < 0 || index >= currentRows.length || currentRows.length >= getMaxItems()) {
      return false;
    }

    if (!commitCount(currentRows.length + 1, opts.reason ?? "duplicate", opts)) return false;

    const sourceRow = currentRows[index];
    const cloned = insertTemplateRow(sourceRow);
    if (!cloned) return false;

    copyRowFieldValues(sourceRow, cloned, getName());
    syncAll();
    dispatchNativeChange();

    if (opts.focus !== false) {
      focusFirstControl(cloned);
    }
    return true;
  };

  /**
   * Removes the row at `indexOrRow`.
   * @param {number | HTMLElement} indexOrRow
   * @param {RepeaterChangeOptions & { focus?: boolean }} [opts]
   */
  const removeRow = (indexOrRow, opts = {}) => {
    if (isDisabled() || isReadOnly()) return false;
    const currentRows = rows();
    const index = typeof indexOrRow === "number" ? indexOrRow : currentRows.indexOf(indexOrRow);
    if (index < 0 || index >= currentRows.length) return false;
    if (currentRows.length <= getMinItems()) return false;

    if (!commitCount(currentRows.length - 1, opts.reason ?? "remove", opts)) return false;

    const row = currentRows[index];
    const previous = /** @type {HTMLElement | null} */ (row.previousElementSibling);
    const next = /** @type {HTMLElement | null} */ (row.nextElementSibling);

    row.remove();
    syncAll();
    dispatchNativeChange();

    if (opts.focus !== false) {
      const target = next ?? previous;
      if (target) {
        focusFirstControl(target);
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
   * @param {RepeaterChangeOptions & { restoreFocus?: HTMLElement | null }} [opts]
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

    if (!commitReorder(fromIndex, toIndex)) return false;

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
   * Starts a pointer drag from a row's drag handle.
   * @param {HTMLElement} handle
   * @param {PointerEvent} downEvent
   */
  const startHandleDrag = (handle, downEvent) => {
    if (!isSortable() || isDisabled() || downEvent.button !== 0) return;
    const row = rowOf(handle);
    const container = getRowsContainer();
    if (!row || !container || !rootEl) return;

    cancelActiveDrag?.();

    /** @type {HTMLElement | null} */
    let ghost = null;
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
        container.insertBefore(row, next);
        slide(before, row);
      }
    };

    const cleanup = bindDrag(handle, downEvent, {
      threshold: dragThreshold,
      cancelOnEscape: true,
      onStart: () => {
        if (!rootEl || !row.isConnected) return false;

        const box = row.getBoundingClientRect();
        offsetY = downEvent.clientY - box.top;
        originalOrder = rows();
        fromIndex = originalOrder.indexOf(row);

        ghost = buildGhost(rootEl, row, getLayout());
        ghost.style.left = `${box.left}px`;
        ghost.style.top = `${box.top}px`;
        ghost.style.width = `${box.width}px`;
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
      onEnd: (_endEvent, canceled) => {
        cancelActiveDrag = null;
        autoScroll?.stop();
        autoScroll = null;
        store.set({ reordering: false });

        if (!ghost) return;

        const toIndex = rows().indexOf(row);
        const moved = !canceled && fromIndex !== -1 && toIndex !== -1 && toIndex !== fromIndex;
        let shouldRevert = canceled;

        if (moved && !commitReorder(fromIndex, toIndex)) {
          shouldRevert = true;
        }

        if (shouldRevert && originalOrder.length > 0) {
          const before = measure(row);
          container.append(...originalOrder);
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

        const top = `${row.getBoundingClientRect().top}px`;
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

  /** @param {KeyboardEvent} event */
  const onKeyDown = (event) => {
    if (!isSortable() || isDisabled()) return;
    if (!event.altKey || (event.key !== "ArrowUp" && event.key !== "ArrowDown")) return;

    const target = event.target instanceof HTMLElement ? event.target : null;
    if (!target) return;
    if (target.closest("ui-sa-repeater") !== rootEl) return;
    if (
      target.closest("ui-sa-repeater-handle") ||
      target.classList.contains("sa-repeater-handle")
    ) {
      return;
    }

    const row = rowOf(target);
    if (!row) return;

    event.preventDefault();
    const currentRows = rows();
    const index = currentRows.indexOf(row);
    const nextIndex = index + (event.key === "ArrowUp" ? -1 : 1);
    moveRow(index, nextIndex, { event, restoreFocus: target });
  };

  /** @param {Event} event */
  const onInvalid = (event) => {
    if (isReadOnly()) return;
    if (event.target === validityInput && fieldError()) {
      event.preventDefault();
      countShown = true;
      showCountError();
      (getAddButton() ?? rootEl)?.focus();
    }
  };

  /** @param {boolean} disabled */
  const setFormDisabled = (disabled) => {
    store.set({ formDisabled: Boolean(disabled) });
    if (!rootEl) return;
    for (const control of rootEl.querySelectorAll("input, select, textarea, button")) {
      if (control.closest("ui-sa-repeater") !== rootEl) continue;
      /** @type {HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement | HTMLButtonElement} */ (
        control
      ).disabled = Boolean(disabled);
    }
    if (!isReadOnly()) {
      syncAll();
    }
  };

  /** @param {HTMLElement} el */
  const bindRoot = (el) => {
    rootEl = el;
    prepareAnnouncements(el.ownerDocument);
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
    } else {
      syncAll();
    }

    let lastDisabled = store.get().disabled;
    const unsub = store.subscribe(() => {
      const disabled = store.get().disabled;
      if (disabled !== lastDisabled) {
        lastDisabled = disabled;
        if (!isReadOnly()) {
          for (const control of el.querySelectorAll("input, select, textarea, button")) {
            if (control.closest("ui-sa-repeater") !== el) continue;
            /** @type {HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement | HTMLButtonElement} */ (
              control
            ).disabled = disabled;
          }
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
      itemsSlotEl = null;
      addButtonEl = null;
      countEl = null;
    };
  };

  onDestroy(() => {
    cancelActiveDrag?.();
  });

  return {
    getCount: () => store.get().count,
    add: addRow,
    duplicate: duplicateRow,
    remove: removeRow,
    move: moveRow,
    focus: (index = 0) => {
      const row = rows()[index];
      if (row) {
        focusFirstControl(row);
      } else {
        getAddButton()?.focus();
      }
    },
    internal: {
      bindRoot,
      setItemsSlotEl: (/** @type {HTMLElement | null} */ el) => {
        itemsSlotEl = el;
      },
      setAddButtonEl: (/** @type {HTMLButtonElement | null} */ el) => {
        addButtonEl = el;
      },
      setCountEl: (/** @type {HTMLElement | null} */ el) => {
        countEl = el;
      },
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
      duplicateFromButton: (
        /** @type {HTMLElement | null} */ button,
        /** @type {Event | undefined} */ event,
      ) => {
        const row = rowOf(button);
        if (row) {
          duplicateRow(row, { event, reason: "duplicate" });
        }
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
      onKeyDown,
    },
  };
}

export const repeater = definePrimitive({
  name: "repeater",
  options: {
    name: "string",
    layout: "string",
    minItems: "number",
    maxItems: "number",
    numbered: "boolean",
    sortable: "boolean",
    duplicatable: "boolean",
    disabled: "boolean",
    readOnly: "boolean",
    texts: "value",
    onCountChange: "callback",
  },
  /** @param {RepeaterOptions} options */
  state: createInitialState,
  /** @param {RepeaterOptions} options */
  sync: syncRepeaterState,
  api: createRepeaterApi,
  slots: (slot) => ({
    root: slot({
      role: "group",
      attrs: (state) => ({
        "data-layout": state.layout,
        "data-numbered": state.numbered ? "" : undefined,
        "data-sortable": state.sortable ? "" : undefined,
        "data-duplicatable": state.duplicatable ? "" : undefined,
        "data-readonly": state.readOnly ? "" : undefined,
        "data-disabled": state.disabled || state.formDisabled ? "" : undefined,
        "data-empty": state.empty ? "" : undefined,
        "data-full": state.full ? "" : undefined,
        "data-reordering": state.reordering ? "" : undefined,
      }),
      on: {
        keydown: (event, { api }) => api.internal.onKeyDown(event),
      },
      bind: (el, { api }) => api.internal.bindRoot(el),
    }),
    items: slot({
      attrs: (state) => ({
        role: state.layout === "table" ? undefined : "list",
        hidden: state.empty ? "" : undefined,
      }),
      bind: (el, { api }) => {
        api.internal.setItemsSlotEl(el);
        return () => api.internal.setItemsSlotEl(null);
      },
    }),
    item: slot({
      role: "listitem",
    }),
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
    duplicate: slot({
      attrs: (state) => ({
        type: "button",
        disabled: state.full || state.disabled || state.formDisabled ? "" : undefined,
      }),
      press: ({ api }, event) => {
        const target = event?.currentTarget instanceof HTMLElement ? event.currentTarget : null;
        api.internal.duplicateFromButton(target, event);
      },
    }),
    remove: slot({
      attrs: (state) => ({
        type: "button",
        disabled: state.atMin || state.disabled || state.formDisabled ? "" : undefined,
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
        api.add({ event, reason: "add" });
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
  }),
  agent: {
    actions: ["add", "duplicate", "remove", "move"],
  },
});

export const repeaterParts = createParts(repeater, {
  root: {
    tag: "ui-sa-repeater",
    display: "block",
    formAssociated: true,
    kinds: { texts: parseTexts },
    properties: ["texts"],
    api: ["getCount", "add", "duplicate", "remove", "move", "focus"],
  },
  items: {
    tag: "ui-sa-repeater-items",
    display: "block",
  },
  item: {
    tag: "ui-sa-repeater-item",
    display: "block",
  },
  handle: {
    tag: "ui-sa-repeater-handle",
    target: wrappedButton,
    display: "contents",
  },
  duplicate: {
    tag: "ui-sa-repeater-duplicate",
    target: wrappedButton,
    display: "contents",
  },
  remove: {
    tag: "ui-sa-repeater-remove",
    target: wrappedButton,
    display: "contents",
  },
  empty: {
    tag: "ui-sa-repeater-empty",
    display: "block",
  },
  add: {
    tag: "ui-sa-repeater-add",
    target: wrappedButton,
    display: "contents",
  },
  count: "ui-sa-repeater-count",
});

if (repeaterParts.Root) {
  Object.defineProperty(repeaterParts.Root.prototype, "count", {
    get() {
      return this.api?.getCount?.() ?? 0;
    },
    configurable: true,
  });
}
