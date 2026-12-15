const TOKEN_SELECTOR = 'input[name="__RequestVerificationToken"]';

/**
 * Finds the nearest ASP.NET Core antiforgery token from a form or ancestor element.
 *
 * @param {HTMLFormElement | null | undefined} form
 * @param {Element | null | undefined} root
 * @returns {string | undefined}
 */
export function antiforgeryToken(form, root) {
  if (form) {
    return /** @type {HTMLInputElement | null} */ (form.querySelector(TOKEN_SELECTOR))?.value;
  }

  for (let element = root?.parentElement; element; element = element.parentElement) {
    const token = /** @type {HTMLInputElement | null} */ (element.querySelector(TOKEN_SELECTOR));
    if (token) return token.value;
  }

  return undefined;
}
