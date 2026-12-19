import { createChange, definePrimitive } from "@ui-sdk/core";
import { createParts } from "@ui-sdk/web";
import { TableEditing } from "./ui-sa-table/editing.js";
import { TableFrozenColumns } from "./ui-sa-table/frozen-columns.js";
import { TableRowDetails } from "./ui-sa-table/row-details.js";
import { TableSelection } from "./ui-sa-table/selection.js";

/**
 * @typedef {import("./ui-sa-table/selection.js").TableSelectionChangeDetails} TableSelectionChangeDetails
 * @typedef {import("./ui-sa-table/selection.js").TableSelectionChangeOptions} TableSelectionChangeOptions
 * @typedef {{
 *   host?: HTMLElement;
 *   onSelectedValuesChange?: (values: string[], details: TableSelectionChangeDetails) => void;
 * }} TableOptions
 * @typedef {{
 *   selectedValues: string[];
 * }} TableState
 */

export const table = definePrimitive({
  name: "table-interactivity",
  label: "table",
  options: {
    host: "value",
    onSelectedValuesChange: "callback",
  },
  /**
   * @param {TableOptions} _options
   * @returns {TableState}
   */
  state: (_options) => ({
    selectedValues: [],
  }),
  api: (context) => {
    const change = createChange(context);
    /** @type {HTMLElement | null} */
    let mountedEl = null;
    /** @type {TableSelection | null} */
    let selection = null;
    /** @type {TableRowDetails | null} */
    let rowDetails = null;
    /** @type {TableEditing | null} */
    let editing = null;
    /** @type {TableFrozenColumns | null} */
    let frozenColumns = null;

    const unmount = () => {
      selection?.disconnect();
      selection = null;
      rowDetails?.disconnect();
      rowDetails = null;
      editing?.disconnect();
      editing = null;
      frozenColumns?.disconnect();
      frozenColumns = null;
      mountedEl = null;
    };

    context.onDestroy(unmount);

    /** @param {HTMLElement | undefined} [target] */
    const ensureMounted = (target) => {
      const el = target ?? context.options().host;
      if (!el || !el.isConnected) return;
      if (mountedEl === el) return;
      if (mountedEl) unmount();
      mountedEl = el;
      if (el.hasAttribute("data-selection")) {
        selection = new TableSelection(el, context, change);
        selection.connect();
      }
      if (el.hasAttribute("data-row-details")) {
        rowDetails = new TableRowDetails(el);
        rowDetails.connect();
      }
      if (el.hasAttribute("data-editing")) {
        editing = new TableEditing(el);
        editing.connect();
      }
      if (el.hasAttribute("data-frozen-columns")) {
        frozenColumns = new TableFrozenColumns(el);
        frozenColumns.connect();
      }
    };

    /** @param {HTMLElement} el */
    const mount = (el) => {
      ensureMounted(el);
      return unmount;
    };

    const getSelectedValues = () => {
      ensureMounted();
      return selection?.selectedValues ?? [];
    };

    /**
     * @param {readonly string[]} values
     * @param {TableSelectionChangeOptions} [opts]
     */
    const setSelectedValues = (values, opts) => {
      ensureMounted();
      if (!selection) return false;
      return selection.setSelectedValues(Array.isArray(values) ? values : [], opts);
    };

    /** @param {TableSelectionChangeOptions} [opts] */
    const selectAll = (opts) => {
      ensureMounted();
      return selection?.selectAll(opts) ?? false;
    };

    /** @param {TableSelectionChangeOptions} [opts] */
    const clearSelection = (opts) => {
      ensureMounted();
      return selection?.clearSelection(opts) ?? false;
    };

    const getDetailRows = () => {
      ensureMounted();
      return rowDetails?.detailRows ?? [];
    };

    /** @param {HTMLTableRowElement | string} detailRow */
    const expand = (detailRow) => {
      ensureMounted();
      rowDetails?.expand(detailRow);
    };

    /** @param {HTMLTableRowElement | string} detailRow */
    const collapse = (detailRow) => {
      ensureMounted();
      rowDetails?.collapse(detailRow);
    };

    /** @param {HTMLTableRowElement | string} detailRow */
    const toggle = (detailRow) => {
      ensureMounted();
      rowDetails?.toggle(detailRow);
    };

    const expandAll = () => {
      ensureMounted();
      rowDetails?.expandAll();
    };

    const collapseAll = () => {
      ensureMounted();
      rowDetails?.collapseAll();
    };

    const getAgentItems = () => {
      ensureMounted();
      /** @type {{ value: string; label: string }[]} */
      const items = [];
      const seen = new Set();
      for (const detailRow of getDetailRows()) {
        const row = detailRow.previousElementSibling;
        const value = (row instanceof HTMLElement ? row.dataset.key : undefined) || detailRow.id;
        if (!value || seen.has(value)) continue;
        seen.add(value);
        const label = row?.textContent?.trim().replace(/\s+/g, " ") || value;
        items.push({ value, label });
      }
      if (mountedEl) {
        for (const checkbox of /** @type {NodeListOf<HTMLInputElement>} */ (
          mountedEl.querySelectorAll('tbody input[type="checkbox"][data-row-select]')
        )) {
          if (checkbox.closest("ui-sa-table") !== mountedEl) continue;
          const value = checkbox.value;
          if (!value || seen.has(value)) continue;
          seen.add(value);
          const row = checkbox.closest("tr");
          const label =
            checkbox.getAttribute("aria-label") ||
            row?.textContent?.trim().replace(/\s+/g, " ") ||
            value;
          items.push({ value, label });
        }
      }
      return items;
    };

    return {
      getSelectedValues,
      setSelectedValues,
      selectAll,
      clearSelection,
      getDetailRows,
      expand,
      collapse,
      toggle,
      expandAll,
      collapseAll,
      internal: {
        mount,
        getAgentItems,
      },
    };
  },
  slots: (slot) => ({
    root: slot({
      attrs: () => ({}),
      bind: (el, { api }) => api.internal.mount(el),
    }),
  }),
  agent: {
    actions: [
      "selectAll",
      "clearSelection",
      "setSelectedValues",
      "expand",
      "collapse",
      "toggle",
      "expandAll",
      "collapseAll",
    ],
    items: (api) => api.internal.getAgentItems(),
  },
});

export const tableParts = createParts(table, {
  root: {
    tag: "ui-sa-table",
    display: "block",
    kinds: { host: null },
    options: (el) => ({ host: el }),
    silent: ["onSelectedValuesChange"],
    api: [
      "getSelectedValues",
      "setSelectedValues",
      "selectAll",
      "clearSelection",
      "getDetailRows",
      "expand",
      "collapse",
      "toggle",
      "expandAll",
      "collapseAll",
    ],
  },
});

if (tableParts.Root) {
  Object.defineProperties(tableParts.Root.prototype, {
    selectedValues: {
      get() {
        return this.api?.getSelectedValues() ?? [];
      },
      configurable: true,
    },
    detailRows: {
      get() {
        return this.api?.getDetailRows() ?? [];
      },
      configurable: true,
    },
  });

  tableParts.Root.prototype.expand = function expand(detailRow) {
    this.api?.expand(detailRow);
  };
  tableParts.Root.prototype.collapse = function collapse(detailRow) {
    this.api?.collapse(detailRow);
  };
  tableParts.Root.prototype.toggle = function toggle(detailRow) {
    this.api?.toggle(detailRow);
  };
  tableParts.Root.prototype.expandAll = function expandAll() {
    this.api?.expandAll();
  };
  tableParts.Root.prototype.collapseAll = function collapseAll() {
    this.api?.collapseAll();
  };
}
