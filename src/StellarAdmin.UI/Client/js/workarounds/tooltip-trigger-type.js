/**
 * Workaround for an upstream @ui-sdk/web (0.1.0-beta.13) bug where `<ui-tooltip-trigger>`
 * unconditionally writes `type="button"` onto its bound child element. That overwrites
 * `type="submit"` on submit buttons (breaking form submission, e.g. delete buttons in
 * `_IndexDataGrid.cshtml`), overwrites `<input>` types to `type="button"` (turning text inputs
 * into push buttons), and stamps invalid `type="button"` onto links, textareas, selects and
 * labels.
 *
 * Tracked upstream in:
 * - https://github.com/vercel-labs/ui/issues/1079
 * - https://github.com/vercel-labs/ui/issues/1745
 *
 * Revisit and remove this workaround once those issues are closed and `@ui-sdk/web` is updated.
 */

/** @typedef {{ count: number; restore: () => void }} GuardEntry */

/** @type {WeakMap<Element, GuardEntry>} */
const guardedElements = new WeakMap();

/** @type {WeakMap<Element, Element>} */
const triggerTargets = new WeakMap();

/** @param {Element} trigger */
function findTarget(trigger) {
  let current = trigger.firstElementChild;
  while (current && current.localName.startsWith("ui-") && current.firstElementChild) {
    current = current.firstElementChild;
  }
  return current;
}

/** @param {Element} element */
function shouldPreserveType(element) {
  if (element.localName !== "button") return true;
  const type = element.getAttribute("type")?.toLowerCase();
  return type !== undefined && type !== "button";
}

/** @param {Element} element */
function guardTypeAttribute(element) {
  const existing = guardedElements.get(element);
  if (existing) {
    existing.count += 1;
    return;
  }

  const preserveRemoval = element.hasAttribute("type");
  const hadOwnSet = Object.prototype.hasOwnProperty.call(element, "setAttribute");
  const hadOwnRemove = Object.prototype.hasOwnProperty.call(element, "removeAttribute");
  const prevSet = element.setAttribute;
  const prevRemove = element.removeAttribute;

  /**
   * @param {string} name
   * @param {string} value
   */
  element.setAttribute = function guardedSetAttribute(name, value) {
    if (name.toLowerCase() === "type" && String(value).toLowerCase() === "button") {
      return;
    }
    return prevSet.call(this, name, value);
  };

  if (preserveRemoval) {
    /** @param {string} name */
    element.removeAttribute = function guardedRemoveAttribute(name) {
      if (name.toLowerCase() === "type") {
        return;
      }
      return prevRemove.call(this, name);
    };
  }

  guardedElements.set(element, {
    count: 1,
    restore() {
      if (hadOwnSet) element.setAttribute = prevSet;
      else
        delete (
          /** @type {Record<string, unknown>} */ (/** @type {unknown} */ (element)).setAttribute
        );
      if (preserveRemoval) {
        if (hadOwnRemove) element.removeAttribute = prevRemove;
        else {
          delete (
            /** @type {Record<string, unknown>} */ (
              /** @type {unknown} */ (element)
            ).removeAttribute
          );
        }
      }
    },
  });
}

/** @param {Element} element */
function unguardTypeAttribute(element) {
  const entry = guardedElements.get(element);
  if (!entry) return;
  entry.count -= 1;
  if (entry.count <= 0) {
    entry.restore();
    guardedElements.delete(element);
  }
}

/**
 * Intercepts `customElements.define("ui-tooltip-trigger", ...)` before `@ui-sdk/web/tooltip`
 * registers the element (the Custom Elements spec snapshots lifecycle callbacks at `define` time),
 * patches `connectedCallback`/`disconnectedCallback` on its prototype, and immediately restores
 * `customElements.define`.
 */
const originalDefine = customElements.define.bind(customElements);

/**
 * @param {string} name
 * @param {CustomElementConstructor} constructor
 * @param {ElementDefinitionOptions} [options]
 */
customElements.define = function defineWithTooltipTriggerGuard(name, constructor, options) {
  if (name === "ui-tooltip-trigger") {
    customElements.define = originalDefine;
    const proto =
      /** @type {HTMLElement & { connectedCallback?: () => void; disconnectedCallback?: () => void }} */ (
        constructor.prototype
      );
    const originalConnected = proto.connectedCallback;
    const originalDisconnected = proto.disconnectedCallback;

    proto.connectedCallback = function connectedCallback() {
      const target = findTarget(this);
      if (target && shouldPreserveType(target)) {
        guardTypeAttribute(target);
        triggerTargets.set(this, target);
      }
      originalConnected?.call(this);
    };

    proto.disconnectedCallback = function disconnectedCallback() {
      originalDisconnected?.call(this);
      const target = triggerTargets.get(this);
      if (target) {
        triggerTargets.delete(this);
        unguardTypeAttribute(target);
      }
    };
  }

  return originalDefine(name, constructor, options);
};
