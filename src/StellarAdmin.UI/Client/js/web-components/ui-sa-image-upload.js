import { createChange, definePrimitive } from "@ui-sdk/core";
import { createParts, wrappedButton } from "@ui-sdk/web";
import "@ui-sdk/web/file-input";
import { openLightbox } from "../image.js";

/** @typedef {"dropzone" | "compact" | "attachment" | "cell"} ImageUploadLayout */
/** @typedef {"empty" | "filled" | "uploading" | "removed"} ImageUploadStatus */
/** @typedef {"upload" | "remove" | "undo" | "reset" | "imperative"} ImageUploadValueChangeReason */
/** @typedef {{ value: string; src: string; name: string; size: number }} ImageEntry */

/** @typedef {import("@ui-sdk/core").ChangeSource} ChangeSource */
/** @typedef {import("@ui-sdk/core").ChangeDetails<ImageUploadValueChangeReason>} ImageUploadValueChangeDetails */
/** @typedef {import("@ui-sdk/web").UiFileInputElement} UiFileInputElement */
/** @typedef {import("@ui-sdk/core/file-input").FileRejection} FileRejection */

/**
 * @typedef {{
 *   value?: string;
 *   defaultValue?: string;
 *   onValueChange?: (value: string, details: ImageUploadValueChangeDetails) => void;
 *   uploadUrl?: string;
 *   accept?: string;
 *   acceptText?: string;
 *   maxFileSize?: number;
 *   fileName?: string;
 *   layout?: ImageUploadLayout;
 *   disabled?: boolean;
 *   readOnly?: boolean;
 *   debug?: boolean;
 * }} ImageUploadOptions
 */

/**
 * @typedef {{
 *   value: string;
 *   status: ImageUploadStatus;
 *   changed: boolean;
 *   progress: number;
 *   error: string | null;
 *   layout: ImageUploadLayout;
 *   disabled: boolean;
 *   readOnly: boolean;
 *   fileName: string;
 *   fileSize: number;
 * }} ImageUploadState
 */

/**
 * @typedef {{
 *   reason?: ImageUploadValueChangeReason;
 *   event?: Event;
 *   source?: ChangeSource;
 * }} ImageUploadValueChangeOptions
 */

/** @param {number} bytes */
const formatSize = (bytes) =>
  bytes >= 1024 * 1024
    ? `${Math.round((bytes / 1024 / 1024) * 10) / 10} MB`
    : `${Math.max(1, Math.round(bytes / 1024))} KB`;

/** @param {string | undefined} layout */
const normalizeLayout = (layout) =>
  layout === "compact" || layout === "attachment" || layout === "cell" ? layout : "dropzone";

export const imageUpload = definePrimitive({
  name: "image-upload",
  options: {
    value: "string",
    defaultValue: "string",
    onValueChange: "callback",
    uploadUrl: "string",
    accept: "string",
    acceptText: "string",
    maxFileSize: "number",
    fileName: "string",
    layout: "string",
    disabled: "boolean",
    readOnly: "boolean",
  },
  controlled: ["value"],
  /**
   * @param {ImageUploadOptions} options
   * @returns {ImageUploadState}
   */
  state: (options) => {
    const initialValue = options.value ?? options.defaultValue ?? "";
    const disabled = Boolean(options.disabled);
    const readOnly = !disabled && Boolean(options.readOnly);
    return {
      value: initialValue,
      status: initialValue ? "filled" : "empty",
      changed: false,
      progress: 0,
      error: null,
      layout: normalizeLayout(options.layout),
      disabled,
      readOnly,
      fileName: options.fileName ?? "",
      fileSize: 0,
    };
  },
  sync: (options) => {
    /** @type {Partial<ImageUploadState>} */
    const patch = {
      layout: normalizeLayout(options.layout),
      disabled: Boolean(options.disabled),
      readOnly: !options.disabled && Boolean(options.readOnly),
    };
    if (options.value !== undefined) {
      patch.value = options.value;
    }
    return patch;
  },
  api: (context) => {
    const { store, options } = context;
    const change = createChange(context);

    /** @type {HTMLElement | null} */
    let rootEl = null;
    /** @type {HTMLInputElement | null} */
    let hiddenEl = null;
    /** @type {UiFileInputElement | null} */
    let fileInputEl = null;

    /** @type {{ value: string; src: string; name: string }} */
    let original = { value: "", src: "", name: "" };
    /** @type {ImageEntry} */
    let current = { value: "", src: "", name: "", size: 0 };
    let removed = false;
    /** @type {XMLHttpRequest | null} */
    let request = null;
    /** @type {ImageEntry | null} */
    let previous = null;
    let previousRemoved = false;
    let progress = 0;
    /** @type {string | null} */
    let error = null;
    /** @type {string | null} */
    let objectUrl = null;
    let noteKey = "";

    const isDisabled = () =>
      Boolean(options().disabled) ||
      Boolean(rootEl?.closest("fieldset:disabled")) ||
      Boolean(fileInputEl?.hasAttribute("data-disabled"));

    const isReadOnly = () => !isDisabled() && Boolean(options().readOnly);

    const getLayout = () => normalizeLayout(options().layout);

    /** @returns {ImageUploadStatus} */
    const computeStatus = () => {
      if (request) return "uploading";
      if (removed) return "removed";
      return current.value ? "filled" : "empty";
    };

    const getStoredValue = () => (removed ? "" : current.value);

    const revokeObjectUrl = () => {
      if (objectUrl && objectUrl !== current.src) {
        URL.revokeObjectURL(objectUrl);
        objectUrl = null;
      }
    };

    /** @param {string} src */
    const setImage = (src) => {
      if (!rootEl) return;
      /** @type {NodeListOf<HTMLElement>} */ (
        rootEl.querySelectorAll('[data-slot="image"]')
      ).forEach((image) => {
        let img = image.querySelector("img");
        if (!src) {
          img?.remove();
          image.dataset.state = "empty";
          return;
        }
        if (!img) {
          img = document.createElement("img");
          img.alt = "";
          image.prepend(img);
        }
        if (img.getAttribute("src") !== src) {
          image.dataset.state = "loading";
          img.src = src;
        }
      });
    };

    /** @param {string} value */
    const writeHiddenValue = (value) => {
      if (!hiddenEl || hiddenEl.value === value) return;
      hiddenEl.value = value;
      hiddenEl.dispatchEvent(new Event("change", { bubbles: true }));
    };

    const restorePrevious = () => {
      if (!previous) return;
      current = previous;
      removed = previousRemoved;
      previous = null;
      previousRemoved = false;
      setImage(current.src);
    };

    /** @returns {string | undefined} */
    const antiforgeryToken = () => {
      const selector = 'input[name="__RequestVerificationToken"]';
      const form = hiddenEl?.form;
      if (form) return /** @type {HTMLInputElement | null} */ (form.querySelector(selector))?.value;
      for (let element = rootEl?.parentElement; element; element = element.parentElement) {
        const token = /** @type {HTMLInputElement | null} */ (element.querySelector(selector));
        if (token) return token.value;
      }
      return undefined;
    };

    const syncProgressDom = () => {
      if (!rootEl) return;
      const bar = /** @type {HTMLElement | null} */ (
        rootEl.querySelector('[data-slot="image-upload-bar"]')
      );
      if (bar) bar.style.width = `${progress}%`;
      if (computeStatus() !== "uploading") return;

      const note = /** @type {HTMLElement | null} */ (
        rootEl.querySelector('[data-slot="image-upload-note"]')
      );
      if (note && getLayout() !== "cell" && !error) {
        note.textContent = `Uploading ${current.name} · ${progress}%`;
      }
      const description = /** @type {HTMLElement | null} */ (
        rootEl.querySelector('[data-slot="attachment-description"]')
      );
      if (description) description.textContent = `Uploading · ${progress}%`;
    };

    /** @param {ImageUploadStatus} status */
    const syncAttachmentDom = (status) => {
      if (!rootEl) return;
      const attachment = /** @type {HTMLElement | null} */ (
        rootEl.querySelector('[data-slot="attachment"]')
      );
      if (!attachment) return;

      attachment.dataset.state = status === "uploading" ? "uploading" : "done";
      const title = /** @type {HTMLElement | null} */ (
        attachment.querySelector('[data-slot="attachment-title"]')
      );
      const description = /** @type {HTMLElement | null} */ (
        attachment.querySelector('[data-slot="attachment-description"]')
      );
      const shown = status === "removed" ? original : current;
      if (title) title.textContent = shown.name;

      if (description) {
        const text =
          status === "uploading"
            ? `Uploading · ${progress}%`
            : status === "removed"
              ? "Removed when you save"
              : current.size > 0
                ? formatSize(current.size)
                : "";
        description.textContent = text;
        description.hidden = text === "";
      }
    };

    /** @param {ImageUploadStatus} status */
    const syncNoteDom = (status) => {
      if (!rootEl) return;
      const note = /** @type {HTMLElement | null} */ (
        rootEl.querySelector('[data-slot="image-upload-note"]')
      );
      if (!note) return;

      const layout = getLayout();
      const storedValue = getStoredValue();
      const replacing =
        status === "filled" && storedValue !== original.value && original.value !== "";
      const nextKey = error
        ? `error:${error}`
        : layout === "cell"
          ? "cell:none"
          : status === "uploading"
            ? `uploading:${current.name}`
            : status === "removed"
              ? "removed"
              : replacing
                ? "replacing"
                : `hint:${note.dataset.hint ?? ""}`;

      if (nextKey === noteKey) {
        if (status === "uploading" && layout !== "cell" && !error) {
          note.textContent = `Uploading ${current.name} · ${progress}%`;
        }
        return;
      }
      noteKey = nextKey;

      note.removeAttribute("data-tone");
      note.textContent = "";
      if (error) {
        note.dataset.tone = "danger";
        note.textContent = error;
        note.hidden = false;
        return;
      }

      // In a cell only errors show; elsewhere the note explains a staged change, or gives the hint.
      if (layout === "cell") {
        note.hidden = true;
        return;
      }

      const createUndo = () => {
        const part = document.createElement("ui-sa-image-upload-undo");
        const button = document.createElement("button");
        button.type = "button";
        button.textContent = "Undo";
        part.append(button);
        return part;
      };

      if (status === "uploading") {
        note.textContent = `Uploading ${current.name} · ${progress}%`;
      } else if (status === "removed") {
        note.dataset.tone = "warning";
        note.append("The image is removed when you save. ", createUndo());
      } else if (replacing) {
        note.append("Replaces the current image when you save. ", createUndo());
      } else {
        note.textContent = note.dataset.hint ?? "";
      }

      // The attachment row says the rest itself, except how to undo a replacement.
      note.hidden = layout === "attachment" && status !== "empty" && !replacing;
    };

    const syncDom = () => {
      if (!rootEl) return;
      const status = computeStatus();
      const layout = getLayout();

      /** @type {NodeListOf<HTMLElement>} */ (rootEl.querySelectorAll("[data-when]")).forEach(
        (part) => {
          part.hidden = !part.dataset.when?.split(" ").includes(status);
        },
      );

      if (layout === "cell") {
        const trigger = /** @type {HTMLElement | null} */ (
          rootEl.querySelector("ui-file-input-trigger button")
        );
        trigger?.setAttribute("aria-label", current.value ? "Replace image" : "Upload image");
      }

      syncAttachmentDom(status);
      syncNoteDom(status);
      syncProgressDom();
    };

    const syncState = () => {
      const status = computeStatus();
      const storedValue = getStoredValue();
      const changed = storedValue !== original.value;
      store.set({
        value: storedValue,
        status,
        changed,
        progress,
        error,
        layout: getLayout(),
        disabled: isDisabled(),
        readOnly: isReadOnly(),
        fileName: status === "removed" ? original.name : current.name,
        fileSize: current.size,
      });
      syncDom();
    };

    /**
     * @param {string} nextValue
     * @param {ImageUploadValueChangeReason} reason
     * @param {ImageUploadValueChangeOptions} [opts]
     */
    const commitValue = (nextValue, reason, opts) => {
      const currentValue = store.get().value;
      if (nextValue === currentValue) {
        writeHiddenValue(nextValue);
        return true;
      }
      const committed = change("value", nextValue, {
        reason: opts?.reason ?? reason,
        event: opts?.event,
        source: opts?.source,
      });
      if (!committed) return false;
      writeHiddenValue(nextValue);
      return true;
    };

    /** @param {File} file */
    const startUpload = (file) => {
      if (isDisabled() || isReadOnly()) return false;
      request?.abort();
      if (!previous) {
        previous = { ...current };
        previousRemoved = removed;
      }
      error = null;
      removed = false;
      progress = 0;

      // The picked file shows straight away, while it uploads.
      revokeObjectUrl();
      objectUrl = URL.createObjectURL(file);
      current = {
        value: current.value,
        src: objectUrl,
        name: file.name,
        size: file.size,
      };
      setImage(objectUrl);

      const body = new FormData();
      body.append("file", file);
      const token = antiforgeryToken();
      if (token) body.append("__RequestVerificationToken", token);

      const xhr = new XMLHttpRequest();
      request = xhr;
      xhr.open("POST", options().uploadUrl ?? "");
      xhr.responseType = "json";
      if (token) xhr.setRequestHeader("RequestVerificationToken", token);
      xhr.upload.addEventListener("progress", (event) => {
        if (!event.lengthComputable || request !== xhr) return;
        progress = Math.round((event.loaded / event.total) * 100);
        store.set({ progress });
        syncProgressDom();
      });
      xhr.addEventListener("load", () => {
        if (request !== xhr) return;
        request = null;
        const response = /** @type {{ value?: string; url?: string; error?: string } | null} */ (
          xhr.response
        );
        if (xhr.status >= 200 && xhr.status < 300 && response?.value) {
          const accepted = commitValue(response.value, "upload");
          if (accepted) {
            current.value = response.value;
            previous = null;
            previousRemoved = false;
          } else {
            restorePrevious();
          }
        } else {
          restorePrevious();
          error = response?.error ?? `${file.name} couldn't be uploaded.`;
        }
        syncState();
      });
      xhr.addEventListener("error", () => {
        if (request !== xhr) return;
        request = null;
        restorePrevious();
        error = `${file.name} couldn't be uploaded.`;
        syncState();
      });
      xhr.send(body);

      syncState();
      return true;
    };

    /** @param {readonly FileRejection[]} rejected */
    const handleReject = (rejected) => {
      if (isDisabled() || isReadOnly() || request !== null) return;
      const first = rejected[0];
      if (!first) return;

      const { file, reasons } = first;
      const acceptText = options().acceptText || "supported";
      const maxSize = Number(options().maxFileSize ?? 0);

      if (reasons.includes("file-type")) {
        error = `${file.name} can't be used. Choose a ${acceptText} image.`;
      } else if (reasons.includes("file-too-large") && maxSize > 0) {
        error = `${file.name} is ${formatSize(file.size)}. The limit is ${formatSize(maxSize)}.`;
      } else {
        error = `${file.name} can't be used.`;
      }
      syncState();
    };

    /** @param {ImageUploadValueChangeOptions} [opts] */
    const remove = (opts) => {
      if (isDisabled() || isReadOnly()) return false;
      error = null;
      const layout = getLayout();
      const nextValue = "";
      if (!commitValue(nextValue, "remove", opts)) return false;

      // In a cell the row's Cancel is the undo, so the image just goes.
      if (layout === "cell" || current.value !== original.value) {
        current = { value: "", src: "", name: "", size: 0 };
        setImage("");
        removed = layout !== "cell" && original.value !== "";
        if (removed) setImage(original.src);
      } else {
        removed = true;
      }
      syncState();
      return true;
    };

    const cancel = () => {
      if (isDisabled() || isReadOnly() || !request) return false;
      request.abort();
      request = null;
      restorePrevious();
      syncState();
      return true;
    };

    /** @param {ImageUploadValueChangeOptions} [opts] */
    const undo = (opts) => {
      if (isDisabled() || isReadOnly()) return false;
      if (!commitValue(original.value, "undo", opts)) return false;
      request?.abort();
      request = null;
      previous = null;
      previousRemoved = false;
      removed = false;
      error = null;
      current = { ...original, size: 0 };
      setImage(original.src);
      syncState();
      return true;
    };

    /**
     * @param {string} nextValue
     * @param {ImageUploadValueChangeOptions} [opts]
     */
    const setValue = (nextValue, opts) => {
      const normalized = nextValue ?? "";
      if (!commitValue(normalized, "imperative", opts)) return false;
      request?.abort();
      request = null;
      previous = null;
      previousRemoved = false;
      removed = false;
      error = null;
      current = {
        value: normalized,
        src: normalized,
        name: normalized ? (normalized.split(/[/?#]/).filter(Boolean).pop() ?? "") : "",
        size: 0,
      };
      setImage(normalized);
      syncState();
      return true;
    };

    const open = () => {
      if (isDisabled() || isReadOnly()) return false;
      return fileInputEl?.api?.open() ?? false;
    };

    const focus = () => {
      if (!rootEl) return;
      const buttons = /** @type {NodeListOf<HTMLButtonElement>} */ (
        rootEl.querySelectorAll("ui-file-input-trigger button")
      );
      for (const button of buttons) {
        if (!button.hidden && !button.disabled) {
          button.focus();
          return;
        }
      }
      fileInputEl?.api?.focus();
    };

    /** @param {File} file */
    const upload = (file) => {
      if (isDisabled() || isReadOnly()) return false;
      if (fileInputEl?.api) {
        return fileInputEl.api.addFiles([file]);
      }
      return startUpload(file);
    };

    /** @param {HTMLElement} el */
    const bindRoot = (el) => {
      rootEl = el;
      hiddenEl = /** @type {HTMLInputElement | null} */ (
        el.querySelector('[data-slot="image-upload-value"]')
      );
      fileInputEl = /** @type {UiFileInputElement | null} */ (el.querySelector("ui-file-input"));

      const img = /** @type {HTMLImageElement | null} */ (
        el.querySelector('[data-slot="image"] > img')
      );
      const initialValue = options().value ?? options().defaultValue ?? hiddenEl?.value ?? "";
      original = {
        value: initialValue,
        src: img?.getAttribute("src") ?? "",
        name: options().fileName ?? "",
      };
      current = { ...original, size: 0 };
      noteKey = "";

      if (fileInputEl) {
        // Silence ui-file-input's live region; image-upload-note already announces status and errors.
        fileInputEl.announcement = () => null;
      }

      /** @param {Event} event */
      const onFileValueChange = (event) => {
        const detail = /** @type {CustomEvent<{ added?: File[] }>} */ (event).detail;
        const file = detail?.added?.[0];
        if (file) startUpload(file);
      };

      /** @param {Event} event */
      const onFileReject = (event) => {
        const detail = /** @type {CustomEvent<{ value?: FileRejection[] }>} */ (event).detail;
        if (detail?.value?.length) handleReject(detail.value);
      };

      /** @param {SubmitEvent} event */
      const onFormSubmit = (event) => {
        const form = hiddenEl?.form ?? el.closest("form");
        if (!request || !form || event.target !== form) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        error = "Wait for the upload to finish, then save again.";
        syncState();
      };

      /** @param {Event} event */
      const onFormReset = (event) => {
        const form = hiddenEl?.form ?? el.closest("form");
        if (!form || event.target !== form) return;
        undo({ reason: "reset", event });
      };

      fileInputEl?.addEventListener("valuechange", onFileValueChange);
      fileInputEl?.addEventListener("reject", onFileReject);
      document.addEventListener("submit", onFormSubmit, true);
      document.addEventListener("reset", onFormReset, true);

      syncState();

      return () => {
        request?.abort();
        request = null;
        fileInputEl?.removeEventListener("valuechange", onFileValueChange);
        fileInputEl?.removeEventListener("reject", onFileReject);
        document.removeEventListener("submit", onFormSubmit, true);
        document.removeEventListener("reset", onFormReset, true);
        revokeObjectUrl();
        rootEl = null;
        hiddenEl = null;
        fileInputEl = null;
      };
    };

    return {
      getValue: () => store.get().value,
      setValue,
      getState: () => store.get().status,
      isUploading: () => request !== null,
      isChanged: () => store.get().changed,
      open,
      upload,
      remove,
      cancel,
      undo,
      focus,
      internal: {
        bindRoot,
        isDisabled,
        isReadOnly,
        openLightboxFromTarget: (/** @type {EventTarget | null} */ target) => {
          if (isDisabled() || !(target instanceof Element)) return;
          const image = /** @type {HTMLElement | null} */ (target.closest('[data-slot="image"]'));
          const img = image?.querySelector("img");
          if (
            img &&
            image.closest('[data-slot="image-upload-media"]') &&
            computeStatus() === "filled" &&
            image.dataset.state === "loaded"
          ) {
            openLightbox(img.currentSrc || img.src);
          }
        },
      },
    };
  },
  slots: (slot) => ({
    root: slot({
      role: "group",
      attrs: (state) => ({
        "data-layout": state.layout,
        "data-state": state.status,
        "data-changed": state.changed ? "" : undefined,
        "data-error": state.error !== null ? "" : undefined,
        "data-disabled": state.disabled ? "" : undefined,
        "data-readonly": state.readOnly ? "" : undefined,
        "aria-busy": state.status === "uploading" ? "true" : undefined,
      }),
      on: {
        click: (event, { api }) => {
          api.internal.openLightboxFromTarget(event.target);
        },
      },
      bind: (el, { api }) => api.internal.bindRoot(el),
    }),
    remove: slot({
      attrs: (state) => ({
        type: "button",
        disabled: state.disabled ? "" : undefined,
        "data-disabled": state.disabled ? "" : undefined,
      }),
      press: ({ api }, event) => {
        api.remove({ event });
      },
    }),
    cancel: slot({
      attrs: (state) => ({
        type: "button",
        disabled: state.disabled ? "" : undefined,
        "data-disabled": state.disabled ? "" : undefined,
      }),
      press: ({ api }) => {
        api.cancel();
      },
    }),
    undo: slot({
      attrs: (state) => ({
        type: "button",
        disabled: state.disabled ? "" : undefined,
        "data-disabled": state.disabled ? "" : undefined,
      }),
      press: ({ api }, event) => {
        api.undo({ event });
      },
    }),
  }),
  agent: {
    actions: ["open", "remove", "cancel", "undo"],
  },
});

export const imageUploadParts = createParts(imageUpload, {
  root: {
    tag: "ui-sa-image-upload",
    display: "block",
    state: {
      value: {
        get: (api) => api.getValue(),
        set: (api, value) => api.setValue(String(value ?? "")),
      },
    },
    api: [
      "getValue",
      "setValue",
      "getState",
      "isUploading",
      "isChanged",
      "open",
      "upload",
      "remove",
      "cancel",
      "undo",
      "focus",
    ],
  },
  remove: {
    tag: "ui-sa-image-upload-remove",
    target: wrappedButton,
    display: "contents",
  },
  cancel: {
    tag: "ui-sa-image-upload-cancel",
    target: wrappedButton,
    display: "contents",
  },
  undo: {
    tag: "ui-sa-image-upload-undo",
    target: wrappedButton,
    display: "contents",
  },
});

if (imageUploadParts.Root) {
  Object.defineProperty(imageUploadParts.Root.prototype, "uploading", {
    get() {
      return this.api?.isUploading() ?? false;
    },
    configurable: true,
  });
}
