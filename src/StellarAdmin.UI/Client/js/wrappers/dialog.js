/**
 * @typedef {{ confirmed: boolean; returnValue: string; data: any }} DialogResult
 * @typedef {HTMLElement & { api: { open(): Promise<{ returnValue?: unknown }>; close(options?: { returnValue?: string }): boolean } }} UiDialogElement
 */

/**
 * @template [TData=Record<string, any>]
 * @param {string | HTMLElement} selector A native `<dialog>` (a sheet) or a ui-sdk `ui-dialog` or `ui-alert-dialog`
 * @param {{ clearReturnValueOnOpen?: boolean }} [options]
 */
export function dialog(selector, { clearReturnValueOnOpen = true } = {}) {
  const el =
    typeof selector === "string"
      ? /** @type {HTMLElement | null} */ (document.querySelector(selector))
      : selector;

  if (!el) throw new Error(`Dialog not found: ${selector}`);
  if (el.localName === "ui-dialog" || el.localName === "ui-alert-dialog") {
    return uiDialog(/** @type {UiDialogElement} */ (el));
  }
  if (!(el instanceof HTMLDialogElement)) throw new Error(`Element is not a dialog: ${selector}`);

  /** @type {((result: { confirmed: boolean; returnValue: string; data: TData | null }) => void) | null} */
  let _resolve = null;

  return {
    /** @returns {Promise<{ confirmed: boolean; returnValue: string; data: TData | null }>} */
    showAsync() {
      return new Promise((resolve) => {
        let dismissed = false;
        _resolve = resolve;

        el.addEventListener(
          "cancel",
          () => {
            dismissed = true;
          },
          { once: true },
        );
        el.addEventListener(
          "close",
          () => {
            if (!_resolve) return;
            // A close without a returnValue (a command="close" button, the sheet's X) is a
            // dismissal, not a confirmation: only an explicit non-"cancel" value confirms.
            if (dismissed || el.returnValue === "" || el.returnValue === "cancel") {
              _resolve({ confirmed: false, returnValue: el.returnValue, data: null });
            } else {
              const form = el.querySelector("form");
              const data = form
                ? /** @type {TData} */ (Object.fromEntries(new FormData(form)))
                : null;

              _resolve({ confirmed: true, returnValue: el.returnValue, data });
            }
            _resolve = null;
          },
          { once: true },
        );

        if (clearReturnValueOnOpen == null || clearReturnValueOnOpen) el.returnValue = "";

        el.showModal();
      });
    },
    /** @param {TData} [data] */
    confirm(data) {
      if (!_resolve) throw new Error("No dialog is currently open.");

      if (!data) {
        const form = el.querySelector("form");
        data = form ? /** @type {TData} */ (Object.fromEntries(new FormData(form))) : undefined;
      }

      const resolve = _resolve;
      _resolve = null;

      el.close();

      resolve({ confirmed: true, returnValue: el.returnValue, data: data ?? null });
    },
    cancel() {
      if (!_resolve) throw new Error("No dialog is currently open.");

      const resolve = _resolve;
      _resolve = null;

      el.close();

      resolve({ confirmed: false, returnValue: el.returnValue, data: null });
    },
  };
}

/**
 * The same helper over ui-sdk's dialogs, whose `api.open()` resolves with the return value once they close.
 * @param {UiDialogElement} el
 */
function uiDialog(el) {
  /** @type {((result: DialogResult) => void) | null} */
  let _resolve = null;
  /** @type {any} */
  let data = null;

  const formData = () => {
    const form = el.querySelector("form");
    return form ? Object.fromEntries(new FormData(form)) : null;
  };

  // Read the form while it's still on the page: the content can leave it once closed
  el.addEventListener("openchange", (event) => {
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
      await customElements.whenDefined(el.localName);
      const result = new Promise((resolve) => (_resolve = resolve));
      el.api.open().then(({ returnValue }) => {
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
      el.api.close({ returnValue: "confirm" });
    },
    cancel() {
      if (!_resolve) throw new Error("No dialog is currently open.");
      settle({ confirmed: false, returnValue: "cancel", data: null });
      el.api.close({ returnValue: "cancel" });
    },
  };
}
