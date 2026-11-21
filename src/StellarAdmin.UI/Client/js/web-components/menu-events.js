/**
 * A dropdown menu item is a native button or link that ui-sdk's ui-menu-item binds with as-child.
 * ui-sdk runs an item on Enter without clicking it, so a button item's click handlers and a
 * submit button's form would only see the pointer. Enter and Space click the button instead,
 * which ui-sdk handles like a press.
 */
document.addEventListener(
  "keydown",
  (event) => {
    if (event.key !== "Enter" && event.key !== " ") return;
    const target = /** @type {Element} */ (event.target);
    if (target.localName !== "button" || !target.parentElement?.matches("ui-menu-item[as-child]")) {
      return;
    }
    event.preventDefault();
    event.stopPropagation();
    /** @type {HTMLButtonElement} */ (target).click();
  },
  { capture: true },
);
