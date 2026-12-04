const EDITING_ROW = "tr[data-editing]";
const CANCEL = "[data-row-cancel]";
const LOCKED = "data-columns-locked";

/**
 * @typedef {object} Widths
 * @property {number} table
 * @property {number[]} heads
 * @property {boolean} fills
 */

export class TableEditing {
  /** @type {HTMLElement} */
  #host;
  /** @type {Map<string, HTMLTableRowElement>} */
  #displayRows = new Map();
  #mutationObserver = new MutationObserver((records) => this.#onMutation(records));
  #resizeObserver = new ResizeObserver(() => this.#track());
  /** @type {Element[]} */
  #observed = [];
  /** @type {Widths | null} */
  #widths = null;
  /** @type {(string | null)[]} */
  #headStyles = [];

  /** @param {HTMLElement} host */
  constructor(host) {
    this.#host = host;
  }

  connect() {
    this.#host.addEventListener("click", this.#onClick, true);
    this.#mutationObserver.observe(this.#host, { childList: true, subtree: true });
    this.#observeHeads();
    this.#track();
    this.#sync();
  }

  disconnect() {
    this.#host.removeEventListener("click", this.#onClick, true);
    this.#mutationObserver.disconnect();
    this.#resizeObserver.disconnect();
    this.#observed = [];
  }

  /** @returns {HTMLTableElement | null} */
  get #table() {
    return (
      Array.from(this.#host.querySelectorAll("table")).find((table) => this.#owns(table)) ?? null
    );
  }

  /** @returns {HTMLTableCellElement[]} */
  get #heads() {
    return Array.from(this.#table?.tHead?.rows[0]?.cells ?? []);
  }

  /** @returns {HTMLTableRowElement[]} */
  get #editingRows() {
    return Array.from(
      /** @type {NodeListOf<HTMLTableRowElement>} */ (this.#host.querySelectorAll(EDITING_ROW)),
    ).filter((row) => this.#owns(row));
  }

  /** @param {Element} element */
  #owns(element) {
    return element.closest("ui-sa-table") === this.#host;
  }

  #observeHeads() {
    const table = this.#table;
    const observed = table ? [table, ...this.#heads] : [];
    if (
      observed.length === this.#observed.length &&
      observed.every((element, index) => element === this.#observed[index])
    ) {
      return;
    }
    this.#resizeObserver.disconnect();
    for (const element of observed) this.#resizeObserver.observe(element);
    this.#observed = observed;
  }

  #track() {
    const table = this.#table;
    if (!table || table.hasAttribute(LOCKED)) return;
    this.#widths = this.#measure(table);
  }

  /**
   * @param {HTMLTableElement} table
   * @returns {Widths}
   */
  #measure(table) {
    const width = table.getBoundingClientRect().width;
    return {
      table: width,
      heads: this.#heads.map((head) => head.getBoundingClientRect().width),
      fills: Math.abs(width - (table.parentElement?.clientWidth ?? 0)) < 1,
    };
  }

  /** @param {MutationRecord[]} records */
  #onMutation(records) {
    /** @type {Map<string, HTMLTableRowElement>} */
    const removed = new Map();
    for (const record of records) {
      for (const node of record.removedNodes) {
        if (
          node instanceof HTMLTableRowElement &&
          node.dataset.key !== undefined &&
          !node.matches(EDITING_ROW) &&
          !node.isConnected
        ) {
          removed.set(node.dataset.key, node);
        }
      }
    }
    for (const row of this.#editingRows) {
      const displayRow = removed.get(row.dataset.key ?? "");
      if (displayRow) this.#displayRows.set(row.dataset.key, displayRow);
    }

    this.#observeHeads();
    this.#sync();
  }

  #sync() {
    const editingRows = this.#editingRows;
    const keys = new Set(editingRows.map((row) => row.dataset.key));
    for (const key of this.#displayRows.keys()) {
      if (!keys.has(key)) this.#displayRows.delete(key);
    }

    if (editingRows.length > 0) this.#lock();
    else this.#release();
  }

  #lock() {
    const table = this.#table;
    const heads = this.#heads;
    if (!table || heads.length === 0 || table.hasAttribute(LOCKED)) return;

    const widths =
      this.#widths?.heads.length === heads.length ? this.#widths : this.#measure(table);
    this.#headStyles = heads.map((head) => head.getAttribute("style"));
    for (const [index, head] of heads.entries()) {
      head.style.width = widths.fills
        ? `${(widths.heads[index] / widths.table) * 100}%`
        : `${widths.heads[index]}px`;
    }
    if (!widths.fills) table.style.width = `${widths.table}px`;
    table.style.tableLayout = "fixed";
    table.setAttribute(LOCKED, "");
  }

  #release() {
    const table = this.#table;
    if (!table?.hasAttribute(LOCKED)) return;

    for (const [index, head] of this.#heads.entries()) {
      const style = this.#headStyles[index];
      if (style == null) head.removeAttribute("style");
      else head.setAttribute("style", style);
    }
    this.#headStyles = [];
    table.style.width = "";
    table.style.tableLayout = "";
    if (table.getAttribute("style") === "") table.removeAttribute("style");
    table.removeAttribute(LOCKED);
  }

  /** @param {MouseEvent} event */
  #onClick = (event) => {
    const target = event.target;
    if (!(target instanceof Element)) return;
    const cancel = target.closest(CANCEL);
    const row = /** @type {HTMLTableRowElement | null} */ (cancel?.closest(EDITING_ROW));
    if (!row || !this.#owns(row)) return;

    const key = row.dataset.key ?? "";
    const displayRow = this.#displayRows.get(key);
    if (!displayRow && key !== "new") return;

    event.preventDefault();
    event.stopPropagation();
    if (displayRow) {
      this.#displayRows.delete(key);
      // Clone drops stale htmx internal markers from the swapped-out row so htmx re-initializes it.
      const restored = /** @type {HTMLTableRowElement} */ (displayRow.cloneNode(true));
      row.replaceWith(restored);
      /** @type {{ htmx?: { process?: (element: Element) => void } }} */ (window).htmx?.process?.(
        restored,
      );
    } else {
      row.remove();
    }
  };
}
