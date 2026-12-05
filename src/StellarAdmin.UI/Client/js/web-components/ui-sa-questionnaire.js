import { createChange, definePrimitive, isComposing, matchesShortcut } from "@ui-sdk/core";
import { createParts } from "@ui-sdk/web";

const CHOICE = '[data-slot="questionnaire-choice"]';
const CHOICE_INPUT = '[data-slot="questionnaire-choice-input"]';
const INPUT = '[data-slot="questionnaire-input"]';
const ITEM = '[data-slot="questionnaire-item"]';
const TITLE = '[data-slot="questionnaire-title"]';
const ANSWER = `${CHOICE_INPUT}, ${INPUT}`;
const REPLACING_INPUT = `${INPUT}[data-replaces-choices]`;
const TEXTUAL_TYPES = ["email", "password", "search", "tel", "text", "url"];

/** @type {WeakMap<HTMLInputElement, string | null>} */
const formOwner = new WeakMap();

/**
 * @typedef {Record<string, string | string[] | null>} QuestionnaireValue
 * @typedef {"item-press" | "shortcut" | "keyboard" | "input" | "imperative" | "clear" | "reset"} QuestionnaireChangeReason
 * @typedef {import("@ui-sdk/core").ChangeDetails<QuestionnaireChangeReason>} QuestionnaireChangeDetails
 * @typedef {{ reason?: QuestionnaireChangeReason; event?: Event }} QuestionnaireChangeOptions
 * @typedef {HTMLElement | string | number} QuestionnaireItemTarget
 * @typedef {{
 *   host?: HTMLElement;
 *   onValueChange?: (value: QuestionnaireValue, details: QuestionnaireChangeDetails) => void;
 * }} QuestionnaireOptions
 * @typedef {{
 *   value: QuestionnaireValue;
 * }} QuestionnaireState
 */

export const questionnaire = definePrimitive({
  name: "questionnaire",
  label: "questionnaire",
  options: {
    host: "value",
    onValueChange: "callback",
  },
  /**
   * @param {QuestionnaireOptions} _options
   * @returns {QuestionnaireState}
   */
  state: (_options) => ({
    value: {},
  }),
  api: (context) => {
    const { store } = context;
    const change = createChange(context);

    /** @type {HTMLElement | null} */
    let mountedEl = null;
    /** @type {HTMLFormElement | null} */
    let observedForm = null;
    /** @type {QuestionnaireChangeReason | null} */
    let pendingReason = null;
    let applyingProgrammatic = false;
    /** @type {WeakMap<HTMLInputElement, boolean>} */
    const committedChecked = new WeakMap();
    /** @type {WeakMap<HTMLInputElement, string>} */
    const committedText = new WeakMap();

    /** @returns {HTMLElement[]} */
    const getItems = () => {
      if (!mountedEl) return [];
      return Array.from(
        /** @type {NodeListOf<HTMLElement>} */ (mountedEl.querySelectorAll(ITEM)),
      ).filter((item) => item.closest("ui-sa-questionnaire") === mountedEl);
    };

    /**
     * @param {HTMLElement} item
     * @returns {HTMLInputElement[]}
     */
    const getChoices = (item) =>
      Array.from(/** @type {NodeListOf<HTMLInputElement>} */ (item.querySelectorAll(CHOICE_INPUT)));

    /**
     * @param {HTMLElement} item
     * @returns {HTMLInputElement[]}
     */
    const getInputs = (item) =>
      Array.from(/** @type {NodeListOf<HTMLInputElement>} */ (item.querySelectorAll(INPUT)));

    /**
     * @param {HTMLElement} item
     * @returns {HTMLInputElement[]}
     */
    const getAnswers = (item) =>
      Array.from(
        /** @type {NodeListOf<HTMLInputElement>} */ (item.querySelectorAll(ANSWER)),
      ).filter((answer) => !answer.disabled);

    /**
     * @param {HTMLElement} item
     * @param {number} index
     * @returns {string}
     */
    const itemKeyOf = (item, index) => {
      const choices = getChoices(item);
      const firstNamed = choices.find((c) => c.name)?.name;
      return firstNamed || item.id || String(index);
    };

    /**
     * @param {HTMLInputElement} input
     * @param {string} itemKey
     * @param {number} inputIndex
     * @param {number} inputCount
     * @returns {string}
     */
    const inputKeyOf = (input, itemKey, inputIndex, inputCount) =>
      input.name ||
      input.id ||
      (inputCount === 1 ? `${itemKey}-input` : `${itemKey}-input-${inputIndex}`);

    /**
     * @param {HTMLElement} item
     * @returns {boolean}
     */
    const isMultiple = (item) =>
      item.hasAttribute("data-multiple") || getChoices(item).some((c) => c.type === "checkbox");

    /**
     * Reads the active questionnaire answers as a plain map keyed by field name.
     * @param {{ overrideInput?: HTMLInputElement; overrideItem?: HTMLElement; choicesCleared?: boolean }} [projection]
     * @returns {QuestionnaireValue}
     */
    const readValue = (projection) => {
      /** @type {QuestionnaireValue} */
      const record = {};
      const items = getItems();

      for (let i = 0; i < items.length; i++) {
        const item = items[i];
        const key = itemKeyOf(item, i);
        const choices = getChoices(item);
        const inputs = getInputs(item);
        const cleared = Boolean(projection?.choicesCleared && projection.overrideItem === item);
        const checkedChoices = cleared ? [] : choices.filter((c) => c.checked);

        if (choices.length > 0) {
          record[key] = isMultiple(item)
            ? checkedChoices.map((c) => c.value)
            : (checkedChoices[0]?.value ?? null);
        }

        const anyChoiceChecked = checkedChoices.length > 0;
        for (let j = 0; j < inputs.length; j++) {
          const input = inputs[j];
          const inputKey = inputKeyOf(input, key, j, inputs.length);
          const hasText = input.value.trim().length > 0;
          const active = input.matches(REPLACING_INPUT) ? !anyChoiceChecked && hasText : hasText;
          record[inputKey] = active ? input.value : null;
        }
      }

      return record;
    };

    /** @param {HTMLElement} item */
    const captureItemCommitted = (item) => {
      for (const choice of getChoices(item)) {
        committedChecked.set(choice, choice.checked);
      }
      for (const input of getInputs(item)) {
        committedText.set(input, input.value);
      }
    };

    const captureAllCommitted = () => {
      for (const item of getItems()) {
        captureItemCommitted(item);
      }
    };

    /** @param {HTMLElement} item */
    const restoreItemCommitted = (item) => {
      for (const choice of getChoices(item)) {
        if (committedChecked.has(choice)) {
          choice.checked = Boolean(committedChecked.get(choice));
        }
      }
      for (const input of getInputs(item)) {
        if (committedText.has(input)) {
          input.value = committedText.get(input) ?? "";
        }
      }
    };

    /**
     * Keeps each replacing free-text input in the form only when it holds text and no choice is
     * checked, using `form=""` so it stops posting and validating without losing what was typed.
     * @param {HTMLElement} item
     */
    const syncItem = (item) => {
      const chosen = getChoices(item).some((choice) => choice.checked);

      for (const input of /** @type {NodeListOf<HTMLInputElement>} */ (
        item.querySelectorAll(REPLACING_INPUT)
      )) {
        if (!formOwner.has(input)) {
          formOwner.set(input, input.getAttribute("form"));
        }

        if (!chosen && input.value.trim().length > 0) {
          setAttribute(input, "form", formOwner.get(input) ?? null);
          continue;
        }

        input.setAttribute("form", "");
      }
    };

    const syncItems = () => {
      for (const item of getItems()) {
        syncItem(item);
      }
      captureAllCommitted();
      store.set({ value: readValue() });
    };

    /**
     * @param {Element} target
     * @returns {HTMLElement | null}
     */
    const resolveEventItem = (target) => {
      const item = /** @type {HTMLElement | null} */ (target.closest(ITEM));
      if (item && mountedEl && item.closest("ui-sa-questionnaire") === mountedEl) {
        return item;
      }

      const items = getItems();
      return items.length === 1 ? items[0] : null;
    };

    /**
     * @param {QuestionnaireItemTarget} spec
     * @returns {{ item: HTMLElement; input: HTMLInputElement | null } | null}
     */
    const resolveTarget = (spec) => {
      if (!mountedEl) return null;
      const items = getItems();

      if (spec instanceof HTMLElement) {
        if (spec.matches(ITEM) && spec.closest("ui-sa-questionnaire") === mountedEl) {
          return { item: spec, input: null };
        }
        if (spec instanceof HTMLInputElement && spec.matches(INPUT)) {
          const item = /** @type {HTMLElement | null} */ (spec.closest(ITEM));
          if (item && item.closest("ui-sa-questionnaire") === mountedEl) {
            return { item, input: spec };
          }
        }
        return null;
      }

      if (typeof spec === "number") {
        const item = items[spec];
        return item ? { item, input: null } : null;
      }

      if (typeof spec === "string") {
        for (const item of items) {
          if (item.id === spec) {
            return { item, input: null };
          }
        }
        for (const item of items) {
          for (const input of getInputs(item)) {
            if (input.name === spec || input.id === spec) {
              return { item, input };
            }
          }
        }
        for (const item of items) {
          if (getChoices(item).some((c) => c.name === spec)) {
            return { item, input: null };
          }
        }
      }

      return null;
    };

    /**
     * @param {HTMLElement} item
     * @param {KeyboardEvent} event
     * @returns {HTMLInputElement | null}
     */
    const findChoiceInput = (item, event) => {
      for (const choice of /** @type {NodeListOf<HTMLElement>} */ (item.querySelectorAll(CHOICE))) {
        const shortcut = choice.dataset.shortcut?.trim();
        if (!shortcut || !isValidShortcut(shortcut)) {
          continue;
        }
        if (!matchesShortcut(event, shortcut)) {
          continue;
        }

        // First matching choice claims the key even when disabled.
        const input = /** @type {HTMLInputElement | null} */ (choice.querySelector(CHOICE_INPUT));
        return input && !input.disabled ? input : null;
      }

      return null;
    };

    /**
     * Bridges ArrowUp, ArrowDown, Home and End across radios, checkboxes and empty free-text
     * inputs within a question.
     * @param {HTMLElement} item
     * @param {Element} target
     * @param {string} key
     * @returns {boolean}
     */
    const moveAnswerFocus = (item, target, key) => {
      const answers = getAnswers(item);
      if (answers.length === 0) {
        return false;
      }

      const index = answers.indexOf(/** @type {HTMLInputElement} */ (target));

      // Non-empty text inputs keep arrow, Home and End keys for caret navigation.
      if (isEditable(target) && !isEmptyTextAnswer(answers[index])) {
        return false;
      }

      if (index < 0 && target !== item) {
        return false;
      }

      const isHomeOrEnd = key === "Home" || key === "End";
      const forward = key === "ArrowDown" || key === "End";
      const next = isHomeOrEnd
        ? answers[key === "Home" ? 0 : answers.length - 1]
        : index < 0
          ? (answers.find(isAnswered) ?? answers[forward ? 0 : answers.length - 1])
          : answers[(index + (forward ? 1 : -1) + answers.length) % answers.length];

      // Let the browser's native radio arrow navigation handle radio-to-radio steps.
      if (!isHomeOrEnd && (next === target || (index >= 0 && isRadio(target) && isRadio(next)))) {
        return false;
      }

      if (next === target) {
        return isHomeOrEnd;
      }

      next.focus();

      if (isRadio(next)) {
        pendingReason = "keyboard";
        try {
          next.click();
        } finally {
          pendingReason = null;
        }
      }

      return true;
    };

    /** @param {Event} event */
    const onChange = (event) => {
      if (applyingProgrammatic) return;
      const choice = event.target;
      if (
        !(choice instanceof HTMLInputElement) ||
        choice.dataset.slot !== "questionnaire-choice-input"
      ) {
        return;
      }

      const item = /** @type {HTMLElement | null} */ (choice.closest(ITEM));
      if (!item || !mountedEl || item.closest("ui-sa-questionnaire") !== mountedEl) {
        return;
      }

      const reason = pendingReason ?? "item-press";
      const next = readValue();
      if (valuesEqual(store.get().value, next)) {
        syncItem(item);
        captureItemCommitted(item);
        return;
      }

      const ok = change("value", next, { reason, event });
      if (!ok) {
        restoreItemCommitted(item);
        syncItem(item);
        return;
      }

      syncItem(item);
      captureItemCommitted(item);
    };

    /** @param {Event} event */
    const handleTextUpdate = (event) => {
      if (applyingProgrammatic || (event instanceof InputEvent && isComposing(event))) return;
      const input = event.target;
      if (!(input instanceof HTMLInputElement) || !input.matches(INPUT)) {
        return;
      }

      const item = /** @type {HTMLElement | null} */ (input.closest(ITEM));
      if (!item || !mountedEl || item.closest("ui-sa-questionnaire") !== mountedEl) {
        return;
      }

      const replaces = input.matches(REPLACING_INPUT);
      const hasText = input.value.trim().length > 0;
      const next = readValue({
        overrideInput: input,
        overrideItem: item,
        choicesCleared: replaces && hasText,
      });

      if (valuesEqual(store.get().value, next)) {
        syncItem(item);
        committedText.set(input, input.value);
        return;
      }

      const ok = change("value", next, { reason: "input", event });
      if (!ok) {
        restoreItemCommitted(item);
        syncItem(item);
        return;
      }

      if (replaces && hasText) {
        for (const choice of getChoices(item)) {
          choice.checked = false;
        }
      }

      syncItem(item);
      captureItemCommitted(item);
    };

    /** @param {KeyboardEvent} event */
    const onKeyDown = (event) => {
      if (event.defaultPrevented || isComposing(event)) {
        return;
      }

      if (!(event.target instanceof Element)) {
        return;
      }

      const item = resolveEventItem(event.target);
      if (!item) {
        return;
      }

      if (
        (event.key === "ArrowDown" ||
          event.key === "ArrowUp" ||
          event.key === "Home" ||
          event.key === "End") &&
        !event.altKey &&
        !event.ctrlKey &&
        !event.metaKey &&
        !event.shiftKey
      ) {
        if (moveAnswerFocus(item, event.target, event.key)) {
          event.preventDefault();
        }
        return;
      }

      if (isEditable(event.target) || event.key === " ") {
        return;
      }

      const input = findChoiceInput(item, event);
      if (!input) {
        return;
      }

      event.preventDefault();
      if (event.repeat) {
        return;
      }

      input.focus();
      pendingReason = "shortcut";
      try {
        input.click();
      } finally {
        pendingReason = null;
      }
    };

    /** @param {Event} event */
    const onFormReset = (event) => {
      queueMicrotask(() => {
        if (!mountedEl || !mountedEl.isConnected) return;
        const items = getItems();
        for (const item of items) {
          syncItem(item);
        }
        const next = readValue();
        if (valuesEqual(store.get().value, next)) {
          captureAllCommitted();
          return;
        }
        const ok = change("value", next, { reason: "reset", event });
        if (!ok) {
          for (const item of items) {
            restoreItemCommitted(item);
            syncItem(item);
          }
          return;
        }
        captureAllCommitted();
      });
    };

    const unmount = () => {
      if (mountedEl) {
        mountedEl.removeEventListener("change", onChange);
        mountedEl.removeEventListener("input", handleTextUpdate);
        mountedEl.removeEventListener("compositionend", handleTextUpdate);
        mountedEl.removeEventListener("keydown", onKeyDown);
      }
      if (observedForm) {
        observedForm.removeEventListener("reset", onFormReset);
        observedForm = null;
      }
      document.removeEventListener("DOMContentLoaded", syncItems);
      mountedEl = null;
    };

    context.onDestroy(unmount);

    /** @param {HTMLElement | undefined} [target] */
    const ensureMounted = (target) => {
      const el = target ?? context.options().host;
      if (!el || !el.isConnected) return;
      if (mountedEl === el) return;
      if (mountedEl) unmount();

      mountedEl = el;
      el.addEventListener("change", onChange);
      el.addEventListener("input", handleTextUpdate);
      el.addEventListener("compositionend", handleTextUpdate);
      el.addEventListener("keydown", onKeyDown);

      observedForm = el.closest("form");
      if (observedForm) {
        observedForm.addEventListener("reset", onFormReset);
      }

      if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", syncItems, { once: true });
      } else {
        syncItems();
      }
    };

    /** @param {HTMLElement} el */
    const mount = (el) => {
      ensureMounted(el);
      return unmount;
    };

    /**
     * @param {QuestionnaireItemTarget} [target]
     * @returns {QuestionnaireValue | string | string[] | null}
     */
    const getValue = (target) => {
      ensureMounted();
      if (!mountedEl) return target === undefined ? {} : null;

      if (target === undefined) {
        return readValue();
      }

      const resolved = resolveTarget(target);
      if (!resolved) return null;

      const items = getItems();
      const idx = items.indexOf(resolved.item);
      const record = readValue();
      const key = itemKeyOf(resolved.item, idx);

      if (resolved.input) {
        const inputs = getInputs(resolved.item);
        const inputKey = inputKeyOf(
          resolved.input,
          key,
          inputs.indexOf(resolved.input),
          inputs.length,
        );
        return record[inputKey] ?? null;
      }

      if (getChoices(resolved.item).length > 0) {
        return record[key] ?? null;
      }

      const inputs = getInputs(resolved.item);
      if (inputs.length > 0) {
        const inputKey = inputKeyOf(inputs[0], key, 0, inputs.length);
        return record[inputKey] ?? null;
      }

      return null;
    };

    /**
     * @param {string | readonly string[]} value
     * @param {QuestionnaireItemTarget} [target]
     * @param {QuestionnaireChangeOptions} [opts]
     * @returns {boolean}
     */
    const select = (value, target, opts) => {
      ensureMounted();
      if (!mountedEl) return false;

      const items = getItems();
      /** @type {{ item: HTMLElement; input: HTMLInputElement | null } | null} */
      let resolved = null;

      if (target !== undefined) {
        resolved = resolveTarget(target);
      } else if (items.length === 1) {
        resolved = { item: items[0], input: null };
      } else {
        const wanted = Array.isArray(value) ? value : [value];
        const match = items.find((item) =>
          getChoices(item).some((c) => !c.disabled && wanted.includes(c.value)),
        );
        if (match) {
          resolved = { item: match, input: null };
        }
      }

      if (!resolved) return false;

      const { item, input: targetInput } = resolved;

      if (targetInput) {
        if (targetInput.disabled) return false;
        const text = Array.isArray(value) ? (value[0] ?? "") : String(value ?? "");
        const prevText = targetInput.value;
        const prevChoices = getChoices(item).map((c) => ({ c, checked: c.checked }));

        targetInput.value = text;
        const replaces = targetInput.matches(REPLACING_INPUT);
        const hasText = text.trim().length > 0;
        const next = readValue({
          overrideInput: targetInput,
          overrideItem: item,
          choicesCleared: replaces && hasText,
        });

        // Restore before calling change() so listeners see the current DOM if they inspect it.
        targetInput.value = prevText;
        if (valuesEqual(store.get().value, next)) {
          return false;
        }

        const ok = change("value", next, {
          reason: opts?.reason ?? "imperative",
          event: opts?.event,
        });
        if (!ok) return false;

        targetInput.value = text;
        if (replaces && hasText) {
          for (const { c } of prevChoices) {
            c.checked = false;
          }
        }
        syncItem(item);
        captureItemCommitted(item);
        applyingProgrammatic = true;
        try {
          targetInput.dispatchEvent(new Event("input", { bubbles: true }));
          targetInput.dispatchEvent(new Event("change", { bubbles: true }));
        } finally {
          applyingProgrammatic = false;
        }
        return true;
      }

      const choices = getChoices(item);
      const multiple = isMultiple(item);
      /** @type {HTMLInputElement[]} */
      const changedInputs = [];
      const prevChecked = new Map(choices.map((c) => [c, c.checked]));

      if (multiple) {
        if (Array.isArray(value)) {
          const wanted = new Set(value);
          for (const c of choices) {
            if (c.disabled) continue;
            const nextChecked = wanted.has(c.value);
            if (c.checked !== nextChecked) {
              c.checked = nextChecked;
              changedInputs.push(c);
            }
          }
        } else {
          const match = choices.find((c) => !c.disabled && c.value === value);
          if (!match) return false;
          if (!match.checked) {
            match.checked = true;
            changedInputs.push(match);
          }
        }
      } else {
        const wanted = Array.isArray(value) ? value[0] : value;
        const match = choices.find((c) => !c.disabled && c.value === wanted);
        if (!match) return false;
        if (!match.checked) {
          for (const c of choices) {
            c.checked = c === match;
          }
          changedInputs.push(match);
        }
      }

      const next = readValue();
      for (const [c, wasChecked] of prevChecked) {
        c.checked = wasChecked;
      }

      if (changedInputs.length === 0 || valuesEqual(store.get().value, next)) {
        return false;
      }

      const ok = change("value", next, {
        reason: opts?.reason ?? "imperative",
        event: opts?.event,
      });
      if (!ok) return false;

      if (multiple) {
        if (Array.isArray(value)) {
          const wanted = new Set(value);
          for (const c of choices) {
            if (!c.disabled) c.checked = wanted.has(c.value);
          }
        } else {
          for (const c of changedInputs) {
            c.checked = true;
          }
        }
      } else {
        const match = changedInputs[0];
        for (const c of choices) {
          c.checked = c === match;
        }
      }

      syncItem(item);
      captureItemCommitted(item);
      applyingProgrammatic = true;
      try {
        for (const c of changedInputs) {
          c.dispatchEvent(new Event("change", { bubbles: true }));
        }
      } finally {
        applyingProgrammatic = false;
      }
      return true;
    };

    /**
     * @param {QuestionnaireItemTarget} [target]
     * @param {QuestionnaireChangeOptions} [opts]
     * @returns {boolean}
     */
    const clear = (target, opts) => {
      ensureMounted();
      if (!mountedEl) return false;

      /** @type {{ item: HTMLElement; input: HTMLInputElement | null }[]} */
      let targets;
      if (target !== undefined) {
        const resolved = resolveTarget(target);
        if (!resolved) return false;
        targets = [resolved];
      } else {
        targets = getItems().map((item) => ({ item, input: null }));
      }

      /** @type {Map<HTMLInputElement, boolean>} */
      const prevChoices = new Map();
      /** @type {Map<HTMLInputElement, string>} */
      const prevInputs = new Map();
      /** @type {HTMLInputElement[]} */
      const changedChoices = [];
      /** @type {HTMLInputElement[]} */
      const changedInputs = [];

      for (const { item, input } of targets) {
        if (input) {
          if (!input.disabled && input.value.length > 0) {
            prevInputs.set(input, input.value);
            input.value = "";
            changedInputs.push(input);
          }
          continue;
        }
        for (const c of getChoices(item)) {
          if (!c.disabled && c.checked) {
            prevChoices.set(c, true);
            c.checked = false;
            changedChoices.push(c);
          }
        }
        for (const inp of getInputs(item)) {
          if (!inp.disabled && inp.value.length > 0) {
            prevInputs.set(inp, inp.value);
            inp.value = "";
            changedInputs.push(inp);
          }
        }
      }

      const next = readValue();
      for (const [c, wasChecked] of prevChoices) {
        c.checked = wasChecked;
      }
      for (const [inp, wasText] of prevInputs) {
        inp.value = wasText;
      }

      if (
        (changedChoices.length === 0 && changedInputs.length === 0) ||
        valuesEqual(store.get().value, next)
      ) {
        return false;
      }

      const ok = change("value", next, {
        reason: opts?.reason ?? "clear",
        event: opts?.event,
      });
      if (!ok) return false;

      for (const c of changedChoices) {
        c.checked = false;
      }
      for (const inp of changedInputs) {
        inp.value = "";
      }
      for (const { item } of targets) {
        syncItem(item);
        captureItemCommitted(item);
      }

      applyingProgrammatic = true;
      try {
        for (const c of changedChoices) {
          c.dispatchEvent(new Event("change", { bubbles: true }));
        }
        for (const inp of changedInputs) {
          inp.dispatchEvent(new Event("input", { bubbles: true }));
          inp.dispatchEvent(new Event("change", { bubbles: true }));
        }
      } finally {
        applyingProgrammatic = false;
      }
      return true;
    };

    /** @param {QuestionnaireItemTarget} [target] */
    const focus = (target) => {
      ensureMounted();
      if (!mountedEl) return;

      const resolved =
        target !== undefined
          ? resolveTarget(target)
          : getItems()[0]
            ? { item: getItems()[0], input: null }
            : null;
      if (!resolved) return;

      if (resolved.input && !resolved.input.disabled) {
        resolved.input.focus();
        return;
      }

      const answers = getAnswers(resolved.item);
      const preferred = answers.find(isAnswered) ?? answers[0] ?? resolved.item;
      preferred.focus();
    };

    const getAgentItems = () => {
      ensureMounted();
      const items = getItems();
      const multiItem = items.length > 1;
      /** @type {{ value: string; label: string }[]} */
      const result = [];

      for (const item of items) {
        const title = item.querySelector(TITLE)?.textContent?.trim();
        for (const choice of /** @type {NodeListOf<HTMLElement>} */ (
          item.querySelectorAll(CHOICE)
        )) {
          const input = /** @type {HTMLInputElement | null} */ (choice.querySelector(CHOICE_INPUT));
          if (!input || input.disabled || !input.value) continue;
          const labelEl = choice.querySelector('[data-slot="questionnaire-choice-label"]');
          const text = labelEl?.textContent?.trim().replace(/\s+/g, " ") || input.value;
          result.push({
            value: input.value,
            label: multiItem && title ? `${title}: ${text}` : text,
          });
        }
      }

      return result;
    };

    return {
      getValue,
      select,
      clear,
      focus,
      internal: {
        mount,
        getAgentItems,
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
    actions: ["select", "clear", "focus"],
    items: (api) => api.internal.getAgentItems(),
  },
});

export const questionnaireParts = createParts(questionnaire, {
  root: {
    tag: "ui-sa-questionnaire",
    display: "block",
    kinds: { host: null },
    options: (el) => ({ host: el }),
    api: ["getValue", "select", "clear", "focus"],
  },
});

if (questionnaireParts.Root) {
  Object.defineProperty(questionnaireParts.Root.prototype, "value", {
    get() {
      return this.api?.getValue() ?? {};
    },
    configurable: true,
  });
}

/**
 * @param {HTMLInputElement} answer
 * @returns {boolean}
 */
function isAnswered(answer) {
  if (answer.type === "checkbox" || answer.type === "radio") {
    return answer.checked;
  }

  return answer.value.trim().length > 0;
}

/**
 * @param {Element} target
 * @returns {boolean}
 */
function isEditable(target) {
  if (target instanceof HTMLTextAreaElement || target instanceof HTMLSelectElement) {
    return true;
  }

  if (target instanceof HTMLInputElement) {
    return !["button", "checkbox", "radio", "reset", "submit"].includes(target.type);
  }

  return target instanceof HTMLElement && target.isContentEditable;
}

/**
 * @param {HTMLInputElement | undefined} answer
 * @returns {boolean}
 */
function isEmptyTextAnswer(answer) {
  return (
    answer !== undefined && TEXTUAL_TYPES.includes(answer.type) && answer.value.trim().length === 0
  );
}

/**
 * @param {HTMLElement} element
 * @param {string} name
 * @param {string | null} value
 */
function setAttribute(element, name, value) {
  if (value === null) {
    element.removeAttribute(name);
  } else {
    element.setAttribute(name, value);
  }
}

/**
 * @param {Element | undefined} answer
 * @returns {boolean}
 */
function isRadio(answer) {
  return answer instanceof HTMLInputElement && answer.type === "radio";
}

/**
 * @param {string} shortcut
 * @returns {boolean}
 */
function isValidShortcut(shortcut) {
  return shortcut.split("+").every((part) => part.trim().length > 0);
}

/**
 * @param {QuestionnaireValue} a
 * @param {QuestionnaireValue} b
 * @returns {boolean}
 */
function valuesEqual(a, b) {
  const keysA = Object.keys(a);
  const keysB = Object.keys(b);
  if (keysA.length !== keysB.length) return false;
  for (const key of keysA) {
    if (!(key in b)) return false;
    const va = a[key];
    const vb = b[key];
    if (Array.isArray(va) && Array.isArray(vb)) {
      if (va.length !== vb.length) return false;
      for (let i = 0; i < va.length; i++) {
        if (va[i] !== vb[i]) return false;
      }
    } else if (va !== vb) {
      return false;
    }
  }
  return true;
}
