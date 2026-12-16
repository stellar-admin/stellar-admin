// Interactive toolbar controls for <sa-diff>:
// - Switches data-view between "split", "unified", and "inline".
// - Toggles data-show-unchanged between "true" and "false".
// Uses document-level event delegation so htmx / dynamically inserted diffs work immediately.

const wiredKey = "__saDiffWired";

if (!document[wiredKey]) {
  document[wiredKey] = true;

  document.addEventListener("click", (event) => {
    const target = event.target instanceof Element ? event.target : null;
    const button = target?.closest("[data-slot='diff-view-btn'][data-diff-view]");
    if (!(button instanceof HTMLButtonElement)) return;

    const diff = button.closest("[data-slot='diff']");
    if (!(diff instanceof HTMLElement)) return;

    const view = button.dataset.diffView;
    if (!view) return;

    diff.dataset.view = view;

    const switcher = button.closest("[data-slot='diff-switcher']");
    if (switcher) {
      for (const btn of switcher.querySelectorAll("[data-slot='diff-view-btn']")) {
        btn.setAttribute("aria-pressed", String(btn === button));
      }
    }
  });

  document.addEventListener("change", (event) => {
    const input = event.target;
    if (!(input instanceof HTMLInputElement)) return;
    if (input.dataset.slot !== "diff-unchanged-toggle") return;

    const diff = input.closest("[data-slot='diff']");
    if (!(diff instanceof HTMLElement)) return;

    diff.dataset.showUnchanged = String(input.checked);
  });
}
