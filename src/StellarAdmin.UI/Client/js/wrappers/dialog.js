/**
 * @typedef {{ confirmed: boolean; returnValue: string; reason: string; data: any }} DialogResult
 * @typedef {HTMLElement & { open: boolean; api: { open(): Promise<{ reason: string; returnValue?: unknown }>; close(options?: { returnValue?: string }): boolean } }} UiDialogElement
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

  /** @type {{ value: any } | null} */
  let confirmedData = null;

  const formData = () => {
    const form = dialogEl.querySelector("form");
    return form ? Object.fromEntries(new FormData(form)) : null;
  };

  /** @param {string} returnValue */
  const close = (returnValue) => {
    if (!dialogEl.open) throw new Error("No dialog is currently open.");
    dialogEl.api.close({ returnValue });
  };

  return {
    /** @returns {Promise<DialogResult>} */
    async showAsync() {
      await customElements.whenDefined(dialogEl.localName);
      confirmedData = null;

      // Read the form while it's still on the page: the content can leave it once closed
      let data = null;
      /** @param {Event} event */
      const onOpenChange = (event) => {
        if (!(/** @type {CustomEvent} */ (event).detail.value)) data = formData();
      };
      dialogEl.addEventListener("openchange", onOpenChange);

      try {
        const { reason, returnValue } = await dialogEl.api.open();
        const value = typeof returnValue === "string" ? returnValue : "";
        const confirmed = value !== "" && value !== "cancel";
        if (confirmed && confirmedData) data = confirmedData.value;
        return {
          confirmed,
          returnValue: value,
          reason,
          data: confirmed ? data : null,
        };
      } finally {
        dialogEl.removeEventListener("openchange", onOpenChange);
        confirmedData = null;
      }
    },
    /** @param {any} [value] Resolves with this instead of the form's data */
    confirm(value) {
      if (value !== undefined) confirmedData = { value };
      close("confirm");
    },
    cancel() {
      close("cancel");
    },
  };
}
