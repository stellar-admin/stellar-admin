import { createToaster } from "@ui-sdk/web";

/** @typedef {ReturnType<typeof createToaster>} Toaster */
/** @typedef {import("@ui-sdk/web").UiToastRegionElement} ToastRegion */

/** The response header that carries toasts queued on the server during an AJAX request. */
const HEADER_NAME = "SA-Toasts";

/**
 * A toast as the server sends it. A duration of 0 keeps it open until it's closed.
 * @typedef {object} ServerToast
 * @property {string} title
 * @property {string} [description]
 * @property {"default" | "success" | "info" | "warning" | "error"} [type]
 * @property {number} [duration]
 * @property {{ label: string; href: string }} [action]
 */

/** @typedef {Response | Headers | XMLHttpRequest | string | null | undefined} ResponseSource */

/**
 * @param {ResponseSource} source
 * @returns {string | null}
 */
function readHeader(source) {
  if (source == null) return null;
  if (typeof source === "string") return source;
  if (source instanceof XMLHttpRequest) return source.getResponseHeader(HEADER_NAME);
  if (source instanceof Headers) return source.get(HEADER_NAME);

  return source.headers.get(HEADER_NAME);
}

/** @param {number | undefined} duration */
const fromServerDuration = (duration) => (duration === 0 ? Infinity : duration);

/**
 * @param {Toaster} toaster
 * @param {ServerToast} toast
 */
const showServerToast = (toaster, toast) =>
  toaster({ ...toast, duration: fromServerDuration(toast.duration) });

/** @type {ToastRegion | null} */
let activeRegion = null;

/**
 * Attaches the toaster to the current `<sa-toaster>` region if it was replaced (for example, by a
 * full-body htmx swap) and shows any server-rendered seed toasts.
 * @param {NonNullable<ToastRegion["toaster"]>} toaster
 */
function attachRegion(toaster) {
  if (!activeRegion?.isConnected) {
    activeRegion = /** @type {ToastRegion | null} */ (
      document.querySelector("ui-toast-region.sa-toast-viewport")
    );
    if (activeRegion) {
      activeRegion.toaster = toaster;
      activeRegion.renderToast = (item, el) => {
        const link = el.querySelector("ui-toast-action > a");
        if (item.action?.href) link?.setAttribute("href", item.action.href);
        else link?.removeAttribute("href");
      };
    }
  }

  for (const seed of document.querySelectorAll(
    'ui-toast-region.sa-toast-viewport > script[type="application/json"]',
  )) {
    for (const toast of /** @type {ServerToast[]} */ (JSON.parse(seed.textContent ?? "[]")))
      showServerToast(toaster, toast);
    seed.remove();
  }
}

/**
 * Creates the page's toaster, shown in its first `<sa-toaster>`, with that toaster's duration, and
 * shows the toasts the server rendered into the page.
 */
function createPageToaster() {
  const region = /** @type {ToastRegion | null} */ (
    document.querySelector("ui-toast-region.sa-toast-viewport")
  );
  const duration = Number(region?.dataset.duration);
  const toaster = createToaster({
    duration: Number.isFinite(duration) ? fromServerDuration(duration) : undefined,
  });

  attachRegion(toaster);
  document.addEventListener("htmx:afterSettle", () => attachRegion(toaster));

  return toaster;
}

/**
 * Shows toasts in the page's `<sa-toaster>`. It's ui-sdk's toaster, with `fromResponse()` added.
 *
 * ```ts
 * window.stellarAdmin.toast.success("Copied to clipboard");
 *
 * const id = window.stellarAdmin.toast.loading("Uploading…");
 * window.stellarAdmin.toast.update(id, { title: "Uploaded", type: "success" });
 *
 * // After an AJAX request, show the toasts the server queued for it
 * window.stellarAdmin.toast.fromResponse(response);
 * ```
 */
export const toast = Object.assign(createPageToaster(), {
  /**
   * Shows the toasts the server sent in the `SA-Toasts` response header and returns their ids.
   * Takes a fetch `Response`, its `Headers`, an `XMLHttpRequest`, or the header's value.
   * @param {ResponseSource} source
   * @returns {string[]}
   */
  fromResponse(source) {
    const header = readHeader(source);
    if (!header) return [];

    /** @type {ServerToast[]} */
    let toasts;
    try {
      toasts = JSON.parse(header);
    } catch {
      console.warn(`stellar-admin-ui: the ${HEADER_NAME} header is not valid JSON.`);
      return [];
    }

    attachRegion(toast);
    return Array.isArray(toasts) ? toasts.map((item) => showServerToast(toast, item)) : [];
  },
});
