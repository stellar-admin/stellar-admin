/**
 * @typedef {HTMLElement & { open: boolean; api: { open(): Promise<{ reason: string; returnValue?: unknown }>; close(options?: { returnValue?: string }): boolean } }} UiAlertDialogElement
 */

/**
 * Confirmation-focused wrapper over ui-sdk's `api.open()` for `<sa-alert-dialog>` elements (ui-sdk's `ui-alert-dialog`).
 *
 * ```ts
 * if (await window.stellarAdmin.alertDialog("#confirm-delete").confirmAsync()) {
 *   await fetch("/items/42", { method: "DELETE" });
 * }
 * ```
 *
 * `confirmAsync()` resolves `true` when the close part with `value="confirm"` closes the dialog, and
 * `false` on Esc or any other close part. `confirm()` / `cancel()` close it from code.
 * @param {string | HTMLElement} selector A `ui-alert-dialog`, or a selector for one
 */
export function alertDialog(selector) {
  const el =
    typeof selector === "string"
      ? /** @type {HTMLElement | null} */ (document.querySelector(selector))
      : selector;

  if (!el) throw new Error(`Alert dialog not found: ${selector}`);
  if (el.localName !== "ui-alert-dialog") {
    throw new Error(`Element is not an alert dialog: ${selector}`);
  }

  const dialogEl = /** @type {UiAlertDialogElement} */ (el);

  /** @param {string} returnValue */
  const close = (returnValue) => {
    if (!dialogEl.open) throw new Error("No dialog is currently open.");
    dialogEl.api.close({ returnValue });
  };

  return {
    /** @returns {Promise<boolean>} */
    async confirmAsync() {
      await customElements.whenDefined("ui-alert-dialog");
      const { returnValue } = await dialogEl.api.open();
      return returnValue === "confirm";
    },
    confirm() {
      close("confirm");
    },
    cancel() {
      close("cancel");
    },
  };
}
