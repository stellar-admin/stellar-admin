import {
  createChange,
  createPopup,
  createRovingFocus,
  definePrimitive,
  openAttrs,
  popupContent,
  popupState,
  popupTrigger,
} from "@ui-sdk/core";
import { popoverPreset } from "@ui-sdk/core/popover";
import { createParts, wrappedButton } from "@ui-sdk/web";

/**
 * @typedef {{ name: string; svg: SVGSVGElement; keywords: string[] }} Icon
 */

/**
 * @typedef {{ name: string; svg: string | SVGSVGElement; keywords?: string[] }} IconInput
 */

/**
 * @typedef {"picker" | "inline"} IconPickerLayout
 */

/**
 * // "clear-press" isn't in the shared vocabulary.
 * @typedef {"item-press" | "clear-press" | "reset" | "imperative"} IconPickerValueChangeReason
 */

/**
 * @typedef {"trigger-press" | "trigger-hover" | "outside-press" | "escape-key" | "focus-out" | "window-blur" | "close-press" | "back" | "shortcut" | "swipe" | "item-press" | "clear-press" | "imperative"} IconPickerOpenChangeReason
 */

/**
 * @typedef {import("@ui-sdk/core").ChangeSource} ChangeSource
 */

/**
 * @typedef {import("@ui-sdk/core").ChangeDetails<IconPickerValueChangeReason>} IconPickerValueChangeDetails
 */

/**
 * @typedef {import("@ui-sdk/core").ChangeDetails<IconPickerOpenChangeReason>} IconPickerOpenChangeDetails
 */

/**
 * @typedef {import("@ui-sdk/core").DismissAttemptDetails<import("@ui-sdk/core/popover").PopoverDismissReason>} IconPickerDismissAttemptDetails
 */

/**
 * @typedef {import("@ui-sdk/core").PopupState} PopupState
 */

/**
 * @typedef {{
 *   value?: string;
 *   defaultValue?: string;
 *   onValueChange?: (value: string, details: IconPickerValueChangeDetails) => void;
 *   open?: boolean;
 *   defaultOpen?: boolean;
 *   onOpenChange?: (open: boolean, details: IconPickerOpenChangeDetails) => void;
 *   onOpenChangeComplete?: (open: boolean) => void;
 *   modal?: boolean | "trap-focus";
 *   presentation?: "popover" | "sheet" | "auto";
 *   dismissible?: boolean;
 *   onDismissAttempt?: (details: IconPickerDismissAttemptDetails) => void;
 *   container?: DocumentFragment | Element | string | null;
 *   layout?: IconPickerLayout;
 *   placeholder?: string;
 *   iconsUrl?: string;
 *   icons?: IconInput[];
 *   name?: string;
 *   form?: string;
 *   disabled?: boolean;
 *   readOnly?: boolean;
 *   required?: boolean;
 *   debug?: boolean;
 * }} IconPickerOptions
 */

/**
 * @typedef {PopupState & {
 *   value: string;
 *   query: string;
 *   focused: string | null;
 *   hovered: string | null;
 *   loading: boolean;
 *   error: boolean;
 * }} IconPickerState
 */

/**
 * @typedef {{
 *   reason?: IconPickerValueChangeReason;
 *   event?: Event;
 *   source?: ChangeSource;
 * }} IconPickerValueChangeOptions
 */

/**
 * @typedef {{
 *   reason?: IconPickerOpenChangeReason;
 *   event?: Event;
 *   source?: ChangeSource;
 * }} IconPickerOpenChangeOptions
 */

// Cells rendered at a time; more render as the grid scrolls.
const BATCH = 240;
const DEFAULT_COLUMNS = 8;
const SVG_NS = "http://www.w3.org/2000/svg";

/** @param {number} value */
const formatNumber = (value) => value.toLocaleString("en");

/** @param {string | null} value */
const parseModal = (value) => {
  if (value === null) return undefined;
  if (value === "false") return false;
  if (value === "trap-focus") return "trap-focus";
  return true;
};

/**
 * Parses icon markup from a string or `icons-url` response. Only markup with an `<svg>` root is
 * accepted, and scripts, foreign objects, event handler attributes and `javascript:` links are
 * removed.
 * @param {string} markup
 * @returns {SVGSVGElement | null}
 */
export function sanitizeSvg(markup) {
  const doc = new DOMParser().parseFromString(markup, "image/svg+xml");
  const root = doc.documentElement;
  if (
    root.namespaceURI !== SVG_NS ||
    root.localName !== "svg" ||
    doc.getElementsByTagName("parsererror").length > 0
  ) {
    return null;
  }

  for (const element of [root, ...root.querySelectorAll("*")]) {
    if (element.localName === "script" || element.localName === "foreignObject") {
      element.remove();
      continue;
    }

    for (const attribute of [...element.attributes]) {
      const name = attribute.name.toLowerCase();
      const isLink = name === "href" || name.endsWith(":href");
      if (name.startsWith("on") || (isLink && /^\s*javascript:/i.test(attribute.value))) {
        element.removeAttribute(attribute.name);
      }
    }
  }

  root.setAttribute("aria-hidden", "true");
  root.setAttribute("focusable", "false");

  return /** @type {SVGSVGElement} */ (/** @type {unknown} */ (document.importNode(root, true)));
}

/**
 * Normalizes a list of icon inputs (from the `icons` property or JSON payload).
 * @param {readonly unknown[]} list
 * @returns {Icon[]}
 */
function normalizeIcons(list) {
  /** @type {Icon[]} */
  const loaded = [];
  /** @type {Set<string>} */
  const names = new Set();

  for (const raw of list) {
    const item = /** @type {Record<string, unknown> | null} */ (
      raw && typeof raw === "object" ? raw : null
    );
    if (!item || typeof item.name !== "string" || !item.name) continue;
    if (names.has(item.name)) continue;

    /** @type {SVGSVGElement | null} */
    let svg = null;
    if (typeof item.svg === "string") {
      svg = sanitizeSvg(item.svg);
    } else if (item.svg instanceof SVGSVGElement) {
      svg = /** @type {SVGSVGElement} */ (document.importNode(item.svg, true));
      svg.setAttribute("aria-hidden", "true");
      svg.setAttribute("focusable", "false");
    }
    if (!svg) continue;

    const keywords = Array.isArray(item.keywords)
      ? item.keywords
          .filter(/** @param {unknown} keyword */ (keyword) => typeof keyword === "string")
          .map(/** @param {string} keyword */ (keyword) => keyword.toLowerCase())
      : [];

    names.add(item.name);
    loaded.push({ name: item.name, svg, keywords });
  }

  return loaded;
}

/**
 * Standalone ui-sdk Icon Picker primitive.
 *
 * Composition:
 * ```text
 * ui-sa-icon-picker
 * ├── ui-sa-icon-picker-trigger
 * │   └── button
 * │       └── ui-sa-icon-picker-value
 * └── ui-sa-icon-picker-content
 *     ├── ui-sa-icon-picker-search
 *     │   └── input
 *     ├── ui-sa-icon-picker-scroll       (optional)
 *     │   └── ui-sa-icon-picker-grid
 *     ├── ui-sa-icon-picker-name
 *     ├── ui-sa-icon-picker-count
 *     └── ui-sa-icon-picker-clear
 *         └── button
 * ```
 *
 * Supply icons via the `icons` property, a `<template>` of `<svg data-icon-name="...">` elements,
 * or `icons-url` (fetched lazily on first open). Omit `trigger` and `content` to render an
 * always-visible searchable grid, or use `layout="inline"` with native radio tiles.
 */
export const iconPicker = definePrimitive({
  name: "icon-picker",
  options: {
    value: "string",
    defaultValue: "string",
    onValueChange: "callback",
    open: "boolean",
    defaultOpen: "boolean",
    onOpenChange: "callback",
    onOpenChangeComplete: "callback",
    modal: parseModal,
    presentation: "string",
    dismissible: "boolean",
    onDismissAttempt: "callback",
    container: "value",
    layout: "string",
    placeholder: "string",
    iconsUrl: "string",
    icons: "value",
    name: "string",
    form: "string",
    disabled: "boolean",
    readOnly: "boolean",
    required: "boolean",
  },
  controlled: ["value", "open"],
  live: ["focused", "hovered"],
  state: (/** @type {IconPickerOptions} */ options) => ({
    ...popupState(options),
    value: options.value ?? options.defaultValue ?? "",
    query: "",
    focused: /** @type {string | null} */ (null),
    hovered: /** @type {string | null} */ (null),
    loading: false,
    error: false,
  }),
  sync: (options) => {
    /** @type {Partial<IconPickerState>} */
    const next = {};
    if (options.value !== undefined) next.value = options.value;
    if (options.open !== undefined) next.open = options.open;
    return next;
  },
  api: (context) => {
    const { store } = context;
    const change = createChange(context);
    const popup = createPopup(context, { preset: popoverPreset });
    const initialDefaultValue = context.options().defaultValue ?? context.options().value ?? "";

    /** @type {Icon[] | null} */
    let icons = Array.isArray(context.options().icons)
      ? normalizeIcons(context.options().icons)
      : null;
    /** @type {IconInput[] | undefined} */
    let lastIconsOption = context.options().icons;
    /** @type {Icon[]} */
    let filtered = [];
    /** @type {Promise<void> | null} */
    let loadingPromise = null;
    let rendered = 0;
    let columns = DEFAULT_COLUMNS;
    /** @type {HTMLElement | null} */
    let rootEl = null;
    /** @type {HTMLElement | null} */
    let gridEl = null;
    /** @type {HTMLElement | null} */
    let scrollEl = null;
    /** @type {HTMLInputElement | null} */
    let searchInput = null;
    /** @type {HTMLElement | null} */
    let valueEl = null;
    /** @type {HTMLElement | null} */
    let nameEl = null;
    /** @type {HTMLElement | null} */
    let countEl = null;
    /** @type {IntersectionObserver | null} */
    let observer = null;
    /** @type {Array<() => void>} */
    let cellCleanups = [];
    /** @type {Map<string, HTMLButtonElement>} */
    const cellElements = new Map();

    const getLayout = () => (context.options().layout === "inline" ? "inline" : "picker");
    const isFieldsetDisabled = () => Boolean(rootEl?.closest("fieldset:disabled"));
    const isDisabled = () => Boolean(context.options().disabled) || isFieldsetDisabled();
    const isReadOnly = () => !isDisabled() && Boolean(context.options().readOnly);
    const isRequired = () => Boolean(context.options().required);
    const hasPopupContent = () =>
      Boolean(rootEl?.querySelector("ui-sa-icon-picker-content") ?? context.element("content"));

    const getScrollContainer = () => {
      if (scrollEl) return scrollEl;
      if (!gridEl) return null;
      const overflowY = getComputedStyle(gridEl).overflowY;
      if (overflowY === "auto" || overflowY === "scroll") return gridEl;
      return gridEl.parentElement;
    };

    const measureColumns = () => {
      if (!gridEl) return columns;
      const template = getComputedStyle(gridEl).gridTemplateColumns;
      if (!template || template === "none") return columns;
      const count = template.split(" ").filter(Boolean).length;
      if (count > 0) columns = count;
      return columns;
    };

    const clearCells = () => {
      observer?.disconnect();
      for (const cleanup of cellCleanups) cleanup();
      cellCleanups = [];
      cellElements.clear();
      rendered = 0;
      gridEl?.replaceChildren();
    };

    /**
     * Reads icons synchronously from a `<template>` inside the root, if present.
     * @returns {Icon[] | null}
     */
    const readTemplateIcons = () => {
      if (!rootEl) return null;
      const template = /** @type {HTMLTemplateElement | null} */ (
        rootEl.querySelector('template[data-slot="icon-picker-icons"], template')
      );
      if (!template) return null;

      const svgs = [
        .../** @type {NodeListOf<SVGSVGElement>} */ (
          template.content.querySelectorAll("svg[data-icon-name]")
        ),
      ];
      if (svgs.length === 0) return null;

      return svgs.map((svg) => ({
        name: svg.dataset.iconName ?? "",
        svg: document.importNode(svg, true),
        keywords: (svg.dataset.iconKeywords ?? "")
          .split(",")
          .filter(Boolean)
          .map((keyword) => keyword.toLowerCase()),
      }));
    };

    /** @returns {Promise<Icon[]>} */
    const fetchIcons = async () => {
      const fromProp = context.options().icons;
      if (Array.isArray(fromProp)) return normalizeIcons(fromProp);

      const fromTemplate = readTemplateIcons();
      if (fromTemplate) return fromTemplate;

      const url = context.options().iconsUrl;
      if (!url) return [];

      const response = await fetch(url, {
        headers: { Accept: "application/json" },
        credentials: "same-origin",
      });
      if (!response.ok) throw new Error(`The icons request failed with ${response.status}.`);

      const payload = await response.json();
      if (!Array.isArray(payload?.icons)) throw new Error("The icons response has no icons array.");

      return normalizeIcons(payload.icons);
    };

    const loadIcons = () => {
      if (icons) return Promise.resolve();

      const fromProp = context.options().icons;
      if (Array.isArray(fromProp)) {
        icons = normalizeIcons(fromProp);
        store.set({ loading: false, error: false });
        return Promise.resolve();
      }

      const fromTemplate = readTemplateIcons();
      if (fromTemplate) {
        icons = fromTemplate;
        store.set({ loading: false, error: false });
        return Promise.resolve();
      }

      if (!context.options().iconsUrl) {
        icons = [];
        store.set({ loading: false, error: false });
        return Promise.resolve();
      }

      if (!loadingPromise) {
        store.set({ loading: true, error: false });
        loadingPromise = fetchIcons()
          .then((loaded) => {
            icons = loaded;
            store.set({ loading: false, error: false });
          })
          .catch(() => {
            store.set({ loading: false, error: true });
          })
          .finally(() => {
            loadingPromise = null;
          });
      }

      return loadingPromise;
    };

    const roving = createRovingFocus(context, {
      slot: "cell",
      key: "focused",
      preferred: (item) => item.key === store.get().value,
      move: (event, { from, items, rtl }) => {
        if (event.altKey) return undefined;

        const index = items.findIndex((item) => item.key === from.key);
        if (index < 0) return undefined;

        const cols = measureColumns();
        const row = Math.floor(index / cols);
        const lastRowStart = Math.floor((filtered.length - 1) / cols) * cols;
        const corner = event.ctrlKey || event.metaKey;

        /** @type {number | undefined} */
        let target;
        switch (event.key) {
          case "ArrowRight":
            if (corner) return undefined;
            target = index + (rtl ? -1 : 1);
            break;
          case "ArrowLeft":
            if (corner) return undefined;
            target = index + (rtl ? 1 : -1);
            break;
          case "ArrowDown":
            if (corner) return undefined;
            if (row * cols < lastRowStart) {
              target = Math.min(index + cols, filtered.length - 1);
            } else {
              return from.key;
            }
            break;
          case "ArrowUp":
            if (corner) return undefined;
            target = index - cols;
            break;
          case "Home":
            target = corner ? 0 : row * cols;
            break;
          case "End":
            target = corner
              ? filtered.length - 1
              : Math.min((row + 1) * cols - 1, filtered.length - 1);
            break;
          default:
            return undefined;
        }

        if (target < 0 || target >= filtered.length) return from.key;

        while (target >= rendered - cols && rendered < filtered.length) {
          renderMore();
        }

        return filtered[target]?.name ?? from.key;
      },
    });

    /**
     * Appends the next batch of cells grouped into ARIA `row` wrappers (`display: contents`).
     */
    const renderMore = () => {
      if (!gridEl) return;
      const start = rendered;
      const end = Math.min(filtered.length, start + BATCH);
      if (start >= end) return;

      gridEl.querySelector("[data-sentinel]")?.remove();
      const cols = measureColumns();
      const currentState = store.get();
      const currentValue = currentState.value;

      /** @type {HTMLElement | null} */
      let currentRow = /** @type {HTMLElement | null} */ (
        gridEl.lastElementChild?.getAttribute("role") === "row" ? gridEl.lastElementChild : null
      );

      for (let i = start; i < end; i++) {
        const icon = filtered[i];
        if (!currentRow || currentRow.childElementCount >= cols) {
          currentRow = document.createElement("div");
          currentRow.setAttribute("role", "row");
          currentRow.style.display = "contents";
          gridEl.append(currentRow);
        }

        const isSelected = icon.name === currentValue;
        const cell = document.createElement("button");
        cell.type = "button";
        cell.dataset.slot = "icon-picker-cell";
        cell.dataset.icon = icon.name;
        cell.title = icon.name;
        cell.setAttribute("role", "gridcell");
        cell.setAttribute("aria-label", icon.name);
        cell.setAttribute("aria-selected", String(isSelected));
        cell.toggleAttribute("data-selected", isSelected);
        const item = { key: icon.name, props: { value: icon.name } };
        cell.tabIndex = Number(roving.tabIndex(currentState, item));
        cell.append(icon.svg.cloneNode(true));

        currentRow.append(cell);
        cellElements.set(icon.name, cell);
        cellCleanups.push(roving.bind(cell, item));
      }

      rendered = end;

      const scrollRoot = getScrollContainer();
      if (end < filtered.length && scrollRoot) {
        const sentinel = document.createElement("div");
        sentinel.dataset.sentinel = "";
        sentinel.style.gridColumn = "1 / -1";
        sentinel.style.height = "1px";
        gridEl.append(sentinel);

        observer ??= new IntersectionObserver(
          (entries) => {
            if (entries.some((entry) => entry.isIntersecting)) renderMore();
          },
          { root: scrollRoot, rootMargin: "200px" },
        );
        observer.disconnect();
        observer.observe(sentinel);
      }
    };

    /**
     * Re-chunks existing cells into `role="row"` containers when the responsive grid column count
     * changes, keeping keyboard focus intact.
     */
    const regroupRows = () => {
      if (!gridEl || rendered === 0) return;
      const previousCols = columns;
      const nextCols = measureColumns();
      if (nextCols === previousCols) return;

      const active = document.activeElement;
      const keepFocus = active instanceof HTMLElement && gridEl.contains(active);
      const sentinel = gridEl.querySelector("[data-sentinel]");
      const cells = [...cellElements.values()];

      gridEl.replaceChildren();
      for (let i = 0; i < cells.length; i += nextCols) {
        const row = document.createElement("div");
        row.setAttribute("role", "row");
        row.style.display = "contents";
        row.append(...cells.slice(i, i + nextCols));
        gridEl.append(row);
      }
      if (sentinel) gridEl.append(sentinel);

      if (keepFocus && document.activeElement !== active) active.focus();
    };

    const syncCellAttributes = () => {
      const state = store.get();
      for (const [iconName, cell] of cellElements) {
        const isSelected = iconName === state.value;
        cell.setAttribute("aria-selected", String(isSelected));
        cell.toggleAttribute("data-selected", isSelected);
        const item = { key: iconName, props: { value: iconName } };
        cell.tabIndex = Number(roving.tabIndex(state, item));
      }
    };

    const filterIcons = () => {
      if (!icons || !gridEl) return;

      const rawQuery = store.get().query;
      const normalized = rawQuery.trim().toLowerCase().replace(/\s+/g, " ");
      let list = normalized ? search(icons, normalized) : icons;

      // With no search, the chosen icon comes first so it's in view
      const current = icons.find((icon) => icon.name === store.get().value);
      if (!normalized && current) list = [current, ...list.filter((icon) => icon !== current)];

      filtered = list;
      clearCells();
      const scrollRoot = getScrollContainer();
      if (scrollRoot) scrollRoot.scrollTop = 0;
      store.set({ focused: null, hovered: null });

      if (list.length === 0) {
        const empty = document.createElement("div");
        empty.dataset.slot = "icon-picker-empty";
        empty.textContent = normalized ? `No icons match “${rawQuery.trim()}”.` : "No icons.";
        gridEl.append(empty);
        return;
      }

      renderMore();
      syncCellAttributes();
    };

    const getStatusCountText = () => {
      const state = store.get();
      if (state.loading) return "Loading icons…";
      if (state.error) return "Couldn't load the icons.";
      if (!icons) return "";
      const normalized = state.query.trim().toLowerCase().replace(/\s+/g, " ");
      return normalized
        ? `${formatNumber(filtered.length)} of ${formatNumber(icons.length)}`
        : `${formatNumber(filtered.length)} icons`;
    };

    const syncStatus = () => {
      const state = store.get();
      if (nameEl) {
        const shown = state.loading || state.error ? "" : (state.hovered ?? state.value);
        nameEl.textContent = state.loading || state.error ? "" : shown || "No icon";
        nameEl.toggleAttribute("data-name", !state.loading && !state.error && Boolean(shown));
      }
      if (countEl) {
        countEl.textContent = getStatusCountText();
      }
    };

    /** @param {string} name */
    const findIcon = (name) => {
      if (!icons) {
        const fromTemplate = readTemplateIcons();
        if (fromTemplate) icons = fromTemplate;
      }
      return icons?.find((icon) => icon.name === name) ?? null;
    };

    const syncValueDisplay = () => {
      if (!valueEl) return;

      const name = store.get().value;
      const placeholder =
        valueEl.getAttribute("placeholder") ?? context.options().placeholder ?? "";

      let text = /** @type {HTMLElement | null} */ (
        valueEl.querySelector('[data-slot="icon-picker-text"]')
      );

      // Before icons finish loading from icons-url, preserve server-rendered markup when unchanged.
      if (
        name &&
        !icons &&
        text &&
        text.textContent === name &&
        !text.hasAttribute("data-placeholder")
      ) {
        return;
      }

      if (!text) {
        text = document.createElement("span");
        text.dataset.slot = "icon-picker-text";
        valueEl.replaceChildren(text);
      } else {
        while (text.previousElementSibling) text.previousElementSibling.remove();
      }

      if (!name) {
        text.setAttribute("data-placeholder", "");
        text.textContent = placeholder;
        return;
      }

      const icon = findIcon(name);
      /** @type {Element} */
      let glyph;
      if (icon) {
        glyph = /** @type {Element} */ (icon.svg.cloneNode(true));
      } else {
        glyph = document.createElement("span");
        glyph.setAttribute("data-slot", "icon-picker-missing");
        glyph.setAttribute("aria-hidden", "true");
      }

      text.before(glyph);
      text.removeAttribute("data-placeholder");
      text.textContent = name;
    };

    /**
     * @param {string} nextValue
     * @param {IconPickerValueChangeOptions} [options]
     */
    const setValue = (nextValue, options = {}) => {
      if (isDisabled() || isReadOnly()) return false;
      const normalized = nextValue ?? "";
      if (normalized === "" && isRequired()) return false;
      if (normalized === store.get().value) return true;

      return change("value", normalized, {
        reason: options.reason ?? "imperative",
        event: options.event,
        source: options.source,
      });
    };

    /** @param {IconPickerValueChangeOptions} [options] */
    const clear = (options = {}) =>
      setValue("", {
        reason: options.reason ?? "imperative",
        event: options.event,
        source: options.source,
      });

    /**
     * @param {boolean} nextOpen
     * @param {IconPickerOpenChangeOptions} [options]
     */
    const setOpen = (nextOpen, options) => {
      if (nextOpen && (getLayout() === "inline" || isDisabled() || isReadOnly())) return false;
      return popup.setOpen(nextOpen, options);
    };

    /** @param {Parameters<typeof popup.open>[0]} [options] */
    const open = (options) => {
      if (getLayout() === "inline" || isDisabled() || isReadOnly()) {
        return Promise.resolve({ reason: "imperative", source: "programmatic" });
      }
      return popup.open(options);
    };

    /** @param {IconPickerOpenChangeOptions} [options] */
    const close = (options) => popup.close(options);

    /** @param {IconPickerOpenChangeOptions} [options] */
    const toggle = (options) => {
      if (!store.get().open && (getLayout() === "inline" || isDisabled() || isReadOnly())) {
        return false;
      }
      return popup.toggle(options);
    };

    /**
     * Picks an icon (or clears when empty) and closes the popup when open.
     * @param {string} name
     * @param {IconPickerValueChangeReason} reason
     * @param {Event} [event]
     */
    const pick = (name, reason, event) => {
      const changed = setValue(name, { reason, event });
      if (changed && store.get().open) {
        popup.close({ reason: reason === "reset" ? "imperative" : reason, event });
      }
      return changed;
    };

    /** @param {string} query */
    const setQuery = (query) => {
      store.set({ query });
      if (searchInput && searchInput.value !== query) searchInput.value = query;
      if (icons) filterIcons();
      syncStatus();
    };

    /** @param {string | null} name */
    const setHovered = (name) => {
      if (store.get().hovered !== name) store.set({ hovered: name });
    };

    const focusGrid = () => {
      if (filtered.length === 0) return;
      roving.focus();
    };

    const focusSearch = () => {
      searchInput?.focus();
    };

    const focus = () => {
      if (getLayout() === "inline" && rootEl) {
        const radio = /** @type {HTMLInputElement | null} */ (
          rootEl.querySelector('input[type="radio"]:checked') ??
          rootEl.querySelector('input[type="radio"]')
        );
        radio?.focus();
        return;
      }

      if (context.element("trigger")) {
        popup.focus();
        return;
      }

      if (searchInput) {
        searchInput.focus();
        return;
      }

      focusGrid();
    };

    /** Returns the available icon names for agent inspection. */
    const getIcons = () => {
      if (icons) return icons.map((icon) => icon.name);
      const fromTemplate = readTemplateIcons();
      if (fromTemplate) return fromTemplate.map((icon) => icon.name);
      if (rootEl && getLayout() === "inline") {
        return [
          .../** @type {NodeListOf<HTMLInputElement>} */ (
            rootEl.querySelectorAll('input[type="radio"]')
          ),
        ].map((input) => input.value);
      }
      return [];
    };

    const reset = () => {
      if (isDisabled() || isReadOnly()) return false;
      if (initialDefaultValue === store.get().value) return true;
      return change("value", initialDefaultValue, { reason: "reset" });
    };

    context.onOptions((options) => {
      if (options.icons !== lastIconsOption) {
        lastIconsOption = options.icons;
        icons = Array.isArray(options.icons) ? normalizeIcons(options.icons) : null;
        if (icons && (store.get().open || !hasPopupContent())) {
          filterIcons();
        }
        syncValueDisplay();
        syncStatus();
      }
    });

    context.onDestroy(() => {
      clearCells();
      observer = null;
      rootEl = null;
      gridEl = null;
      scrollEl = null;
      searchInput = null;
      valueEl = null;
      nameEl = null;
      countEl = null;
    });

    return {
      ...popup,
      getValue: () => store.get().value,
      setValue,
      clear,
      setOpen,
      open,
      close,
      toggle,
      focus,
      search: setQuery,
      getIcons,
      // Keep `internal` as `popup.internal` for `popupTrigger` and `popupContent`.
      internal: popup.internal,
      picker: {
        roving,
        getLayout,
        isDisabled,
        isReadOnly,
        isRequired,
        hasPopupContent,
        loadIcons,
        filterIcons,
        regroupRows,
        syncCellAttributes,
        syncStatus,
        syncValueDisplay,
        hasLoadedIcons: () => icons !== null,
        firstFiltered: () => filtered[0]?.name ?? null,
        measureColumns,
        pick,
        reset,
        setQuery,
        setHovered,
        focusGrid,
        focusSearch,
        /** @param {HTMLElement | null} el */
        setRootEl: (el) => {
          rootEl = el;
        },
        /** @param {HTMLElement | null} el */
        setGridEl: (el) => {
          gridEl = el;
        },
        /** @param {HTMLElement | null} el */
        setScrollEl: (el) => {
          scrollEl = el;
        },
        /** @param {HTMLInputElement | null} el */
        setSearchInput: (el) => {
          searchInput = el;
        },
        /** @param {HTMLElement | null} el */
        setValueEl: (el) => {
          valueEl = el;
        },
        /** @param {HTMLElement | null} el */
        setNameEl: (el) => {
          nameEl = el;
        },
        /** @param {HTMLElement | null} el */
        setCountEl: (el) => {
          countEl = el;
        },
        clearCells,
      },
    };
  },
  slots: (slot) => {
    const baseTrigger = popupTrigger(slot);
    const baseContent = popupContent(slot);

    return {
      root: slot({
        attrs: (state, { api }) => {
          const layout = api.picker.getLayout();
          return {
            "data-layout": layout,
            ...(layout === "picker" ? openAttrs(state.open) : {}),
            "data-empty": state.value ? undefined : "",
            "data-disabled": api.picker.isDisabled() ? "" : undefined,
            "data-readonly": api.picker.isReadOnly() ? "" : undefined,
            "data-required": api.picker.isRequired() ? "" : undefined,
          };
        },
        bind: (el, part) => {
          const { api, store } = part;
          api.picker.setRootEl(el);

          /** @type {HTMLInputElement | null} */
          let ownedHidden = null;

          const getHiddenInput = () => {
            const existing = /** @type {HTMLInputElement | null} */ (
              el.querySelector('input[type="hidden"][data-slot="icon-picker-input"]') ??
              el.querySelector('input[type="hidden"][data-slot="icon-picker-value"]')
            );
            if (existing) return existing;

            const name = el.getAttribute("name");
            if (!name || api.picker.getLayout() === "inline") return null;

            if (!ownedHidden) {
              ownedHidden = document.createElement("input");
              ownedHidden.type = "hidden";
              ownedHidden.dataset.slot = "icon-picker-input";
              ownedHidden.name = name;
              const formId = el.getAttribute("form");
              if (formId) ownedHidden.setAttribute("form", formId);
              ownedHidden.value = store.get().value;
              ownedHidden.disabled = api.picker.isDisabled();
              el.prepend(ownedHidden);
            }
            return ownedHidden;
          };

          /**
           * @param {string} value
           * @param {boolean} emitEvents
           */
          const syncFormControls = (value, emitEvents) => {
            const hidden = getHiddenInput();

            if (api.picker.getLayout() === "inline") {
              const radios = [
                .../** @type {NodeListOf<HTMLInputElement>} */ (
                  el.querySelectorAll('input[type="radio"]')
                ),
              ];
              let matched = false;
              for (const radio of radios) {
                const shouldCheck = radio.value === value;
                radio.checked = shouldCheck;
                if (shouldCheck) matched = true;
              }
              if (hidden) {
                hidden.value = matched ? "" : value;
                hidden.disabled = matched || api.picker.isDisabled();
                if (emitEvents && !matched) {
                  hidden.dispatchEvent(new Event("input", { bubbles: true }));
                  hidden.dispatchEvent(new Event("change", { bubbles: true }));
                }
              }
              return;
            }

            if (hidden) {
              hidden.value = value;
              hidden.disabled = api.picker.isDisabled();
              if (emitEvents) {
                hidden.dispatchEvent(new Event("input", { bubbles: true }));
                hidden.dispatchEvent(new Event("change", { bubbles: true }));
              }
            }
            api.picker.syncValueDisplay();
          };

          // Ensure standalone `<ui-sa-icon-picker name="...">` creates its hidden input up front.
          getHiddenInput();

          // Inline radio tile handlers (click selected tile again to clear optional fields)
          let wasChecked = false;
          /** @param {PointerEvent} event */
          const onInlinePointerDown = (event) => {
            if (api.picker.getLayout() !== "inline" || api.picker.isReadOnly()) return;
            const input = /** @type {HTMLInputElement | null} */ (
              /** @type {Element} */ (event.target)
                .closest('[data-slot="toggle-group-item"]')
                ?.querySelector('input[type="radio"]')
            );
            wasChecked = input?.checked ?? false;
          };

          /** @param {MouseEvent} event */
          const onInlineClick = (event) => {
            if (api.picker.getLayout() !== "inline" || api.picker.isReadOnly()) return;
            const input = /** @type {HTMLInputElement} */ (event.target);
            if (input.type !== "radio") return;

            const previouslyChecked = wasChecked;
            wasChecked = false;
            if (!previouslyChecked || api.picker.isRequired() || input.disabled) return;

            const cleared = api.clear({ reason: "item-press", event });
            if (!cleared) {
              input.checked = true;
            }
          };

          /** @param {Event} event */
          const onInlineChange = (event) => {
            if (api.picker.getLayout() !== "inline" || api.picker.isReadOnly()) return;
            const input = /** @type {HTMLInputElement} */ (event.target);
            if (input.type !== "radio") return;

            const allowed = api.setValue(input.value, { reason: "item-press", event });
            if (!allowed) {
              syncFormControls(store.get().value, false);
            }
          };

          const form = el.closest("form");
          const onFormReset = () => {
            queueMicrotask(() => api.picker.reset());
          };

          el.addEventListener("pointerdown", onInlinePointerDown);
          el.addEventListener("click", onInlineClick);
          el.addEventListener("change", onInlineChange);
          form?.addEventListener("reset", onFormReset);

          let previousValue = store.get().value;
          let previousOpen = store.get().open;
          let previousLoading = store.get().loading;
          let previousError = store.get().error;

          const openAndLoad = () => {
            api.picker.setQuery("");
            void api.picker.loadIcons().then(() => {
              api.picker.syncValueDisplay();
              if ((store.get().open || !api.picker.hasPopupContent()) && !store.get().error) {
                api.picker.filterIcons();
              }
              api.picker.syncStatus();
            });
          };

          const unsubscribe = store.subscribe(() => {
            const state = store.get();

            if (state.value !== previousValue) {
              previousValue = state.value;
              syncFormControls(state.value, true);
              if (
                state.value &&
                !api.picker.hasLoadedIcons() &&
                api.picker.getLayout() === "picker"
              ) {
                void api.picker.loadIcons().then(() => api.picker.syncValueDisplay());
              }
            }

            if (state.open !== previousOpen) {
              previousOpen = state.open;
              if (state.open) {
                openAndLoad();
              } else {
                api.picker.setHovered(null);
              }
            }

            if (state.loading !== previousLoading || state.error !== previousError) {
              previousLoading = state.loading;
              previousError = state.error;
              if (state.loading || state.error) {
                api.picker.clearCells();
              }
            }

            api.picker.syncCellAttributes();
            api.picker.syncStatus();
          });

          if (store.get().open) {
            openAndLoad();
          }
          api.picker.syncValueDisplay();
          api.picker.syncStatus();

          return () => {
            unsubscribe();
            el.removeEventListener("pointerdown", onInlinePointerDown);
            el.removeEventListener("click", onInlineClick);
            el.removeEventListener("change", onInlineChange);
            form?.removeEventListener("reset", onFormReset);
            ownedHidden?.remove();
            ownedHidden = null;
            api.picker.setRootEl(null);
          };
        },
      }),

      trigger: {
        ...baseTrigger,
        press: (ctx, event) => {
          if (ctx.api.picker.isReadOnly() || ctx.api.picker.getLayout() === "inline") return;
          if (typeof baseTrigger.press === "function") baseTrigger.press(ctx, event);
        },
      },

      value: slot({
        bind: (el, { api }) => {
          api.picker.setValueEl(el);
          api.picker.syncValueDisplay();
          return () => api.picker.setValueEl(null);
        },
      }),

      content: baseContent,

      search: slot({
        on: {
          input: (event, { api }) => {
            const target = /** @type {HTMLInputElement} */ (event.target);
            if (target instanceof HTMLInputElement) api.picker.setQuery(target.value);
          },
          keydown: (event, { api }) => {
            const target = /** @type {HTMLInputElement} */ (event.target);
            if (!(target instanceof HTMLInputElement)) return;

            if (event.key === "ArrowDown") {
              event.preventDefault();
              api.picker.focusGrid();
            } else if (event.key === "Enter") {
              // Enter picks the first match rather than submitting the surrounding form
              event.preventDefault();
              const first = api.picker.firstFiltered();
              if (first) api.picker.pick(first, "item-press", event);
            } else if (event.key === "Escape" && target.value !== "") {
              // First Escape clears the search; second Escape propagates to close the popup
              event.preventDefault();
              event.stopPropagation();
              api.picker.setQuery("");
            }
          },
        },
        bind: (el, { id, api }) => {
          let input = /** @type {HTMLInputElement | null} */ (el.querySelector("input"));
          /** @type {HTMLInputElement | null} */
          let ownedInput = null;
          if (!input) {
            ownedInput = document.createElement("input");
            ownedInput.type = "search";
            ownedInput.placeholder = "Search icons";
            ownedInput.setAttribute("aria-label", "Search icons");
            ownedInput.autocomplete = "off";
            ownedInput.spellcheck = false;
            el.append(ownedInput);
            input = ownedInput;
          }
          if (!input.hasAttribute("aria-controls")) {
            input.setAttribute("aria-controls", `${id}-grid`);
          }
          api.picker.setSearchInput(input);
          return () => {
            ownedInput?.remove();
            api.picker.setSearchInput(null);
          };
        },
      }),

      scroll: slot({
        on: {
          pointerleave: (_event, { el, api }) => {
            if (!el?.contains(document.activeElement)) api.picker.setHovered(null);
          },
        },
        bind: (el, { api }) => {
          api.picker.setScrollEl(el);
          return () => api.picker.setScrollEl(null);
        },
      }),

      grid: slot({
        role: "grid",
        keys: ["ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight", "Home", "End", "Enter", " "],
        attrs: (_state, { id }) => ({
          id: `${id}-grid`,
        }),
        on: {
          click: (event, { api }) => {
            const cell = /** @type {HTMLElement | null} */ (
              /** @type {Element} */ (event.target).closest("[data-icon]")
            );
            if (cell?.dataset.icon) api.picker.pick(cell.dataset.icon, "item-press", event);
          },
          keydown: (event, { api }) => {
            const active = /** @type {HTMLElement | null} */ (
              document.activeElement instanceof HTMLElement
                ? document.activeElement.closest("[data-icon]")
                : null
            );
            if (!active?.dataset.icon) return;

            if (event.key === "Enter" || event.key === " ") {
              event.preventDefault();
              api.picker.pick(active.dataset.icon, "item-press", event);
              return;
            }

            if (event.key === "ArrowUp" && !event.ctrlKey && !event.metaKey && !event.altKey) {
              const items = api.picker.roving.items();
              const index = items.findIndex((item) => item.el === active);
              if (index >= 0 && index < api.picker.measureColumns()) {
                event.preventDefault();
                api.picker.focusSearch();
                return;
              }
            }

            // Typing a character in the grid returns focus to the search box so the character lands there
            if (
              (event.key.length === 1 &&
                event.key !== " " &&
                !event.ctrlKey &&
                !event.metaKey &&
                !event.altKey) ||
              event.key === "Backspace"
            ) {
              api.picker.focusSearch();
              return;
            }

            api.picker.roving.keydown(event, active);
          },
          pointerover: (event, { api }) => {
            const cell = /** @type {HTMLElement | null} */ (
              /** @type {Element} */ (event.target).closest("[data-icon]")
            );
            if (cell?.dataset.icon) api.picker.setHovered(cell.dataset.icon);
          },
          pointerleave: (_event, { el, api }) => {
            if (!el?.contains(document.activeElement)) api.picker.setHovered(null);
          },
          focusin: (event, { api }) => {
            const cell = /** @type {HTMLElement | null} */ (
              /** @type {Element} */ (event.target).closest("[data-icon]")
            );
            if (cell?.dataset.icon) api.picker.setHovered(cell.dataset.icon);
          },
        },
        bind: (el, { api, store }) => {
          api.picker.setGridEl(el);
          const resizeObserver =
            typeof ResizeObserver !== "undefined"
              ? new ResizeObserver(() => api.picker.regroupRows())
              : null;
          resizeObserver?.observe(el);

          // When rendered outside a popup content part (always-visible grid), load immediately.
          if (store.get().open || !el.closest("ui-sa-icon-picker-content")) {
            void api.picker.loadIcons().then(() => {
              api.picker.syncValueDisplay();
              if (!store.get().error) api.picker.filterIcons();
              api.picker.syncStatus();
            });
          }

          return () => {
            resizeObserver?.disconnect();
            api.picker.clearCells();
            api.picker.setGridEl(null);
          };
        },
      }),

      name: slot({
        bind: (el, { api }) => {
          api.picker.setNameEl(el);
          api.picker.syncStatus();
          return () => api.picker.setNameEl(null);
        },
      }),

      count: slot({
        attrs: () => ({ "aria-live": "polite" }),
        bind: (el, { api }) => {
          api.picker.setCountEl(el);
          api.picker.syncStatus();
          return () => api.picker.setCountEl(null);
        },
      }),

      clear: slot({
        present: (_state, { api }) => !api.picker.isRequired(),
        attrs: (_state, { api }) => ({
          type: "button",
          disabled: api.picker.isDisabled() ? "" : undefined,
          "data-disabled": api.picker.isDisabled() ? "" : undefined,
        }),
        press: ({ api }, event) => {
          api.picker.pick("", "clear-press", event);
        },
      }),
    };
  },
  agent: {
    actions: ["setValue", "clear", "open", "close"],
    items: (api) => api.getIcons().map((name) => ({ value: name, label: name })),
  },
});

export const iconPickerParts = createParts(iconPicker, {
  root: {
    tag: "ui-sa-icon-picker",
    display: "block",
    defaults: { dismissible: true },
    kinds: { container: "string", modal: parseModal },
    properties: ["icons"],
    state: {
      value: {
        get: (api) => api.getValue(),
        set: (api, value) => api.setValue(String(value ?? "")),
      },
      open: {
        get: (api) => api.isOpen(),
        set: (api, open) => api.setOpen(Boolean(open)),
      },
    },
    api: [
      "getValue",
      "setValue",
      "clear",
      "isOpen",
      "setOpen",
      "open",
      "close",
      "toggle",
      "focus",
      "search",
    ],
  },
  trigger: {
    tag: "ui-sa-icon-picker-trigger",
    target: wrappedButton,
    display: "contents",
  },
  value: {
    tag: "ui-sa-icon-picker-value",
    display: "contents",
    kinds: { placeholder: "string" },
  },
  content: {
    tag: "ui-sa-icon-picker-content",
    display: "block",
    kinds: {
      anchor: "string",
      container: "string",
      initialFocus: "string",
      finalFocus: "string",
    },
  },
  search: {
    tag: "ui-sa-icon-picker-search",
    display: "block",
  },
  scroll: {
    tag: "ui-sa-icon-picker-scroll",
    display: "block",
  },
  grid: {
    tag: "ui-sa-icon-picker-grid",
    display: "block",
  },
  name: "ui-sa-icon-picker-name",
  count: "ui-sa-icon-picker-count",
  clear: {
    tag: "ui-sa-icon-picker-clear",
    target: wrappedButton,
    display: "contents",
  },
});

// Matches every search term against the name or a keyword. Exact names come first, then names that
// start with the search, then names with a word that does, then the other name matches, then
// keyword matches; each alphabetical.
/**
 * @param {Icon[]} icons
 * @param {string} query
 */
function search(icons, query) {
  const terms = query.split(" ");
  const joined = terms.join("-");
  /** @param {Icon} icon */
  const rank = (icon) => {
    const name = icon.name.toLowerCase();
    const inName = terms.every((term) => name.includes(term));
    if (!inName) {
      const inKeywords = terms.every(
        (term) => name.includes(term) || icon.keywords.some((keyword) => keyword.includes(term)),
      );
      return inKeywords ? 4 : -1;
    }

    if (name === joined) return 0;
    if (name.startsWith(joined)) return 1;
    if (name.includes(`-${joined}`)) return 2;
    return 3;
  };

  return icons
    .map((icon) => ({ icon, rank: rank(icon) }))
    .filter((match) => match.rank >= 0)
    .sort((a, b) => a.rank - b.rank || a.icon.name.localeCompare(b.icon.name))
    .map((match) => match.icon);
}
