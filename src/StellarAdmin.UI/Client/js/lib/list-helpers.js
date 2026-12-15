export const SLIDE = { duration: 150, easing: "cubic-bezier(0.2, 0, 0, 1)" };
export const SCROLL_EDGE = 48;
export const SCROLL_SPEED = 12;

/** @returns {boolean} */
export const prefersReducedMotion = () =>
  typeof window !== "undefined" &&
  typeof window.matchMedia === "function" &&
  window.matchMedia("(prefers-reduced-motion: reduce)").matches;

/**
 * @param {string | null} raw
 * @returns {Record<string, string> | undefined}
 */
export function parseTexts(raw) {
  if (!raw) return undefined;
  try {
    const parsed = JSON.parse(raw);
    return parsed && typeof parsed === "object" ? parsed : undefined;
  } catch {
    return undefined;
  }
}
