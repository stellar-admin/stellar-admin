import { dialog } from "./dialog.js";

/**
 * Confirmation-focused wrapper around {@link dialog} for `<sa-alert-dialog>` elements (ui-sdk's `ui-alert-dialog`).
 *
 * An alert dialog's whole purpose is "await a confirmation before doing something", so this
 * exposes a boolean-returning `confirmAsync()` on top of the shared dialog primitive:
 *
 * ```ts
 * if (await window.stellarAdmin.alertDialog("#confirm-delete").confirmAsync()) {
 *   await fetch("/items/42", { method: "DELETE" });
 * }
 * ```
 *
 * `confirmAsync()` resolves `true` when the user activates the action button (a non-empty
 * `returnValue` other than `"cancel"`) and `false` on cancel, Esc dismissal or a plain close. `confirm()` / `cancel()`
 * are passed through for manual resolution.
 * @param {string | HTMLElement} selector
 */
export function alertDialog(selector) {
  const d = dialog(selector);

  return {
    confirmAsync: () => d.showAsync().then((r) => r.confirmed),
    confirm: d.confirm,
    cancel: d.cancel,
  };
}
