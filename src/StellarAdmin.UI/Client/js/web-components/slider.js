/**
 * What StellarAdmin's slider adds to ui-sdk's ui-slider: values formatted with `data-value-format`
 * and the server's `locale` (for the thumbs' announcements and the outputs), the
 * `<output data-slot="slider-value">` elements that show a slider's value (those without `for` in
 * its field, and those whose `for` names its id), and each mark's in-range `data-state`.
 */

/** @typedef {HTMLElement & { format?: (value: number) => string, value: number | number[] }} UiSlider */

/** @param {number} value */
function countDecimals(value) {
  const [mantissa, exponent] = String(value).split("e");
  const fraction = mantissa.split(".")[1]?.length ?? 0;
  return Math.max(0, fraction - Number(exponent ?? 0));
}

/** @param {UiSlider} slider */
function formatter(slider) {
  const decimals = Math.max(
    countDecimals(Number(slider.getAttribute("min") ?? 0)),
    countDecimals(Number(slider.getAttribute("step") ?? 1)),
  );
  const options = { maximumFractionDigits: decimals };
  let numberFormat;
  try {
    numberFormat = new Intl.NumberFormat(slider.getAttribute("locale") ?? "en-US", options);
  } catch {
    numberFormat = new Intl.NumberFormat("en-US", options);
  }
  const template = slider.getAttribute("data-value-format");
  return (/** @type {number} */ value) => {
    const number = numberFormat.format(value);
    return template === null ? number : template.replace("{0}", number);
  };
}

/** @param {UiSlider} slider */
function outputs(slider) {
  /** @type {Set<HTMLOutputElement>} */
  const found = new Set();
  slider
    .closest('[data-slot="field"]')
    ?.querySelectorAll('output[data-slot="slider-value"]:not([for])')
    .forEach((output) => found.add(/** @type {HTMLOutputElement} */ (output)));
  if (slider.id) {
    const root = /** @type {Document | ShadowRoot} */ (slider.getRootNode());
    root
      .querySelectorAll(`output[data-slot="slider-value"][for="${CSS.escape(slider.id)}"]`)
      .forEach((output) => found.add(/** @type {HTMLOutputElement} */ (output)));
  }
  return Array.from(found);
}

/**
 * @param {UiSlider} slider
 * @param {(value: number) => string} format
 * @param {number | number[]} value
 */
function render(slider, format, value) {
  const values = Array.isArray(value) ? value : [value];
  for (const output of outputs(slider)) {
    const index = output.dataset.index;
    if (index !== undefined) {
      const indexed = values[Number(index)];
      output.textContent = indexed === undefined ? "" : format(indexed);
    } else {
      const texts = values.map(format);
      output.textContent = texts.length === 2 ? `${texts[0]} – ${texts[1]}` : texts.join(", ");
    }
  }
  const low = values.length > 1 ? Math.min(...values) : -Infinity;
  const high = Math.max(...values);
  for (const mark of slider.querySelectorAll('[data-slot="slider-mark"]')) {
    const markValue = Number(/** @type {HTMLElement} */ (mark).dataset.value);
    /** @type {HTMLElement} */ (mark).dataset.state =
      markValue >= low && markValue <= high ? "in-range" : "out-of-range";
  }
}

/** @type {WeakSet<Element>} */
const enhanced = new WeakSet();

/** @param {UiSlider} slider */
function enhance(slider) {
  if (enhanced.has(slider)) return;
  enhanced.add(slider);
  const format = formatter(slider);
  slider.format = format;
  // valuechange fires before the change, with the new value
  slider.addEventListener("valuechange", (event) =>
    render(
      slider,
      format,
      /** @type {CustomEvent<{ value: number | number[] }>} */ (event).detail.value,
    ),
  );
  render(slider, format, slider.value);
}

/** @param {ParentNode} root */
function enhanceAll(root) {
  for (const slider of root.querySelectorAll("ui-slider.sa-slider"))
    enhance(/** @type {UiSlider} */ (slider));
}

customElements.whenDefined("ui-slider").then(() => {
  enhanceAll(document);
  // Sliders that htmx or a script add later
  new MutationObserver((records) => {
    for (const record of records) {
      for (const node of record.addedNodes) {
        if (!(node instanceof Element)) continue;
        if (node.matches("ui-slider.sa-slider")) enhance(/** @type {UiSlider} */ (node));
        enhanceAll(node);
      }
    }
  }).observe(document.documentElement, { childList: true, subtree: true });
});
