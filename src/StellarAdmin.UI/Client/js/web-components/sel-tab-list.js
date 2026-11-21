const TAB = ".sa-tabs-trigger:not([data-tabs-more])";

// A link tab's attributes that belong to the tab, not to the link its menu item repeats
const TAB_ONLY_ATTRIBUTES = new Set([
  "aria-controls",
  "aria-disabled",
  "aria-selected",
  "class",
  "data-active",
  "data-disabled",
  "data-selected",
  "data-slot",
  "hidden",
  "id",
  "role",
  "tabindex",
]);

/**
 * Tab list web component, rendered by `<sa-tab-list>` for a horizontal list with an overflow
 * menu. It keeps as many tabs as fit on the list's line and hides the rest, which the More
 * menu (a ui-sdk `ui-menu`) at the list's end offers instead. The selected tab is always a tab:
 * it's placed first, then the others in order while they fit.
 *
 * The menu's items are copies of the hidden tabs, rebuilt on every fit: a link tab's item is a
 * link with the tab's attributes, so htmx attributes carry over; a panel tab's item selects
 * the tab through its `ui-tabs`.
 */
export class TabList extends HTMLElement {
  #resizeObserver = new ResizeObserver(() => this.fit());
  #mutationObserver = new MutationObserver(() => this.fit());

  connectedCallback() {
    this.#resizeObserver.observe(this);
    if (this.parentElement) this.#resizeObserver.observe(this.parentElement);
    this.#mutationObserver.observe(this, {
      attributes: true,
      attributeFilter: ["aria-selected"],
      subtree: true,
    });
    // ui-sdk's events don't bubble
    this.addEventListener("select", this.#onSelect, { capture: true });
    this.fit();
    document.fonts.ready.then(() => this.isConnected && this.fit());
  }

  disconnectedCallback() {
    this.#resizeObserver.disconnect();
    this.#mutationObserver.disconnect();
    this.removeEventListener("select", this.#onSelect, { capture: true });
  }

  /** Shows the tabs that fit and puts the others in the menu. */
  fit() {
    const list = /** @type {HTMLElement | null} */ (this.querySelector(".sa-tabs-list"));
    const more = /** @type {HTMLElement | null} */ (this.querySelector("[data-tabs-more]"));
    const menu = more?.closest("ui-menu")?.querySelector("ui-menu-content");
    if (!list || !more || !menu) return;

    const tabs = Array.from(/** @type {NodeListOf<HTMLElement>} */ (list.querySelectorAll(TAB)));
    for (const tab of tabs) hide(tab, false);
    more.hidden = true;

    const listStyle = getComputedStyle(list);
    const gap = parseFloat(listStyle.columnGap) || 0;
    // Fractional widths: the tabs' sum can be a fraction wider than the list they exactly fill
    const space =
      this.getBoundingClientRect().width +
      0.5 -
      (parseFloat(listStyle.paddingInlineStart) || 0) -
      (parseFloat(listStyle.paddingInlineEnd) || 0) -
      (parseFloat(listStyle.borderInlineStartWidth) || 0) -
      (parseFloat(listStyle.borderInlineEndWidth) || 0);
    const widths = tabs.map((tab) => tab.getBoundingClientRect().width);
    const total = widths.reduce((sum, width, index) => sum + width + (index ? gap : 0), 0);

    /** @type {Set<number>} */
    let shown = new Set(tabs.keys());
    if (total > space) {
      more.hidden = false;
      const selected = tabs.findIndex((tab) => tab.getAttribute("aria-selected") === "true");
      shown = new Set(selected < 0 ? [] : [selected]);
      let used = more.getBoundingClientRect().width + (selected < 0 ? 0 : gap + widths[selected]);
      for (let index = 0; index < tabs.length; index++) {
        if (index === selected) continue;
        if (used + gap + widths[index] > space) break;
        used += gap + widths[index];
        shown.add(index);
      }
    }

    tabs.forEach((tab, index) => hide(tab, !shown.has(index)));
    menu.replaceChildren(
      ...tabs.flatMap((tab, index) => (shown.has(index) ? [] : [this.#menuItem(tab, index)])),
    );
  }

  /**
   * @param {HTMLElement} tab
   * @param {number} index
   */
  #menuItem(tab, index) {
    const isLink = tab.localName === "a";
    const native = document.createElement(isLink ? "a" : "button");
    if (isLink) {
      for (const { name, value } of tab.attributes) {
        if (!TAB_ONLY_ATTRIBUTES.has(name)) native.setAttribute(name, value);
      }
    } else {
      native.setAttribute("type", "button");
    }
    native.className = "sa-dropdown-menu-item";
    native.dataset.variant = "default";
    native.append(...Array.from(tab.childNodes, (node) => node.cloneNode(true)));

    const item = document.createElement("ui-menu-item");
    item.setAttribute("as-child", "");
    item.setAttribute("value", String(index));
    if (tab.matches(":disabled, [aria-disabled='true'], [data-disabled]")) {
      item.setAttribute("disabled", "");
    }
    item.append(native);
    return item;
  }

  /** @param {Event} event */
  #onSelect = (event) => {
    const item = /** @type {Element} */ (event.target);
    if (item.localName !== "ui-menu-item") return;
    const value = item.getAttribute("value");
    const tab = /** @type {HTMLElement | undefined} */ (this.querySelectorAll(TAB)[Number(value)]);
    if (!tab || tab.localName === "a") return;
    const tabs = /** @type {(HTMLElement & { value: string | null }) | null} */ (
      tab.closest("ui-tabs")
    );
    const tabValue = tab.closest("ui-tabs-tab")?.getAttribute("value");
    if (!tabs || tabValue == null) return;
    // Selecting the tab fits the list again, which shows the tab
    tabs.value = tabValue;
    requestAnimationFrame(() => tab.focus());
  };
}

/**
 * A panel tab is the button inside a `ui-tabs-tab`, so the part is hidden with it.
 * @param {HTMLElement} tab
 * @param {boolean} hidden
 */
function hide(tab, hidden) {
  tab.hidden = hidden;
  const part = tab.closest("ui-tabs-tab");
  if (part) /** @type {HTMLElement} */ (part).hidden = hidden;
}

if (!customElements.get("sel-tab-list")) customElements.define("sel-tab-list", TabList);
