import { createSelection } from "@ui-sdk/core";

/**
 * @typedef {"item-press" | "select-all" | "clear" | "imperative"} TableSelectionReason
 * @typedef {import("@ui-sdk/core").ChangeSource} ChangeSource
 * @typedef {import("@ui-sdk/core").ChangeDetails<TableSelectionReason>} TableSelectionChangeDetails
 * @typedef {{ reason: TableSelectionReason; event?: Event; source?: ChangeSource }} TableSelectionChangeDetailsInput
 * @typedef {{ reason?: TableSelectionReason; event?: Event; source?: ChangeSource }} TableSelectionChangeOptions
 * @typedef {{ row: HTMLTableRowElement; selected: boolean; value: string }} RememberedRow
 * @typedef {{
 *   store: import("@ui-sdk/core").Store<{ selectedValues: string[] }>;
 *   options: () => { onSelectedValuesChange?: (value: string[], details: TableSelectionChangeDetails) => void };
 *   onDestroy: (cleanup: () => void) => void;
 * }} TableSelectionContext
 */

/**
 * @param {readonly string[]} a
 * @param {readonly string[]} b
 */
function sameValues(a, b) {
  if (a.length !== b.length) return false;
  for (let i = 0; i < a.length; i++) {
    if (a[i] !== b[i]) return false;
  }
  return true;
}

export class TableSelection {
  /** @type {HTMLElement} */
  #host;
  /** @type {TableSelectionContext} */
  #context;
  /** @type {(key: "selectedValues", value: string[], details: TableSelectionChangeDetailsInput) => boolean} */
  #change;
  /** @type {import("@ui-sdk/core").SelectionModel} */
  #selection;
  /** @type {Map<string, RememberedRow>} */
  #remembered = new Map();
  /** @type {HTMLInputElement | null} */
  #shiftClickTarget = null;
  #syncScheduled = false;
  #mutationObserver = new MutationObserver((records) => {
    if (records.some((record) => record.type === "childList")) this.#scheduleSync();
  });

  /**
   * @param {HTMLElement} host
   * @param {TableSelectionContext} context
   * @param {(key: "selectedValues", value: string[], details: TableSelectionChangeDetailsInput) => boolean} change
   */
  constructor(host, context, change) {
    this.#host = host;
    this.#context = context;
    this.#change = change;
    this.#selection = createSelection(context, {
      key: "selectedValues",
      multiple: () => true,
      order: () => this.#order(),
      selectable: (value) => this.#isSelectable(value),
      set: (value, details) =>
        this.#applySelection(value, {
          reason: /** @type {TableSelectionReason} */ (details.reason),
          event: details.event,
        }),
    });
  }

  connect() {
    this.#host.addEventListener("click", this.#onClick);
    this.#host.addEventListener("change", this.#onChange);
    this.#mutationObserver.observe(this.#host, { childList: true, subtree: true });
    this.#syncState();
  }

  disconnect() {
    this.#host.removeEventListener("click", this.#onClick);
    this.#host.removeEventListener("change", this.#onChange);
    this.#mutationObserver.disconnect();
    this.#shiftClickTarget = null;
  }

  /** @returns {string[]} */
  get selectedValues() {
    return [
      ...this.#rowCheckboxes
        .filter((checkbox) => checkbox.checked)
        .map((checkbox) => checkbox.value),
      ...this.#editingRows.filter((entry) => entry.selected).map((entry) => entry.value),
    ];
  }

  /** @param {TableSelectionChangeOptions} [opts] */
  selectAll(opts) {
    const next = [...this.#disabledCheckedValues()];
    const seen = new Set(next);
    for (const value of this.#order()) {
      if (!seen.has(value) && this.#isSelectable(value)) {
        seen.add(value);
        next.push(value);
      }
    }
    this.#selection.setAnchor(null);
    return this.#applySelection(next, {
      reason: opts?.reason ?? "select-all",
      event: opts?.event,
      source: opts?.source,
    });
  }

  /** @param {TableSelectionChangeOptions} [opts] */
  clearSelection(opts) {
    const next = this.#disabledCheckedValues();
    this.#selection.setAnchor(null);
    return this.#applySelection(next, {
      reason: opts?.reason ?? "clear",
      event: opts?.event,
      source: opts?.source,
    });
  }

  /**
   * @param {readonly string[]} values
   * @param {TableSelectionChangeOptions} [opts]
   */
  setSelectedValues(values, opts) {
    const requested = new Set(values.map(String));
    const next = [];
    const seen = new Set();

    for (const checkbox of this.#rowCheckboxes) {
      const checked = checkbox.disabled ? checkbox.checked : requested.has(checkbox.value);
      if (checked && !seen.has(checkbox.value)) {
        seen.add(checkbox.value);
        next.push(checkbox.value);
      }
    }
    for (const entry of this.#editingRows) {
      if (requested.has(entry.value) && !seen.has(entry.value)) {
        seen.add(entry.value);
        next.push(entry.value);
      }
    }

    this.#selection.setAnchor(null);
    return this.#applySelection(next, {
      reason: opts?.reason ?? "imperative",
      event: opts?.event,
      source: opts?.source,
    });
  }

  /** @returns {RememberedRow[]} */
  get #editingRows() {
    return Array.from(this.#remembered.values()).filter(
      (entry) => entry.row.isConnected && entry.row.hasAttribute("data-editing"),
    );
  }

  /** @returns {HTMLInputElement | null} */
  get #selectAll() {
    return (
      Array.from(
        /** @type {NodeListOf<HTMLInputElement>} */ (
          this.#host.querySelectorAll('thead input[type="checkbox"]')
        ),
      ).find((checkbox) => this.#owns(checkbox)) ?? null
    );
  }

  /** @returns {HTMLInputElement[]} */
  get #rowCheckboxes() {
    return Array.from(
      /** @type {NodeListOf<HTMLInputElement>} */ (
        this.#host.querySelectorAll('tbody input[type="checkbox"][data-row-select]')
      ),
    ).filter((checkbox) => this.#owns(checkbox));
  }

  /** @returns {string[]} */
  #disabledCheckedValues() {
    return this.#rowCheckboxes
      .filter((checkbox) => checkbox.disabled && checkbox.checked)
      .map((checkbox) => checkbox.value);
  }

  /** @returns {string[]} */
  #order() {
    /** @type {string[]} */
    const values = [];
    /** @type {Map<HTMLTableRowElement, RememberedRow>} */
    const editingByRow = new Map();
    for (const entry of this.#editingRows) editingByRow.set(entry.row, entry);

    for (const row of /** @type {NodeListOf<HTMLTableRowElement>} */ (
      this.#host.querySelectorAll("tbody > tr")
    )) {
      if (!this.#ownsRow(row)) continue;
      const editing = editingByRow.get(row);
      if (editing) {
        values.push(editing.value);
        continue;
      }
      const checkbox = /** @type {HTMLInputElement | null} */ (
        row.querySelector('input[type="checkbox"][data-row-select]')
      );
      if (checkbox && this.#owns(checkbox)) values.push(checkbox.value);
    }
    return values;
  }

  /** @param {string} value */
  #isSelectable(value) {
    if (this.#rowCheckboxes.some((checkbox) => !checkbox.disabled && checkbox.value === value)) {
      return true;
    }
    return this.#editingRows.some((entry) => entry.value === value);
  }

  /** @param {Element} element */
  #owns(element) {
    if (element.closest("ui-sa-table") !== this.#host) return false;
    const detailRow = element.closest('tr[data-slot="table-row-detail"]');
    return !detailRow || !this.#host.contains(detailRow);
  }

  /** @param {HTMLTableRowElement} row */
  #ownsRow(row) {
    if (row.closest("ui-sa-table") !== this.#host) return false;
    return !row.matches('tr[data-slot="table-row-detail"]');
  }

  /**
   * @param {string[]} nextValues
   * @param {TableSelectionChangeOptions} details
   */
  #applySelection(nextValues, details) {
    const applied = this.#change("selectedValues", nextValues, {
      reason: details.reason ?? "imperative",
      event: details.event,
      source: details.source,
    });
    if (!applied) {
      this.#writeCheckboxes(this.#context.store.get().selectedValues);
      this.#syncState();
      return false;
    }

    this.#writeCheckboxes(nextValues);
    this.#syncState();
    this.#dispatchChange();
    return true;
  }

  /** @param {readonly string[]} values */
  #writeCheckboxes(values) {
    const selected = new Set(values);
    for (const checkbox of this.#rowCheckboxes) {
      if (!checkbox.disabled) checkbox.checked = selected.has(checkbox.value);
    }
    for (const entry of this.#editingRows) {
      entry.selected = selected.has(entry.value);
    }
  }

  #dispatchChange() {
    this.#host.dispatchEvent(
      new CustomEvent("rowselectionchange", {
        bubbles: true,
        detail: { values: this.selectedValues },
      }),
    );
  }

  /** @param {MouseEvent} event */
  #onClick = (event) => {
    const target = event.target;
    if (
      target instanceof HTMLInputElement &&
      target.type === "checkbox" &&
      target.hasAttribute("data-row-select") &&
      this.#owns(target)
    ) {
      this.#shiftClickTarget = event.shiftKey ? target : null;
      queueMicrotask(() => {
        if (this.#shiftClickTarget === target) this.#shiftClickTarget = null;
      });
    }
  };

  /** @param {Event} event */
  #onChange = (event) => {
    const target = event.target;
    if (
      !(target instanceof HTMLInputElement) ||
      target.type !== "checkbox" ||
      !this.#owns(target)
    ) {
      return;
    }

    const shiftKey = this.#shiftClickTarget === target;
    this.#shiftClickTarget = null;

    if (target === this.#selectAll) {
      if (target.checked) this.selectAll({ reason: "select-all", event });
      else this.clearSelection({ reason: "select-all", event });
      return;
    }

    if (!this.#rowCheckboxes.includes(target)) return;

    if (shiftKey && this.#selection.anchor() !== null) {
      this.#selection.extend(target.value, { reason: "item-press", event, additive: true });
      // Browser already toggled the clicked checkbox before `change`; keep it aligned if the range didn't alter store.
      if (target.checked !== this.#selection.isSelected(target.value)) {
        this.#writeCheckboxes(this.#context.store.get().selectedValues);
        this.#syncState();
      }
      return;
    }

    if (target.checked !== this.#selection.isSelected(target.value)) {
      this.#selection.toggle(target.value, { reason: "item-press", event });
      return;
    }

    this.#syncState();
    this.#dispatchChange();
  };

  #scheduleSync() {
    if (this.#syncScheduled) return;
    this.#syncScheduled = true;
    queueMicrotask(() => {
      this.#syncScheduled = false;
      this.#syncState();
    });
  }

  #syncState() {
    const rowCheckboxes = this.#rowCheckboxes;
    /** @type {Map<string, RememberedRow>} */
    const remembered = new Map();
    let selectedCount = 0;
    let count = rowCheckboxes.length;

    for (const row of /** @type {NodeListOf<HTMLTableRowElement>} */ (
      this.#host.querySelectorAll("tr[data-editing]")
    )) {
      const key = row.dataset.key;
      const previous = key === undefined ? undefined : this.#remembered.get(key);
      if (!previous || row.closest("ui-sa-table") !== this.#host) continue;
      remembered.set(key, { ...previous, row });
      count++;
      if (previous.selected) selectedCount++;
    }

    for (const checkbox of rowCheckboxes) {
      const row = checkbox.closest("tr");
      const key = row?.dataset.key;
      if (row && key !== undefined) {
        const previous = this.#remembered.get(key);
        if (previous && previous.row !== row) checkbox.checked = previous.selected;
        remembered.set(key, { row, selected: checkbox.checked, value: checkbox.value });
      }
      if (checkbox.checked) {
        selectedCount++;
        row?.setAttribute("data-state", "selected");
      } else {
        row?.removeAttribute("data-state");
      }
    }

    this.#remembered = remembered;

    const selectAll = this.#selectAll;
    if (selectAll) {
      selectAll.checked = count > 0 && selectedCount === count;
      selectAll.indeterminate = selectedCount > 0 && selectedCount < count;
    }

    const currentValues = this.selectedValues;
    if (!sameValues(this.#context.store.get().selectedValues, currentValues)) {
      this.#context.store.set({ selectedValues: currentValues });
    }
  }
}
