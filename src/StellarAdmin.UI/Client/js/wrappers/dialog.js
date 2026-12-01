/**
 * @typedef {{ confirmed: boolean; returnValue: string; data: any }} DialogResult
 * @typedef {HTMLElement & { api: { open(): Promise<{ returnValue?: unknown }>; close(options?: { returnValue?: string }): boolean } }} UiDialogElement
 */

/**
 * Drives a `<sa-dialog>`, `<sa-sheet>` or `<sa-alert-dialog>` in async/await style over ui-sdk's
 * `api.open()`, and reads its form when it's confirmed.
 * @param {string | HTMLElement} selector A ui-sdk `ui-dialog` or `ui-alert-dialog`, or a selector for one
 */
export function dialog(selector) {
  const el =
    typeof selector === "string"
      ? /** @type {HTMLElement | null} */ (document.querySelector(selector))
      : selector;

  if (!el) throw new Error(`Dialog not found: ${selector}`);
  if (el.localName !== "ui-dialog" && el.localName !== "ui-alert-dialog") {
    throw new Error(`Element is not a dialog: ${selector}`);
  }

  const dialogEl = /** @type {UiDialogElement} */ (el);

  /** @type {((result: DialogResult) => void) | null} */
  let _resolve = null;
  /** @type {any} */
  let data = null;

  const formData = () => {
    const form = dialogEl.querySelector("form");
    return form ? Object.fromEntries(new FormData(form)) : null;
  };

  // Read the form while it's still on the page: the content can leave it once closed
  dialogEl.addEventListener("openchange", (event) => {
    if (!(/** @type {CustomEvent} */ (event).detail.value)) data = formData();
  });

  /** @param {DialogResult} result */
  const settle = (result) => {
    const resolve = _resolve;
    _resolve = null;
    resolve?.(result);
  };

  return {
    /** @returns {Promise<DialogResult>} */
    async showAsync() {
      await customElements.whenDefined(dialogEl.localName);
      const result = new Promise((resolve) => (_resolve = resolve));
      dialogEl.api.open().then(({ returnValue }) => {
        const value = typeof returnValue === "string" ? returnValue : "";
        const confirmed = value !== "" && value !== "cancel";
        settle({ confirmed, returnValue: value, data: confirmed ? data : null });
      });
      return result;
    },
    /** @param {any} [value] */
    confirm(value) {
      if (!_resolve) throw new Error("No dialog is currently open.");
      settle({ confirmed: true, returnValue: "confirm", data: value ?? formData() });
      dialogEl.api.close({ returnValue: "confirm" });
    },
    cancel() {
      if (!_resolve) throw new Error("No dialog is currently open.");
      settle({ confirmed: false, returnValue: "cancel", data: null });
      dialogEl.api.close({ returnValue: "cancel" });
    },
  };
}
