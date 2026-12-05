import { ariaKeyshortcuts, createChange, definePrimitive, formatShortcut } from "@ui-sdk/core";
import { createParts } from "@ui-sdk/web";
import { defineBasicExtension } from "prosekit/basic";
import { createEditor, defineUpdateHandler, union } from "prosekit/core";
import { defineImageUploadHandler } from "prosekit/extensions/image";
import { ListDOMSerializer } from "prosekit/extensions/list";
import { definePlaceholder } from "prosekit/extensions/placeholder";
import { defineReadonly } from "prosekit/extensions/readonly";
import {
  registerAutocompleteEmptyElement,
  registerAutocompleteItemElement,
  registerAutocompletePopupElement,
  registerAutocompletePositionerElement,
  registerAutocompleteRootElement,
} from "prosekit/web/autocomplete";
import {
  registerInlinePopoverPopupElement,
  registerInlinePopoverPositionerElement,
  registerInlinePopoverRootElement,
} from "prosekit/web/inline-popover";
import {
  registerMenuItemElement,
  registerMenuPopupElement,
  registerMenuPositionerElement,
} from "prosekit/web/menu";
import {
  registerResizableHandleElement,
  registerResizableRootElement,
} from "prosekit/web/resizable";
import {
  registerTableHandleColumnMenuRootElement,
  registerTableHandleColumnMenuTriggerElement,
  registerTableHandleColumnPopupElement,
  registerTableHandleColumnPositionerElement,
  registerTableHandleDragPreviewElement,
  registerTableHandleDropIndicatorElement,
  registerTableHandleRootElement,
  registerTableHandleRowMenuRootElement,
  registerTableHandleRowMenuTriggerElement,
  registerTableHandleRowPopupElement,
  registerTableHandleRowPositionerElement,
} from "prosekit/web/table-handle";

import { actions, blockTypes, defineTableKeymap, tableActions } from "./commands.js";
import { createUploader, defineImageView, rejectReason } from "./images.js";

/**
 * @typedef {import("./commands.js").RichTextEditor} RichTextEditor
 * @typedef {import("prosekit/pm/model").ProseMirrorNode} ProseMirrorNode
 * @typedef {"input" | "toolbar" | "slash-menu" | "table-action" | "link" | "imperative" | "reset"} RichTextEditorChangeReason
 * @typedef {import("@ui-sdk/core").ChangeDetails<RichTextEditorChangeReason>} RichTextEditorChangeDetails
 * @typedef {{ reason?: RichTextEditorChangeReason; event?: Event }} RichTextEditorChangeOptions
 * @typedef {{
 *   host?: HTMLElement;
 *   onValueChange?: (value: string, details: RichTextEditorChangeDetails) => void;
 * }} RichTextEditorOptions
 * @typedef {{
 *   value: string;
 * }} RichTextEditorState
 */

export const richTextEditor = definePrimitive({
  name: "rich-text-editor",
  label: "rich text editor",
  options: {
    host: "value",
    onValueChange: "callback",
  },
  /**
   * @param {RichTextEditorOptions} _options
   * @returns {RichTextEditorState}
   */
  state: (_options) => ({
    value: "",
  }),
  api: (context) => {
    const { store } = context;
    const change = createChange(context);

    /** @type {HTMLElement | null} */
    let mountedEl = null;
    /** @type {RichTextEditor | null} */
    let editor = null;
    /** @type {HTMLTextAreaElement | null} */
    let textarea = null;
    /** @type {HTMLElement | null} */
    let content = null;
    /** @type {HTMLInputElement | null} */
    let fileInput = null;
    /** @type {import("./images.js").UploadOptions | null} */
    let upload = null;
    /** @type {AbortController | null} */
    let abortController = null;
    /** @type {VoidFunction | null} */
    let unsubscribeUpdate = null;
    /** @type {ProseMirrorNode | null} */
    let lastDoc = null;
    let lastValue = "";
    /** @type {RichTextEditorChangeReason | null} */
    let pendingReason = null;
    let applyingProgrammatic = false;
    let reverting = false;

    const isDisabled = () => Boolean(mountedEl?.hasAttribute("data-disabled"));
    const isReadOnly = () =>
      Boolean(
        mountedEl &&
        (mountedEl.hasAttribute("data-disabled") || mountedEl.hasAttribute("data-readonly")),
      );

    /**
     * @param {RichTextEditorChangeReason} reason
     * @param {() => void} fn
     */
    const withReason = (reason, fn) => {
      const previous = pendingReason;
      pendingReason = reason;
      try {
        fn();
      } finally {
        pendingReason = previous;
      }
    };

    /** @param {string | null} message */
    const showNote = (message) => {
      const note = /** @type {HTMLElement | null} */ (
        mountedEl?.querySelector(":scope > [data-slot=rich-text-editor-note]") ?? null
      );
      if (!note) return;
      note.textContent = message ?? "";
      note.hidden = !message;
    };

    const antiforgeryToken = () => {
      const selector = 'input[name="__RequestVerificationToken"]';
      const form = textarea?.form;
      if (form) return /** @type {HTMLInputElement | null} */ (form.querySelector(selector))?.value;
      for (let element = mountedEl?.parentElement; element; element = element.parentElement) {
        const token = /** @type {HTMLInputElement | null} */ (element.querySelector(selector));
        if (token) return token.value;
      }
      return undefined;
    };

    /** @param {File} file */
    const canUpload = (file) => {
      const reason = upload ? rejectReason(file, upload) : "Images can't be added here.";
      showNote(reason);
      return reason === null;
    };

    /**
     * @param {unknown} error
     * @param {string} objectURL
     */
    const uploadFailed = (error, objectURL) => {
      const view = editor?.view;
      if (view && !view.isDestroyed) {
        const tr = view.state.tr;
        view.state.doc.descendants((node, pos) => {
          if (node.type.name === "image" && node.attrs.src === objectURL) {
            tr.delete(tr.mapping.map(pos), tr.mapping.map(pos + node.nodeSize));
          }
        });
        if (tr.docChanged) view.dispatch(tr.setMeta("addToHistory", false));
      }
      showNote(error instanceof Error ? error.message : "The image couldn't be uploaded.");
    };

    /**
     * @param {string} placeholder
     * @param {boolean} readonly
     */
    const defineExtension = (placeholder, readonly) => {
      const currentUpload = upload;
      const extensions = [
        defineBasicExtension(),
        definePlaceholder({ placeholder }),
        defineImageView(),
        defineTableKeymap(),
      ];
      if (readonly) extensions.push(defineReadonly());
      if (currentUpload) {
        extensions.push(
          defineImageUploadHandler({
            uploader: createUploader(currentUpload),
            canPaste: ({ file }) => canUpload(file),
            canDrop: ({ file }) => canUpload(file),
            onError: ({ error, uploadTask }) => uploadFailed(error, uploadTask.objectURL),
          }),
        );
      }
      return union(...extensions);
    };

    // Clean HTML for the form value: standard ul/ol lists, plain hr elements, no empty image sizes,
    // and empty string for a blank document.
    const serializeHtml = () => {
      if (!editor) return "";
      const doc = editor.state.doc;
      const first = doc.firstChild;
      if (doc.childCount === 1 && first?.type.name === "paragraph" && first.content.size === 0) {
        return "";
      }

      const container = document.createElement("div");
      container.append(ListDOMSerializer.fromSchema(editor.schema).serializeFragment(doc.content));
      for (const item of container.querySelectorAll(".prosemirror-flat-list")) {
        for (const name of item.getAttributeNames()) item.removeAttribute(name);
      }
      for (const rule of container.querySelectorAll(".prosekit-horizontal-rule")) {
        rule.replaceWith(...rule.childNodes);
      }
      for (const image of container.querySelectorAll("img")) {
        for (const name of ["width", "height"]) {
          if (!image.getAttribute(name)) image.removeAttribute(name);
        }
      }
      return container.innerHTML;
    };

    /** @param {ProseMirrorNode} doc */
    const restoreDoc = (doc) => {
      const view = editor?.view;
      if (!view || view.isDestroyed) return;
      reverting = true;
      try {
        const tr = view.state.tr.replaceWith(0, view.state.doc.content.size, doc.content);
        view.dispatch(tr.setMeta("addToHistory", false));
      } finally {
        reverting = false;
      }
    };

    const syncControls = () => {
      if (!mountedEl || !editor) return;

      for (const control of /** @type {NodeListOf<HTMLElement>} */ (
        mountedEl.querySelectorAll("[data-action]")
      )) {
        const action = actions[control.dataset.action ?? ""];
        if (!action) continue;
        if (action.active) {
          const active = action.active(editor);
          if (control.localName === "ui-toggle") {
            if ("pressed" in control) {
              /** @type {HTMLElement & { pressed: boolean }} */ (control).pressed = active;
            } else {
              control.toggleAttribute("pressed", active);
            }
          } else {
            control.toggleAttribute("data-active", active);
          }
        }
        if (action.enabled) {
          const enabled = action.enabled(editor);
          const toolbarButton = control.closest("ui-toolbar-button");
          if (toolbarButton) toolbarButton.toggleAttribute("disabled", !enabled);
          else /** @type {HTMLButtonElement} */ (control).disabled = !enabled;
        }
      }

      for (const item of /** @type {NodeListOf<HTMLElement>} */ (
        mountedEl.querySelectorAll("[data-table-action]")
      )) {
        const action = tableActions[item.dataset.tableAction ?? ""];
        if (action?.enabled) item.hidden = !action.enabled(editor);
        if (action?.active) item.dataset.state = action.active(editor) ? "checked" : "unchecked";
      }

      const block = Object.keys(blockTypes).find((key) =>
        blockTypes[key].active(/** @type {RichTextEditor} */ (editor)),
      );
      const label = mountedEl.querySelector("[data-slot=rich-text-editor-block-label]");
      const group = /** @type {(HTMLElement & { value: string | null }) | null} */ (
        mountedEl.querySelector("ui-menu-radio-group")
      );
      if (group) group.value = block ?? null;
      const checked = block && group?.querySelector(`[value="${block}"]`);
      if (checked && label) label.textContent = checked.getAttribute("data-label") ?? "";
      if (!block && label) label.textContent = label.getAttribute("data-default") ?? "";
    };

    const handleEditorUpdate = () => {
      syncControls();
      if (applyingProgrammatic || reverting || !editor || !textarea) return;

      const next = serializeHtml();
      if (next === lastValue) {
        lastDoc = editor.state.doc;
        return;
      }

      const reason = pendingReason ?? "input";
      const allowed = change("value", next, { reason });
      if (!allowed) {
        if (lastDoc) restoreDoc(lastDoc);
        syncControls();
        return;
      }

      lastValue = next;
      lastDoc = editor.state.doc;
      if (textarea.value !== next) {
        textarea.value = next;
        textarea.dispatchEvent(new Event("input", { bubbles: true }));
      }
    };

    const pickImage = () => {
      ensureMounted();
      if (!mountedEl || !upload || isReadOnly()) return false;
      const currentUpload = upload;
      if (!fileInput) {
        const input = document.createElement("input");
        input.type = "file";
        input.accept = currentUpload.accept.join(",");
        input.hidden = true;
        input.addEventListener(
          "change",
          () => {
            const file = input.files?.[0];
            input.value = "";
            if (!file || !canUpload(file) || !editor) return;
            editor.commands.uploadImage({
              file,
              uploader: createUploader(currentUpload),
              onError: ({ error, uploadTask }) => uploadFailed(error, uploadTask.objectURL),
            });
            editor.focus();
          },
          { signal: abortController?.signal },
        );
        fileInput = input;
        mountedEl.append(input);
      }
      fileInput.click();
      return true;
    };

    const openLinkPopover = () => {
      ensureMounted();
      if (!mountedEl || !editor || isReadOnly()) return false;
      const popover =
        /** @type {(HTMLElement & { api?: { open(options?: { anchor?: HTMLElement }): void } }) | null} */ (
          mountedEl.querySelector("[data-rich-text-editor-link]")
        );
      if (!popover?.api) return false;
      const trigger = /** @type {HTMLElement | null} */ (
        mountedEl.querySelector('ui-toolbar [data-action="link"]')
      );
      popover.api.open({ anchor: trigger ?? undefined });
      return true;
    };

    const actionHost = { pickImage, openLinkPopover };

    /**
     * @param {HTMLElement} el
     * @param {AbortSignal} signal
     */
    const setUpToolbar = (el, signal) => {
      // Toolbar and bubble controls keep the editor's focus and selection while pressed.
      // ui-sdk's change events don't bubble and are canceled here because the editor owns each state.
      el.addEventListener(
        "mousedown",
        (event) => {
          const target = /** @type {Element} */ (event.target);
          if (target.closest("[data-action], ui-menu-trigger, ui-popover-trigger")) {
            event.preventDefault();
          }
        },
        { signal },
      );
      el.addEventListener(
        "click",
        (event) => {
          if (!editor) return;
          const control = /** @type {HTMLElement | null} */ (
            /** @type {Element} */ (event.target).closest("button[data-action]")
          );
          if (!control || !el.contains(control)) return;
          if (control.closest("ui-toggle, ui-popover-trigger")) return;
          if (control.getAttribute("aria-disabled") === "true") return;
          event.preventDefault();
          const name = control.dataset.action ?? "";
          withReason("toolbar", () =>
            actions[name]?.run(/** @type {RichTextEditor} */ (editor), actionHost),
          );
          if (name !== "link" && name !== "image") editor.focus();
        },
        { signal },
      );
      el.addEventListener(
        "pressedchange",
        (event) => {
          if (!editor) return;
          const toggle = /** @type {HTMLElement} */ (event.target);
          if (toggle.localName !== "ui-toggle") return;
          const name = toggle.dataset.action ?? "";
          if (!actions[name]) return;
          event.preventDefault();
          withReason("toolbar", () =>
            actions[name].run(/** @type {RichTextEditor} */ (editor), actionHost),
          );
          if (name !== "link" && name !== "image") editor.focus();
          // ui-sdk ignores re-entrant state writes while a change event is dispatching.
          queueMicrotask(() => syncControls());
        },
        { capture: true, signal },
      );
      el.addEventListener(
        "valuechange",
        (event) => {
          if (!editor) return;
          const target = /** @type {Element} */ (event.target);
          if (target.localName !== "ui-menu-radio-group") return;
          const value = /** @type {CustomEvent<{ value: string }>} */ (event).detail.value;
          const block = blockTypes[value];
          if (!block) return;
          event.preventDefault();
          withReason("toolbar", () => block.run(/** @type {RichTextEditor} */ (editor)));
          const menu = /** @type {(Element & { open: boolean }) | null} */ (
            target.closest("ui-menu")
          );
          if (menu) menu.open = false;
          editor.focus();
          queueMicrotask(() => syncControls());
        },
        { capture: true, signal },
      );
    };

    /**
     * @param {HTMLElement} el
     * @param {AbortSignal} signal
     */
    const setUpLinkPopover = (el, signal) => {
      const popover = /** @type {(HTMLElement & { api?: { close(): boolean } }) | null} */ (
        el.querySelector("[data-rich-text-editor-link]")
      );
      if (!popover) return;
      const input = /** @type {HTMLInputElement} */ (popover.querySelector("input"));
      popover.addEventListener(
        "openchange",
        (event) => {
          if (!(/** @type {CustomEvent<{ value: boolean }>} */ (event).detail.value)) return;
          if (!editor) return;
          if (editor.marks.link.isActive()) editor.commands.expandLink();
          input.value = activeLinkHref(editor);
        },
        { signal },
      );
      /** @param {boolean} remove */
      const apply = (remove) => {
        if (!editor) return;
        const href = input.value.trim();
        withReason("link", () => {
          if (remove || !href) editor?.commands.removeLink();
          else editor?.commands.addLink({ href });
        });
        editor.focus();
        popover.api?.close();
      };
      input.addEventListener(
        "keydown",
        (event) => {
          if (event.key === "Enter") {
            event.preventDefault();
            apply(false);
          }
        },
        { signal },
      );
      popover.addEventListener(
        "click",
        (event) => {
          const button = /** @type {HTMLElement | null} */ (
            /** @type {Element} */ (event.target).closest("[data-link-action]")
          );
          if (button) apply(button.dataset.linkAction === "remove");
        },
        { signal },
      );
    };

    /**
     * @param {HTMLElement} el
     * @param {AbortSignal} signal
     */
    const setUpSlashMenu = (el, signal) => {
      const root =
        /** @type {(HTMLElement & { editor: RichTextEditor | null; regex: RegExp | null }) | null} */ (
          el.querySelector("prosekit-autocomplete-root")
        );
      if (!root || !editor) return;
      root.regex = /\/(|\S.*)$/u;
      root.editor = editor;
      for (const item of /** @type {NodeListOf<HTMLElement>} */ (
        root.querySelectorAll("[data-slash]")
      )) {
        item.addEventListener(
          "select",
          () => {
            if (!editor) return;
            const name = item.dataset.slash ?? "";
            withReason("slash-menu", () => {
              if (blockTypes[name]) blockTypes[name].run(/** @type {RichTextEditor} */ (editor));
              else actions[name]?.run(/** @type {RichTextEditor} */ (editor), actionHost);
            });
          },
          { signal },
        );
      }
    };

    /**
     * @param {HTMLElement} el
     * @param {AbortSignal} signal
     */
    const setUpTableHandles = (el, signal) => {
      if (!editor) return;
      for (const element of /** @type {NodeListOf<HTMLElement & { editor: RichTextEditor | null }>} */ (
        el.querySelectorAll("prosekit-table-handle-root, prosekit-table-handle-root *")
      )) {
        if (element.localName.startsWith("prosekit-table-handle-")) element.editor = editor;
      }
      for (const item of /** @type {NodeListOf<HTMLElement>} */ (
        el.querySelectorAll("[data-table-action]")
      )) {
        item.addEventListener(
          "select",
          () => {
            if (!editor) return;
            withReason("table-action", () =>
              tableActions[item.dataset.tableAction ?? ""]?.run(
                /** @type {RichTextEditor} */ (editor),
              ),
            );
            editor.focus();
          },
          { signal },
        );
      }
    };

    /** @param {HTMLElement} el */
    const setUpBubble = (el) => {
      const root = /** @type {(HTMLElement & { editor: RichTextEditor | null }) | null} */ (
        el.querySelector("prosekit-inline-popover-root")
      );
      if (root) root.editor = editor;
    };

    /** @param {HTMLElement} el */
    const formatShortcuts = (el) => {
      for (const key of el.querySelectorAll("kbd[data-key]")) {
        const token = key.getAttribute("data-key");
        if (token) key.textContent = formatShortcut(token);
      }
      for (const control of el.querySelectorAll("[data-shortcut]")) {
        const shortcut = control.getAttribute("data-shortcut");
        if (shortcut) control.setAttribute("aria-keyshortcuts", ariaKeyshortcuts(shortcut));
      }
    };

    const unmount = () => {
      abortController?.abort();
      abortController = null;
      unsubscribeUpdate?.();
      unsubscribeUpdate = null;

      if (mountedEl) {
        const autocomplete =
          /** @type {(HTMLElement & { editor: RichTextEditor | null }) | null} */ (
            mountedEl.querySelector("prosekit-autocomplete-root")
          );
        if (autocomplete) autocomplete.editor = null;
        for (const element of /** @type {NodeListOf<HTMLElement & { editor: RichTextEditor | null }>} */ (
          mountedEl.querySelectorAll("prosekit-table-handle-root, prosekit-table-handle-root *")
        )) {
          if (element.localName.startsWith("prosekit-table-handle-")) element.editor = null;
        }
        const bubble = /** @type {(HTMLElement & { editor: RichTextEditor | null }) | null} */ (
          mountedEl.querySelector("prosekit-inline-popover-root")
        );
        if (bubble) bubble.editor = null;
      }

      editor?.unmount();
      editor = null;
      fileInput?.remove();
      fileInput = null;
      mountedEl = null;
      textarea = null;
      content = null;
      upload = null;
      lastDoc = null;
    };

    context.onDestroy(unmount);

    /** @param {HTMLElement} el */
    const mount = (el) => {
      if (mountedEl === el && editor) return unmount;
      if (mountedEl && mountedEl !== el) unmount();

      const ta = /** @type {HTMLTextAreaElement | null} */ (el.querySelector(":scope > textarea"));
      const area = /** @type {HTMLElement | null} */ (
        el.querySelector(":scope > [data-slot=rich-text-editor-content]")
      );
      if (!ta || !area) return undefined;

      mountedEl = el;
      textarea = ta;
      content = area;
      abortController = new AbortController();
      const { signal } = abortController;

      const uploadUrl = el.dataset.uploadUrl;
      if (uploadUrl) {
        upload = {
          url: uploadUrl,
          accept: (el.dataset.accept ?? "image/*")
            .split(",")
            .map((type) => type.trim().toLowerCase()),
          maxFileSize: Number(el.dataset.maxFileSize) || 5 * 1024 * 1024,
          token: () => antiforgeryToken(),
        };
      }

      const disabled = isDisabled();
      const readonly = isReadOnly();
      const ed = createEditor({
        extension: defineExtension(ta.placeholder, readonly),
        defaultContent: toHtml(ta.value),
      });
      editor = ed;
      ed.mount(area);
      restoreImageSizes(ed, ta.value);

      lastValue = serializeHtml();
      lastDoc = ed.state.doc;
      store.set({ value: lastValue });

      unsubscribeUpdate = ed.use(defineUpdateHandler(() => handleEditorUpdate()));

      // A click on the field's label focuses the editor, as it would the textarea.
      const labelId = area.getAttribute("aria-labelledby")?.split(" ")[0];
      const label = labelId ? document.getElementById(labelId) : null;
      if (!disabled) label?.addEventListener("click", () => focus(), { signal });

      el.ownerDocument.addEventListener(
        "reset",
        (event) => {
          if (!textarea?.form || event.target !== textarea.form) return;
          queueMicrotask(() => {
            if (!editor || !textarea || isReadOnly()) return;
            const target = textarea.value;
            const prevDoc = editor.state.doc;
            const prevValue = lastValue;
            applyingProgrammatic = true;
            let normalized = prevValue;
            try {
              editor.setContent(toHtml(target));
              restoreImageSizes(editor, target);
              normalized = serializeHtml();
            } finally {
              applyingProgrammatic = false;
            }
            if (normalized === prevValue) {
              lastDoc = editor.state.doc;
              textarea.value = lastValue;
              syncControls();
              return;
            }
            const allowed = change("value", normalized, { reason: "reset", event });
            if (!allowed) {
              restoreDoc(prevDoc);
              textarea.value = prevValue;
              syncControls();
              return;
            }
            lastValue = normalized;
            lastDoc = editor.state.doc;
            textarea.value = normalized;
            syncControls();
          });
        },
        { signal },
      );

      if (!readonly) {
        setUpToolbar(el, signal);
        setUpLinkPopover(el, signal);
        setUpSlashMenu(el, signal);
        setUpTableHandles(el, signal);
        setUpBubble(el);
        formatShortcuts(el);
      }

      syncControls();
      return unmount;
    };

    const ensureMounted = () => {
      if (mountedEl && editor) return;
      const host = context.options().host;
      if (host instanceof HTMLElement) mount(host);
    };

    const getValue = () => {
      ensureMounted();
      return store.get().value;
    };

    /**
     * @param {string} next
     * @param {RichTextEditorChangeOptions} [options]
     */
    const setValue = (next, options = {}) => {
      ensureMounted();
      if (!editor || !textarea || isReadOnly()) return false;
      const raw = String(next ?? "");
      const prevDoc = editor.state.doc;
      const prevValue = lastValue;
      applyingProgrammatic = true;
      let normalized = prevValue;
      try {
        editor.setContent(toHtml(raw));
        restoreImageSizes(editor, raw);
        normalized = serializeHtml();
      } finally {
        applyingProgrammatic = false;
      }

      if (normalized === prevValue) {
        lastDoc = editor.state.doc;
        syncControls();
        return true;
      }

      const allowed = change("value", normalized, {
        reason: options.reason ?? "imperative",
        event: options.event,
      });
      if (!allowed) {
        restoreDoc(prevDoc);
        syncControls();
        return false;
      }

      lastValue = normalized;
      lastDoc = editor.state.doc;
      if (textarea.value !== normalized) {
        textarea.value = normalized;
        textarea.dispatchEvent(new Event("input", { bubbles: true }));
      }
      syncControls();
      return true;
    };

    const focus = () => {
      ensureMounted();
      if (!mountedEl || isDisabled()) return false;
      if (isReadOnly()) {
        content?.focus();
        return true;
      }
      editor?.focus();
      return true;
    };

    return {
      getValue,
      setValue,
      focus,
      openLinkPopover,
      pickImage,
      internal: {
        mount,
      },
    };
  },
  slots: (slot) => ({
    root: slot({
      attrs: () => ({}),
      bind: (el, { api }) => api.internal.mount(el),
    }),
  }),
  agent: {
    actions: ["setValue", "focus", "openLinkPopover", "pickImage"],
  },
});

/**
 * The href of the link mark at the cursor or inside the current selection, or empty if none.
 *
 * @param {RichTextEditor} editor
 */
function activeLinkHref(editor) {
  const { from, to, $from } = editor.state.selection;
  const atCursor = $from.marks().find((mark) => mark.type.name === "link");
  if (atCursor) return atCursor.attrs.href ?? "";
  let href = "";
  if (from < to) {
    editor.state.doc.nodesBetween(from, to, (node) => {
      if (href) return false;
      const found = node.marks.find((mark) => mark.type.name === "link");
      if (found) href = found.attrs.href ?? "";
    });
  }
  return href;
}

/**
 * The textarea's value as HTML. A value without tags, such as text written before the field became
 * rich text, becomes paragraphs: one per blank-line-separated block, with line breaks kept.
 *
 * @param {string} value
 */
function toHtml(value) {
  if (!value.trim()) return "<p></p>";
  if (/<[a-z][\s\S]*>/i.test(value)) return value;
  const escape = (/** @type {string} */ text) =>
    text.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
  return value
    .split(/\r?\n\s*\r?\n/)
    .map((block) => `<p>${escape(block.trim()).replace(/\r?\n/g, "<br>")}</p>`)
    .join("");
}

/**
 * ProseKit reads an image's size from its rendered box, which a parsed value doesn't have, so the
 * sizes saved with resized images are put back from their attributes.
 *
 * @param {RichTextEditor} editor
 * @param {string} value
 */
function restoreImageSizes(editor, value) {
  const template = document.createElement("template");
  template.innerHTML = value;
  const sizes = [...template.content.querySelectorAll("img[src]")].map((image) => ({
    width: Number(image.getAttribute("width")) || null,
    height: Number(image.getAttribute("height")) || null,
  }));
  if (!sizes.some((size) => size.width || size.height)) return;

  const { state } = editor.view;
  const tr = state.tr;
  let index = 0;
  state.doc.descendants((node, pos) => {
    if (node.type.name !== "image") return;
    const size = sizes[index++];
    if (size && (size.width || size.height)) {
      tr.setNodeMarkup(pos, undefined, { ...node.attrs, ...size });
    }
  });
  if (tr.docChanged) editor.view.dispatch(tr.setMeta("addToHistory", false));
}

registerAutocompleteRootElement();
registerAutocompletePositionerElement();
registerAutocompletePopupElement();
registerAutocompleteItemElement();
registerAutocompleteEmptyElement();
registerInlinePopoverRootElement();
registerInlinePopoverPositionerElement();
registerInlinePopoverPopupElement();
registerMenuPositionerElement();
registerMenuPopupElement();
registerMenuItemElement();
registerResizableRootElement();
registerResizableHandleElement();
registerTableHandleRootElement();
registerTableHandleDragPreviewElement();
registerTableHandleDropIndicatorElement();
registerTableHandleColumnPositionerElement();
registerTableHandleColumnPopupElement();
registerTableHandleColumnMenuRootElement();
registerTableHandleColumnMenuTriggerElement();
registerTableHandleRowPositionerElement();
registerTableHandleRowPopupElement();
registerTableHandleRowMenuRootElement();
registerTableHandleRowMenuTriggerElement();

export const richTextEditorParts = createParts(richTextEditor, {
  root: {
    tag: "ui-sa-rich-text-editor",
    display: "block",
    kinds: { host: null },
    options: (el) => ({ host: el }),
    state: {
      value: {
        get: (api) => api.getValue(),
        set: (api, value) => api.setValue(String(value ?? "")),
      },
    },
    api: ["getValue", "setValue", "focus", "openLinkPopover", "pickImage"],
  },
});
