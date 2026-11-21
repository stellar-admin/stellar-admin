/**
 * Keeps the bubbling `itemselect` event StellarAdmin's command raised before ui-sdk: running a
 * command (Enter, a click or its shortcut) raises it on the command's element, with its
 * `data-value` (or its text) in `detail.value`. htmx attributes on an item can use it as their trigger, so the keyboard runs them
 * the same way as the pointer: `hx-trigger="itemselect"`.
 */

// ui-sdk's action event doesn't bubble
document.addEventListener(
  "action",
  (event) => {
    const command = /** @type {Element} */ (event.target);
    if (command.localName !== "ui-command") return;
    const value = /** @type {CustomEvent<{ value: string }>} */ (event).detail.value;
    // A command without a value gets a generated one, which its generated id ends with
    const item = Array.from(command.querySelectorAll("ui-command-item")).find(
      (candidate) =>
        candidate.getAttribute("value") === value || candidate.id.endsWith(`-option-${value}`),
    );
    if (!item) return;
    const target = item.hasAttribute("as-child") ? (item.firstElementChild ?? item) : item;
    const detail = {
      value: /** @type {HTMLElement} */ (target).dataset.value ??
      target.textContent?.trim() ??
      value,
    };
    target.dispatchEvent(new CustomEvent("itemselect", { bubbles: true, detail }));
  },
  { capture: true },
);
