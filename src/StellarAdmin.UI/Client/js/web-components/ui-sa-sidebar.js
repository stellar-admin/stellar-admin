import { bindLayer, createChange, createCookieStorage, definePrimitive } from "@ui-sdk/core";
import { createParts, wrappedButton } from "@ui-sdk/web";

/** @typedef {"trigger-press" | "close-press" | "escape-key" | "outside-press" | "window-blur" | "breakpoint" | "imperative"} SidebarOpenChangeReason */

/** @typedef {import("@ui-sdk/core").ChangeSource} ChangeSource */
/** @typedef {import("@ui-sdk/core").ChangeDetails<SidebarOpenChangeReason>} SidebarOpenChangeDetails */

/**
 * @typedef {{
 *   open?: boolean;
 *   defaultOpen?: boolean;
 *   onOpenChange?: (open: boolean, details: SidebarOpenChangeDetails) => void;
 *   openMobile?: boolean;
 *   onOpenMobileChange?: (open: boolean, details: SidebarOpenChangeDetails) => void;
 *   cookie?: string;
 * }} SidebarOptions
 */

/**
 * @typedef {{
 *   open: boolean;
 *   openMobile: boolean;
 *   mobile: boolean;
 * }} SidebarState
 */

/**
 * @typedef {{
 *   reason?: SidebarOpenChangeReason;
 *   event?: Event;
 *   source?: ChangeSource;
 * }} SidebarChangeOptions
 */

const DESKTOP_QUERY = "(min-width: 768px)";

const FOCUSABLE_SELECTOR = [
  "a[href]",
  "area[href]",
  "button:not([disabled])",
  "input:not([disabled]):not([type='hidden'])",
  "select:not([disabled])",
  "textarea:not([disabled])",
  "iframe",
  "object",
  "embed",
  "[contenteditable]",
  "[tabindex]:not([tabindex='-1'])",
].join(",");

/** @returns {boolean} */
const readIsMobile = () =>
  typeof window !== "undefined" &&
  typeof window.matchMedia === "function" &&
  !window.matchMedia(DESKTOP_QUERY).matches;

/**
 * Marks every sibling outside `keepEl` up to `document.body` as `inert`,
 * returning a cleanup that restores only the elements we changed.
 * @param {HTMLElement} keepEl
 * @returns {() => void}
 */
function inertOutside(keepEl) {
  /** @type {HTMLElement[]} */
  const changed = [];
  /** @type {HTMLElement | null} */
  let current = keepEl;

  while (current && current !== document.body && current.parentElement) {
    const parent = current.parentElement;
    for (const child of parent.children) {
      if (child === current || !(child instanceof HTMLElement)) continue;
      if (child.inert) continue;
      if (child.tagName === "SCRIPT" || child.tagName === "STYLE" || child.tagName === "TEMPLATE") {
        continue;
      }
      child.inert = true;
      changed.push(child);
    }
    current = parent;
  }

  return () => {
    for (const el of changed) {
      el.inert = false;
    }
  };
}

/**
 * Focuses the first visible focusable descendant inside `container`, or the container itself.
 * @param {HTMLElement} container
 */
function focusInside(container) {
  for (const candidate of container.querySelectorAll(FOCUSABLE_SELECTOR)) {
    if (candidate instanceof HTMLElement && !candidate.closest("[inert]")) {
      candidate.focus();
      if (document.activeElement === candidate) return;
    }
  }

  if (!container.hasAttribute("tabindex")) {
    container.setAttribute("tabindex", "-1");
  }
  container.focus();
}

export const sidebar = definePrimitive({
  name: "sidebar",
  options: {
    open: "boolean",
    defaultOpen: "boolean",
    onOpenChange: "callback",
    openMobile: "boolean",
    onOpenMobileChange: "callback",
    cookie: "string",
  },
  controlled: ["open", "openMobile"],
  /**
   * @param {SidebarOptions} options
   * @returns {SidebarState}
   */
  state: (options) => ({
    open: options.open ?? options.defaultOpen ?? true,
    openMobile: options.openMobile ?? false,
    mobile: readIsMobile(),
  }),
  sync: (options) => {
    /** @type {Partial<SidebarState>} */
    const patch = {};
    let changed = false;
    if (options.open !== undefined) {
      patch.open = Boolean(options.open);
      changed = true;
    }
    if (options.openMobile !== undefined) {
      patch.openMobile = Boolean(options.openMobile);
      changed = true;
    }
    return changed ? patch : undefined;
  },
  api: (context) => {
    const { store, options } = context;
    const change = createChange(context);

    /** @type {HTMLElement | null} */
    let rootEl = null;
    /** @type {HTMLElement | null} */
    let sidebarEl = null;
    /** @type {HTMLElement | null} */
    let containerEl = null;
    /** @type {HTMLElement | null} */
    let backdropEl = null;
    /** @type {HTMLElement | null} */
    let lastTriggerEl = null;
    /** @type {HTMLElement | null} */
    let returnFocusEl = null;
    /** @type {(() => void) | null} */
    let cleanupMobileModal = null;
    let addedDefaultAriaLabel = false;
    let addedFallbackTabIndex = false;

    /** @type {ReturnType<typeof createCookieStorage> | null} */
    let storage = null;
    let storageKey = "";

    const getStorage = () => {
      const key = options().cookie?.trim() ?? "";
      if (!key) {
        storage = null;
        storageKey = "";
        return null;
      }
      if (!storage || storageKey !== key) {
        storage = createCookieStorage(key);
        storageKey = key;
      }
      return storage;
    };

    /** @returns {string} */
    const getCollapsibleMode = () => sidebarEl?.dataset.collapsibleConfig ?? "";

    const isCollapsible = () => Boolean(sidebarEl && getCollapsibleMode());

    const findFallbackTrigger = () => {
      if (lastTriggerEl?.isConnected) return lastTriggerEl;
      const inside = rootEl?.querySelector(
        'ui-sa-sidebar-trigger button, [data-slot="sidebar-trigger"]',
      );
      if (inside instanceof HTMLElement) return inside;
      if (rootEl?.id) {
        const external = document.querySelector(
          `ui-sa-sidebar-trigger[for="${CSS.escape(rootEl.id)}"] button`,
        );
        if (external instanceof HTMLElement) return external;
      }
      return null;
    };

    const releaseMobileModal = (restoreFocus) => {
      if (!cleanupMobileModal) return;
      const cleanup = cleanupMobileModal;
      cleanupMobileModal = null;
      cleanup();

      const target = returnFocusEl;
      returnFocusEl = null;

      if (restoreFocus && target?.isConnected) {
        const active = document.activeElement;
        if (
          !active ||
          active === document.body ||
          containerEl?.contains(active) ||
          active === backdropEl
        ) {
          target.focus();
        }
      }
    };

    const activateMobileModal = () => {
      if (cleanupMobileModal || !sidebarEl || !containerEl) return;

      returnFocusEl = lastTriggerEl?.isConnected
        ? lastTriggerEl
        : document.activeElement instanceof HTMLElement &&
            !containerEl.contains(document.activeElement)
          ? document.activeElement
          : findFallbackTrigger();

      const releaseInert = inertOutside(sidebarEl);
      const prevOverflow = document.body.style.overflow;
      document.body.style.overflow = "hidden";

      const unbindLayer = bindLayer(containerEl, {
        modal: true,
        contains: (target) => Boolean(backdropEl?.contains(target)),
        onDismiss: (reason, event) => {
          setOpenMobile(false, { reason, event });
        },
      });

      const hadTabIndex = containerEl.hasAttribute("tabindex");
      if (!containerEl.contains(document.activeElement)) {
        focusInside(containerEl);
        addedFallbackTabIndex = !hadTabIndex && containerEl.hasAttribute("tabindex");
      }

      cleanupMobileModal = () => {
        unbindLayer();
        releaseInert();
        document.body.style.overflow = prevOverflow;
        if (addedFallbackTabIndex && containerEl) {
          containerEl.removeAttribute("tabindex");
          addedFallbackTabIndex = false;
        }
      };
    };

    const syncDom = () => {
      const mode = getCollapsibleMode();
      if (!sidebarEl || !mode) return;

      const { open, openMobile, mobile } = store.get();
      const collapsed = !open;
      const mobileOpen = mobile && openMobile;

      sidebarEl.dataset.state = open ? "expanded" : "collapsed";
      sidebarEl.dataset.mobile = openMobile ? "open" : "closed";
      sidebarEl.dataset.collapsible = !mobile && collapsed ? mode : "";

      if (containerEl) {
        if (!containerEl.id) {
          containerEl.id = `${context.id}-panel`;
        }

        const panelHidden =
          (mobile && !openMobile) || (!mobile && collapsed && mode === "offcanvas");
        const hadFocusInside = containerEl.contains(document.activeElement);

        if (mobileOpen) {
          containerEl.inert = false;
          containerEl.setAttribute("role", "dialog");
          containerEl.setAttribute("aria-modal", "true");
          if (
            !containerEl.hasAttribute("aria-label") &&
            !containerEl.hasAttribute("aria-labelledby")
          ) {
            containerEl.setAttribute("aria-label", "Sidebar");
            addedDefaultAriaLabel = true;
          }
          activateMobileModal();
        } else {
          releaseMobileModal(panelHidden);
          containerEl.removeAttribute("role");
          containerEl.removeAttribute("aria-modal");
          if (addedDefaultAriaLabel) {
            containerEl.removeAttribute("aria-label");
            addedDefaultAriaLabel = false;
          }
          if (panelHidden && hadFocusInside && !mobile) {
            findFallbackTrigger()?.focus();
          }
          containerEl.inert = panelHidden;
        }
      }
    };

    /**
     * @param {boolean} next
     * @param {SidebarChangeOptions} [opts]
     */
    const setOpen = (next, opts) => {
      if (!isCollapsible()) return false;
      const value = Boolean(next);
      if (store.get().open === value) return false;
      const applied = change("open", value, {
        reason: opts?.reason ?? "imperative",
        event: opts?.event,
        source: opts?.source,
      });
      if (applied) {
        getStorage()?.set(value ? "expanded" : "collapsed");
      }
      return applied;
    };

    /**
     * @param {boolean} next
     * @param {SidebarChangeOptions} [opts]
     */
    const setOpenMobile = (next, opts) => {
      if (!isCollapsible()) return false;
      const value = Boolean(next);
      if (store.get().openMobile === value) return false;
      return change("openMobile", value, {
        reason: opts?.reason ?? "imperative",
        event: opts?.event,
        source: opts?.source,
      });
    };

    /** @param {SidebarChangeOptions} [opts] */
    const open = (opts) => setOpen(true, opts);

    /** @param {SidebarChangeOptions} [opts] */
    const close = (opts) => setOpen(false, opts);

    /** @param {SidebarChangeOptions} [opts] */
    const openMobile = (opts) => setOpenMobile(true, opts);

    /** @param {SidebarChangeOptions} [opts] */
    const closeMobile = (opts) => setOpenMobile(false, opts);

    /** @param {SidebarChangeOptions} [opts] */
    const toggle = (opts) => {
      const reason = opts?.reason ?? "imperative";
      if (store.get().mobile) {
        return setOpenMobile(!store.get().openMobile, { ...opts, reason });
      }
      return setOpen(!store.get().open, { ...opts, reason });
    };

    /** @param {HTMLElement} el */
    const bindRoot = (el) => {
      rootEl = el;
      sidebarEl = /** @type {HTMLElement | null} */ (el.querySelector('[data-slot="sidebar"]'));
      containerEl = /** @type {HTMLElement | null} */ (
        sidebarEl?.querySelector('[data-slot="sidebar-container"]') ?? null
      );
      backdropEl = /** @type {HTMLElement | null} */ (
        sidebarEl?.querySelector('[data-slot="sidebar-backdrop"]') ?? null
      );
      const innerEl = /** @type {HTMLElement | null} */ (
        sidebarEl?.querySelector('[data-slot="sidebar-inner"]') ?? sidebarEl
      );
      const contentEl = /** @type {HTMLElement | null} */ (
        innerEl?.querySelector('[data-slot="sidebar-content"]') ?? null
      );

      const syncScroll = () => {
        if (!innerEl || !contentEl) return;
        const scrolledTop = contentEl.scrollTop > 2;
        const scrolledBottom =
          contentEl.scrollTop + contentEl.clientHeight < contentEl.scrollHeight - 2;
        if (scrolledTop) innerEl.dataset.scrolledTop = "true";
        else delete innerEl.dataset.scrolledTop;
        if (scrolledBottom) innerEl.dataset.scrolledBottom = "true";
        else delete innerEl.dataset.scrolledBottom;
      };

      contentEl?.addEventListener("scroll", syncScroll, { passive: true });
      const resizeObserver =
        contentEl && typeof ResizeObserver !== "undefined" ? new ResizeObserver(syncScroll) : null;
      if (resizeObserver && contentEl) {
        resizeObserver.observe(contentEl);
      }

      // Hydrate desktop state from cookie when uncontrolled (covers static/cached pages).
      if (options().open === undefined) {
        const saved = getStorage()?.get();
        if (saved === "collapsed" && store.get().open) {
          store.set({ open: false });
        } else if (saved === "expanded" && !store.get().open) {
          store.set({ open: true });
        }
      }

      const mql =
        typeof window !== "undefined" && typeof window.matchMedia === "function"
          ? window.matchMedia(DESKTOP_QUERY)
          : null;

      const onBreakpointChange = () => {
        const mobile = mql ? !mql.matches : false;
        const state = store.get();
        if (state.mobile !== mobile) {
          store.set({ mobile });
        }
        if (!mobile && store.get().openMobile) {
          setOpenMobile(false, { reason: "breakpoint" });
        }
      };

      if (mql) {
        const mobile = !mql.matches;
        if (store.get().mobile !== mobile) {
          store.set({ mobile });
        }
        mql.addEventListener("change", onBreakpointChange);
      }

      const unsub = store.subscribe(() => {
        syncDom();
        syncScroll();
      });
      syncDom();
      syncScroll();

      return () => {
        unsub();
        contentEl?.removeEventListener("scroll", syncScroll);
        resizeObserver?.disconnect();
        mql?.removeEventListener("change", onBreakpointChange);
        releaseMobileModal(false);
        rootEl = null;
        sidebarEl = null;
        containerEl = null;
        backdropEl = null;
        lastTriggerEl = null;
      };
    };

    /** @param {HTMLElement | null} el */
    const noteTrigger = (el) => {
      if (el) lastTriggerEl = el;
    };

    /** @param {HTMLElement | null} el */
    const setBackdropEl = (el) => {
      backdropEl = el;
    };

    return {
      isOpen: () => store.get().open,
      setOpen,
      open,
      close,
      isOpenMobile: () => store.get().openMobile,
      setOpenMobile,
      openMobile,
      closeMobile,
      isMobile: () => store.get().mobile,
      toggle,
      bindRoot,
      noteTrigger,
      setBackdropEl,
    };
  },
  slots: (slot) => ({
    root: slot({
      attrs: (state) => ({
        "data-state": state.open ? "expanded" : "collapsed",
        "data-mobile": state.openMobile ? "open" : "closed",
      }),
      bind: (el, { api }) => api.bindRoot(el),
    }),
    trigger: slot({
      attrs: (state, { id }) => {
        const expanded = state.mobile ? state.openMobile : state.open;
        return {
          type: "button",
          "aria-expanded": String(expanded),
          "aria-controls": `${id}-panel`,
          "data-state": expanded ? "open" : "closed",
        };
      },
      press: ({ api }, event) => {
        if (event?.currentTarget instanceof HTMLElement) {
          api.noteTrigger(event.currentTarget);
        }
        api.toggle({ reason: "trigger-press", event });
      },
    }),
    backdrop: slot({
      attrs: (state) => ({
        type: "button",
        tabindex: "-1",
        "aria-hidden": state.mobile && state.openMobile ? undefined : "true",
      }),
      bind: (el, { api }) => {
        api.setBackdropEl(el);
        return () => api.setBackdropEl(null);
      },
      press: ({ api }, event) => {
        api.closeMobile({ reason: "close-press", event });
      },
    }),
  }),
  agent: {
    actions: ["open", "close", "toggle", "openMobile", "closeMobile"],
  },
});

export const sidebarParts = createParts(sidebar, {
  root: {
    tag: "ui-sa-sidebar",
    display: "block",
    state: {
      open: {
        get: (api) => api.isOpen(),
        set: (api, value) => api.setOpen(Boolean(value)),
      },
      openMobile: {
        get: (api) => api.isOpenMobile(),
        set: (api, value) => api.setOpenMobile(Boolean(value)),
      },
    },
    api: [
      "isOpen",
      "setOpen",
      "open",
      "close",
      "isOpenMobile",
      "setOpenMobile",
      "openMobile",
      "closeMobile",
      "isMobile",
      "toggle",
    ],
  },
  trigger: {
    tag: "ui-sa-sidebar-trigger",
    target: wrappedButton,
    display: "contents",
  },
  backdrop: {
    tag: "ui-sa-sidebar-backdrop",
    target: wrappedButton,
    display: "contents",
  },
});

if (sidebarParts.Root) {
  Object.defineProperty(sidebarParts.Root.prototype, "isMobile", {
    get() {
      return this.api?.isMobile() ?? false;
    },
    configurable: true,
  });
}
