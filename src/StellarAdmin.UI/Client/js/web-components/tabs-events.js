/**
 * Keeps the `tabhide` and `tabshow` events StellarAdmin's tabs raised before ui-sdk: selecting a
 * tab raises a bubbling `tabhide` on the panel it hides, then `tabshow` on the panel it shows
 * (detail: `{ tab, panel }`), once the shown panel is visible. htmx attributes on a panel can
 * load it lazily with `hx-trigger="tabshow once"`.
 */

/** @param {Element} tabs @param {string | null} value */
function parts(tabs, value) {
  if (value == null) return { tab: null, panel: null };
  const own = (/** @type {Element} */ el) => el.closest("ui-tabs") === tabs;
  const find = (/** @type {string} */ tag) =>
    Array.from(tabs.querySelectorAll(`${tag}[value="${CSS.escape(value)}"]`)).find(own) ?? null;
  return {
    tab: find("ui-tabs-tab")?.querySelector("button, a") ?? null,
    panel: find("ui-tabs-panel"),
  };
}

// ui-sdk's valuechange doesn't bubble, and fires before the change, which a listener may cancel
document.addEventListener(
  "valuechange",
  (event) => {
    const tabs = /** @type {(HTMLElement & { value: string | null }) | null} */ (event.target);
    if (tabs?.localName !== "ui-tabs") return;
    const previous = tabs.value;
    const next = /** @type {CustomEvent<{ value: string | null }>} */ (event).detail.value;
    requestAnimationFrame(() => {
      if (tabs.value !== next || previous === next) return;
      for (const [type, value] of /** @type {const} */ ([
        ["tabhide", previous],
        ["tabshow", next],
      ])) {
        const detail = parts(tabs, value);
        detail.panel?.dispatchEvent(new CustomEvent(type, { bubbles: true, detail }));
      }
    });
  },
  { capture: true },
);
