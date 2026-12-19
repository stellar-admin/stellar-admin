const EDGE_EPSILON = 1.5;
const MAX_FROZEN_RATIO = 0.6;

/**
 * Measures cumulative sticky offsets for frozen columns in a table and updates scroll-edge
 * attributes on the enclosing `.sa-table-container`.
 */
export class TableFrozenColumns {
  /** @type {HTMLElement} */
  #host;
  /** @type {HTMLElement | null} */
  #container = null;
  /** @type {HTMLTableElement | null} */
  #table = null;
  #resizeObserver = new ResizeObserver(() => this.#scheduleMeasure());
  #mutationObserver = new MutationObserver(() => this.#scheduleMeasure());
  #measureScheduled = false;

  /** @param {HTMLElement} host */
  constructor(host) {
    this.#host = host;
  }

  connect() {
    this.#container = this.#findContainer();
    this.#table = this.#findTable();
    if (!this.#container || !this.#table) return;

    this.#container.addEventListener("scroll", this.#onScroll, { passive: true });
    this.#resizeObserver.observe(this.#container);
    this.#resizeObserver.observe(this.#table);
    this.#mutationObserver.observe(this.#table, {
      childList: true,
      subtree: true,
    });
    this.#measure();
  }

  disconnect() {
    this.#container?.removeEventListener("scroll", this.#onScroll);
    this.#resizeObserver.disconnect();
    this.#mutationObserver.disconnect();
    this.#container = null;
    this.#table = null;
    this.#measureScheduled = false;
  }

  /** @param {Element} el */
  #owns(el) {
    return el.closest("ui-sa-table") === this.#host;
  }

  /** @returns {HTMLElement | null} */
  #findContainer() {
    for (const el of /** @type {NodeListOf<HTMLElement>} */ (
      this.#host.querySelectorAll(".sa-table-container")
    )) {
      if (this.#owns(el)) return el;
    }
    return null;
  }

  /** @returns {HTMLTableElement | null} */
  #findTable() {
    if (!this.#container) return null;
    for (const el of /** @type {NodeListOf<HTMLTableElement>} */ (
      this.#container.querySelectorAll("table.sa-table[data-has-frozen]")
    )) {
      if (this.#owns(el)) return el;
    }
    return null;
  }

  #onScroll = () => {
    this.#updateScrollState();
  };

  #scheduleMeasure() {
    if (this.#measureScheduled) return;
    this.#measureScheduled = true;
    queueMicrotask(() => {
      this.#measureScheduled = false;
      if (!this.#host.isConnected) return;
      this.#measure();
    });
  }

  #measure() {
    const container = this.#container;
    const table = this.#table;
    if (!container || !table) return;

    const sampleCells = this.#getSampleColumnCells(table);
    if (sampleCells.length === 0) {
      this.#updateScrollState();
      return;
    }

    const widths = sampleCells.map((cell) => cell.getBoundingClientRect().width);

    let startOffset = 0;
    /** @type {Map<number, number>} */
    const startOffsets = new Map();
    for (let i = 0; i < sampleCells.length; i++) {
      if (sampleCells[i].dataset.freeze === "start") {
        startOffsets.set(i, startOffset);
        startOffset += widths[i];
      }
    }

    let endOffset = 0;
    /** @type {Map<number, number>} */
    const endOffsets = new Map();
    for (let i = sampleCells.length - 1; i >= 0; i--) {
      if (sampleCells[i].dataset.freeze === "end") {
        endOffsets.set(i, endOffset);
        endOffset += widths[i];
      }
    }

    const totalFrozenWidth = startOffset + endOffset;
    const disableFreeze =
      container.clientWidth > 0 && totalFrozenWidth > container.clientWidth * MAX_FROZEN_RATIO;
    container.toggleAttribute("data-freeze-disabled", disableFreeze);

    for (const tbody of table.tBodies) {
      if (!this.#owns(tbody)) continue;
      for (const tr of tbody.rows) {
        if (!tr.classList.contains("sa-table-row")) continue;
        if (tr.hasAttribute("data-empty") || tr.classList.contains("sa-table-add-row")) continue;
        const cells = tr.children;
        for (let i = 0; i < cells.length; i++) {
          const cell = /** @type {HTMLElement} */ (cells[i]);
          if (startOffsets.has(i)) {
            cell.style.setProperty("--_sa-freeze-offset", `${startOffsets.get(i)}px`);
          } else if (endOffsets.has(i)) {
            cell.style.setProperty("--_sa-freeze-offset", `${endOffsets.get(i)}px`);
          }
        }
      }
    }

    const tHead = table.tHead;
    if (tHead && this.#owns(tHead)) {
      /** @type {boolean[][]} */
      const occupied = [];
      const headerRows = Array.from(tHead.rows);
      for (let r = 0; r < headerRows.length; r++) {
        occupied[r] ??= [];
        let col = 0;
        for (const child of headerRows[r].children) {
          const th = /** @type {HTMLTableCellElement} */ (child);
          while (occupied[r][col]) col++;
          const cs = Math.max(1, th.colSpan || 1);
          const rs = Math.max(1, th.rowSpan || 1);
          for (let dr = 0; dr < rs; dr++) {
            occupied[r + dr] ??= [];
            for (let dc = 0; dc < cs; dc++) {
              occupied[r + dr][col + dc] = true;
            }
          }
          if (th.dataset.freeze === "start" && startOffsets.has(col)) {
            th.style.setProperty("--_sa-freeze-offset", `${startOffsets.get(col)}px`);
          } else if (th.dataset.freeze === "end" && endOffsets.has(col + cs - 1)) {
            th.style.setProperty("--_sa-freeze-offset", `${endOffsets.get(col + cs - 1)}px`);
          }
          col += cs;
        }
      }
    }

    this.#updateScrollState();
  }

  /**
   * Returns one cell per leaf column, from the first non-empty body row or from the header leaves
   * when the table has no data rows.
   * @param {HTMLTableElement} table
   * @returns {HTMLElement[]}
   */
  #getSampleColumnCells(table) {
    for (const tbody of table.tBodies) {
      if (!this.#owns(tbody)) continue;
      for (const tr of tbody.rows) {
        if (!tr.classList.contains("sa-table-row")) continue;
        if (tr.hasAttribute("data-empty") || tr.classList.contains("sa-table-add-row")) continue;
        if (tr.children.length > 0) {
          return /** @type {HTMLElement[]} */ (Array.from(tr.children));
        }
      }
    }

    const tHead = table.tHead;
    if (!tHead || !this.#owns(tHead)) return [];

    /** @type {boolean[][]} */
    const occupied = [];
    /** @type {Map<number, HTMLElement>} */
    const leaves = new Map();
    const headerRows = Array.from(tHead.rows);
    for (let r = 0; r < headerRows.length; r++) {
      occupied[r] ??= [];
      let col = 0;
      for (const child of headerRows[r].children) {
        const th = /** @type {HTMLTableCellElement} */ (child);
        while (occupied[r][col]) col++;
        const cs = Math.max(1, th.colSpan || 1);
        const rs = Math.max(1, th.rowSpan || 1);
        for (let dr = 0; dr < rs; dr++) {
          occupied[r + dr] ??= [];
          for (let dc = 0; dc < cs; dc++) {
            occupied[r + dr][col + dc] = true;
          }
        }
        if (cs === 1 && r + rs === headerRows.length) {
          leaves.set(col, th);
        }
        col += cs;
      }
    }

    return Array.from(leaves.entries())
      .sort((a, b) => a[0] - b[0])
      .map(([, th]) => th);
  }

  #updateScrollState() {
    const container = this.#container;
    const table = this.#table;
    if (!container || !table) return;

    const cRect = container.getBoundingClientRect();
    const tRect = table.getBoundingClientRect();
    const isRtl = getComputedStyle(container).direction === "rtl";
    const hiddenLeft = cRect.left - tRect.left;
    const hiddenRight = tRect.right - cRect.right;

    container.toggleAttribute("data-overflows", tRect.width - cRect.width > EDGE_EPSILON);
    container.toggleAttribute(
      "data-scrolled-start",
      (isRtl ? hiddenRight : hiddenLeft) > EDGE_EPSILON,
    );
    container.toggleAttribute(
      "data-scrolled-end",
      (isRtl ? hiddenLeft : hiddenRight) > EDGE_EPSILON,
    );
  }
}
