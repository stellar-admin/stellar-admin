import { animateIn, animateOut } from "@ui-sdk/core";

const DETAIL_ROW = 'tr[data-slot="table-row-detail"]';
const TOGGLE = '[data-slot="table-row-detail-toggle"]';

const INTERACTIVE =
  'a, button, input, select, textarea, label, summary, [role="button"], [contenteditable], [data-no-row-toggle]';

let idCounter = 0;

/**
 * @param {Element} element
 * @param {string} name
 * @param {string} value
 */
function setAttributeIfChanged(element, name, value) {
  if (element.getAttribute(name) !== value) element.setAttribute(name, value);
}

export class TableRowDetails {
  /** @type {HTMLElement} */
  #host;
  #mutationObserver = new MutationObserver((records) => {
    if (
      records.some(
        (record) =>
          record.type === "childList" ||
          (record.target instanceof Element && record.target.matches(DETAIL_ROW)),
      )
    ) {
      this.#scheduleSync();
    }
  });
  #resizeObserver = new ResizeObserver(() => this.#measure());
  /** @type {Map<string, { detailRow: HTMLTableRowElement; open: boolean }>} */
  #remembered = new Map();
  /** @type {Map<HTMLTableRowElement, () => void>} */
  #stopAnimation = new Map();
  #syncScheduled = false;

  /** @param {HTMLElement} host */
  constructor(host) {
    this.#host = host;
  }

  connect() {
    this.#host.addEventListener("click", this.#onClick);
    this.#mutationObserver.observe(this.#host, {
      childList: true,
      subtree: true,
      attributes: true,
      attributeFilter: ["hidden"],
    });
    this.#resizeObserver.observe(this.#host);
    this.#sync();
  }

  disconnect() {
    this.#host.removeEventListener("click", this.#onClick);
    this.#mutationObserver.disconnect();
    this.#resizeObserver.disconnect();
    for (const stop of this.#stopAnimation.values()) stop();
    this.#stopAnimation.clear();
  }

  /** @returns {HTMLTableRowElement[]} */
  get detailRows() {
    return Array.from(
      /** @type {NodeListOf<HTMLTableRowElement>} */ (this.#host.querySelectorAll(DETAIL_ROW)),
    ).filter((row) => this.#owns(row));
  }

  /**
   * Resolves a detail row element, its parent row, its element id, or its parent row's `data-key`.
   * @param {HTMLTableRowElement | string | null | undefined} target
   * @returns {HTMLTableRowElement | null}
   */
  resolveDetailRow(target) {
    if (!target) return null;
    if (target instanceof HTMLTableRowElement) {
      if (target.matches(DETAIL_ROW) && this.#owns(target)) return target;
      const next = target.nextElementSibling;
      if (next instanceof HTMLTableRowElement && next.matches(DETAIL_ROW) && this.#owns(next)) {
        return next;
      }
      return null;
    }
    if (typeof target === "string") {
      for (const detailRow of this.detailRows) {
        if (detailRow.id === target || this.#rowFor(detailRow)?.dataset.key === target) {
          return detailRow;
        }
      }
    }
    return null;
  }

  /** @param {HTMLTableRowElement | string} target */
  expand(target) {
    const detailRow = this.resolveDetailRow(target);
    if (detailRow) this.#setExpanded(detailRow, true);
  }

  /** @param {HTMLTableRowElement | string} target */
  collapse(target) {
    const detailRow = this.resolveDetailRow(target);
    if (detailRow) this.#setExpanded(detailRow, false);
  }

  /** @param {HTMLTableRowElement | string} target */
  toggle(target) {
    const detailRow = this.resolveDetailRow(target);
    if (detailRow) this.#setExpanded(detailRow, !this.#isOpen(detailRow));
  }

  expandAll() {
    const rows = this.detailRows;
    if (this.#single) {
      if (rows[0]) this.#setExpanded(rows[0], true);
      return;
    }
    for (const row of rows) this.#setExpanded(row, true);
  }

  collapseAll() {
    for (const row of this.detailRows) this.#setExpanded(row, false);
  }

  get #single() {
    return this.#host.dataset.expandMode === "single";
  }

  /** @param {Element} element */
  #owns(element) {
    return element.closest("ui-sa-table") === this.#host;
  }

  /** @param {HTMLTableRowElement} detailRow */
  #isOpen(detailRow) {
    return detailRow.dataset.state === "open";
  }

  /**
   * @param {Element} toggle
   * @returns {HTMLTableRowElement | null}
   */
  #detailRowFor(toggle) {
    const controls = toggle.getAttribute("aria-controls");
    if (controls) {
      const target = document.getElementById(controls);
      return target instanceof HTMLTableRowElement && target.matches(DETAIL_ROW) ? target : null;
    }
    const next = toggle.closest("tr")?.nextElementSibling;
    return next instanceof HTMLTableRowElement && next.matches(DETAIL_ROW) ? next : null;
  }

  /**
   * @param {HTMLTableRowElement} detailRow
   * @returns {HTMLTableRowElement | null}
   */
  #rowFor(detailRow) {
    const previous = detailRow.previousElementSibling;
    return previous instanceof HTMLTableRowElement && !previous.matches(DETAIL_ROW)
      ? previous
      : null;
  }

  /**
   * @param {HTMLTableRowElement} detailRow
   * @returns {HTMLElement | null}
   */
  #toggleFor(detailRow) {
    for (const toggle of /** @type {NodeListOf<HTMLElement>} */ (
      this.#host.querySelectorAll(TOGGLE)
    )) {
      if (!this.#owns(toggle) || toggle.hasAttribute("data-all")) continue;
      if (this.#detailRowFor(toggle) === detailRow) return toggle;
    }
    return null;
  }

  /** @param {HTMLTableRowElement} detailRow */
  #cancelAnimation(detailRow) {
    const stop = this.#stopAnimation.get(detailRow);
    if (!stop) return;
    this.#stopAnimation.delete(detailRow);
    stop();
  }

  /** @param {MouseEvent} event */
  #onClick = (event) => {
    const target = event.target;
    if (!(target instanceof Element)) return;

    const toggle = target.closest(TOGGLE);
    if (toggle && this.#owns(toggle)) {
      if (toggle.hasAttribute("data-all")) {
        if (toggle.getAttribute("aria-expanded") === "true") this.collapseAll();
        else this.expandAll();
        return;
      }
      const detailRow = this.#detailRowFor(toggle);
      if (detailRow) this.#setExpanded(detailRow, !this.#isOpen(detailRow));
      return;
    }

    if (this.#host.dataset.rowClick !== "true") return;
    if (target.closest(INTERACTIVE)) return;
    if (window.getSelection()?.toString()) return;

    const row = target.closest("tr");
    if (!row || !this.#owns(row) || row.matches(DETAIL_ROW) || row.closest("thead, tfoot")) return;
    const next = row.nextElementSibling;
    if (next instanceof HTMLTableRowElement && next.matches(DETAIL_ROW)) {
      this.#setExpanded(next, !this.#isOpen(next));
    }
  };

  /**
   * @param {HTMLTableRowElement} detailRow
   * @param {boolean} open
   */
  #setExpanded(detailRow, open) {
    if (this.#isOpen(detailRow) === open) return;

    if (open && this.#single) {
      for (const other of this.detailRows) {
        if (other !== detailRow) this.#setExpanded(other, false);
      }
    }

    this.#cancelAnimation(detailRow);
    const reveal = detailRow.querySelector(".sa-table-row-detail-reveal");
    const shouldAnimate = this.#host.dataset.animate !== "false" && reveal instanceof HTMLElement;

    if (open) {
      detailRow.hidden = false;
      this.#measure();
      detailRow.dataset.state = "open";
      if (shouldAnimate) {
        let finished = false;
        /** @type {() => void} */
        let stop = () => {};
        stop = animateIn(reveal, () => {
          finished = true;
          if (this.#stopAnimation.get(detailRow) === stop) {
            this.#stopAnimation.delete(detailRow);
          }
        });
        if (!finished) this.#stopAnimation.set(detailRow, stop);
      }
    } else {
      if (document.activeElement instanceof Node && detailRow.contains(document.activeElement)) {
        const toggle = this.#toggleFor(detailRow);
        if (
          toggle &&
          toggle.isConnected &&
          !toggle.hidden &&
          !toggle.hasAttribute("disabled") &&
          toggle.getAttribute("aria-disabled") !== "true"
        ) {
          toggle.focus({ preventScroll: true });
        }
      }

      detailRow.dataset.state = "closed";
      if (shouldAnimate) {
        let finished = false;
        /** @type {() => void} */
        let stop = () => {};
        stop = animateOut(reveal, () => {
          finished = true;
          if (this.#stopAnimation.get(detailRow) === stop) {
            this.#stopAnimation.delete(detailRow);
          }
          if (detailRow.dataset.state === "closed") detailRow.hidden = true;
        });
        if (!finished) this.#stopAnimation.set(detailRow, stop);
      } else {
        detailRow.hidden = true;
      }
    }

    this.#syncToggles();
    this.#remember(detailRow);
    this.#dispatch(detailRow);
  }

  /** @param {HTMLTableRowElement} detailRow */
  #remember(detailRow) {
    const key = this.#rowFor(detailRow)?.dataset.key;
    if (key !== undefined) this.#remembered.set(key, { detailRow, open: this.#isOpen(detailRow) });
  }

  /** @param {HTMLTableRowElement} detailRow */
  #dispatch(detailRow) {
    detailRow.dispatchEvent(
      new CustomEvent(this.#isOpen(detailRow) ? "rowdetailexpand" : "rowdetailcollapse", {
        bubbles: true,
        detail: { row: this.#rowFor(detailRow), detailRow },
      }),
    );
  }

  #scheduleSync() {
    if (this.#syncScheduled) return;
    this.#syncScheduled = true;
    queueMicrotask(() => {
      this.#syncScheduled = false;
      this.#sync();
    });
  }

  #sync() {
    /** @type {Map<string, { detailRow: HTMLTableRowElement; open: boolean }>} */
    const remembered = new Map();
    /** @type {HTMLTableRowElement[]} */
    const restored = [];
    for (const detailRow of this.detailRows) {
      if (!detailRow.id) detailRow.id = `--sa-row-detail-${++idCounter}`;
      if (!detailRow.dataset.state || (detailRow.hidden && this.#isOpen(detailRow))) {
        detailRow.dataset.state = detailRow.hidden ? "closed" : "open";
      }

      const row = this.#rowFor(detailRow);
      const key = row?.dataset.key;
      if (key !== undefined) {
        const previous = this.#remembered.get(key);
        if (
          previous &&
          previous.detailRow !== detailRow &&
          previous.open !== this.#isOpen(detailRow)
        ) {
          detailRow.hidden = !previous.open;
          detailRow.dataset.state = previous.open ? "open" : "closed";
          restored.push(detailRow);
        }
        remembered.set(key, { detailRow, open: this.#isOpen(detailRow) });
      }

      const cell = detailRow.cells[0];
      if (cell && !cell.hasAttribute("colspan")) {
        const columns = this.#columnCount(detailRow);
        if (columns > 1) cell.colSpan = columns;
      }

      for (const toggle of row?.querySelectorAll(TOGGLE) ?? []) {
        if (!toggle.hasAttribute("aria-controls") && !toggle.hasAttribute("data-all")) {
          toggle.setAttribute("aria-controls", detailRow.id);
        }
      }
    }
    this.#remembered = remembered;
    this.#syncToggles();
    this.#measure();
    for (const detailRow of restored) this.#dispatch(detailRow);
  }

  /** @param {HTMLTableRowElement} detailRow */
  #columnCount(detailRow) {
    const table = detailRow.closest("table");
    const reference = table?.tHead?.rows[0] ?? this.#rowFor(detailRow);
    let count = 0;
    for (const cell of reference?.cells ?? []) count += cell.colSpan;
    return count;
  }

  #syncToggles() {
    const rows = this.detailRows;
    for (const toggle of /** @type {NodeListOf<HTMLElement>} */ (
      this.#host.querySelectorAll(TOGGLE)
    )) {
      if (!this.#owns(toggle)) continue;
      if (toggle.hasAttribute("data-all")) {
        if (toggle.hidden !== this.#single) toggle.hidden = this.#single;
        const allOpen = rows.length > 0 && rows.every((row) => this.#isOpen(row));
        setAttributeIfChanged(toggle, "aria-expanded", String(allOpen));
        continue;
      }
      const detailRow = this.#detailRowFor(toggle);
      setAttributeIfChanged(
        toggle,
        "aria-expanded",
        String(!!detailRow && this.#isOpen(detailRow)),
      );
    }
  }

  #measure() {
    const container =
      /** @type {HTMLElement | null} */ (
        this.#host.querySelector('[data-slot="table-container"]')
      ) ?? this.#host;
    this.#host.style.setProperty("--sa-table-row-detail-width", `${container.clientWidth}px`);

    const detailRows = this.detailRows;
    const detailRow =
      detailRows.find((candidate) => this.#rowFor(candidate)?.querySelector(TOGGLE)) ??
      detailRows[0];
    const row = detailRow && this.#rowFor(detailRow);
    const detailCell = detailRow?.cells[0];
    const firstCell = row?.cells[0];
    const lastCell = row?.cells[row.cells.length - 1];
    if (!detailCell || !firstCell || !lastCell) return;

    const detailStyle = getComputedStyle(detailCell);
    const cells = Array.from(row.cells);
    const toggleIndex = cells.findIndex((cell) => cell.querySelector(TOGGLE));
    const alignedCell =
      this.#host.dataset.inset === "aligned" && toggleIndex >= 0
        ? (cells[toggleIndex + 1] ?? null)
        : null;
    const startCell = alignedCell ?? firstCell;
    const start =
      startCell.offsetLeft +
      parseFloat(getComputedStyle(startCell).paddingLeft) -
      parseFloat(detailStyle.paddingLeft);
    const end =
      parseFloat(getComputedStyle(lastCell).paddingRight) - parseFloat(detailStyle.paddingRight);

    this.#host.style.setProperty("--sa-table-row-detail-inset-start", `${Math.max(start, 0)}px`);
    this.#host.style.setProperty("--sa-table-row-detail-inset-end", `${Math.max(end, 0)}px`);
  }
}
