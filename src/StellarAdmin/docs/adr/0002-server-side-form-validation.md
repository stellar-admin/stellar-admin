# Validate Admin Panel forms on the server only

The **Admin Panel** renders forms on the server and submits overlays and **Widgets** with htmx, so ASP.NET Core `ModelState` already validates every submission and renders errors inline beneath each **Field**. We decided to validate all **Admin Panel** forms exclusively on the server—disabling native HTML5 constraint validation with `novalidate` on form pages, create **Remote Sheets**, and **Widget** forms—so every **Editor** validates at the same time, with the same inline error styling and the same DataAnnotations wording, rather than mixing browser validation popovers on some controls with server-rendered inline errors on others.

## Considered Options

- **ASP.NET Core `data-val-*` client-side validation (no jQuery)**: Emit `data-val-*` attributes across every custom **Component** and bundle a lightweight vanilla-JS validator to mirror DataAnnotations rules inline before submit. Gives instant feedback with matching server wording, but adds a second validation implementation to maintain across native inputs, form-associated `@ui-sdk/web` elements, htmx **Remote Sheets**, and custom **Editors**.
- **Native HTML5 constraint validation with inline `invalid` handling (`@ui-sdk/web/field` or a form-level interceptor)**: Emit HTML5 attributes such as `required`, `minlength`, `pattern`, `min`, and `max` from model metadata across all controls and suppress browser popovers to render messages inline. Aligns with `@ui-sdk/web` primitives, but diverges from ASP.NET Core semantics (for example, non-nullable `bool`, whitespace-only `[Required]`, and `[Compare]`), requires mapping browser messages back to DataAnnotations text, and adds a larger `<ui-field>` migration across `StellarAdmin.UI`.

## Consequences

- **Admin Panel** forms that submit user input (`_FormPage.cshtml`, `_CreateSheet.cshtml`, and `<sa-widget-form>`) carry `novalidate` so browser validation popovers never intercept submission, even when an **Editor** emits HTML5 input types or bounds such as `type="email"`, `min`, `max`, or `step`.
- Form-associated `StellarAdmin.UI` **Components** (such as `<sa-select>` and `<sa-segmented-control>`) do not infer HTML5 `required` from `ModelMetadata.IsRequired`. The `required` attribute stays opt-in (default `false`), matching `<sa-input>`, `<sa-textarea>`, `<sa-native-select>`, and `<sa-input-otp>`, while standalone applications using `StellarAdmin.UI` can still opt into native constraint validation or `jquery-validate-unobtrusive` on their own forms.
- Any future form-associated `@ui-sdk/web` **Component** wrapped in `StellarAdmin.UI` must follow the same opt-in `required` rule.
- Validation checks that also run client-side for convenience (such as collection **Editor** constraints) must always have an authoritative server-side counterpart, since `novalidate` skips browser-triggered constraint checks on submit.
