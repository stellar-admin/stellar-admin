# Theme tokens

The public theming vocabulary of `stellar-admin.css`. `src/StellarAdmin.UI/Client/css/tokens.css` implements it. Names here are public API once released. A name not listed here, and anything starting `--_`, is internal. The 14 theme variables are also listed for tools in `Client/css/theme-variables.json` (shipped as `stellar-admin.theme-variables.json`), which the CSS build checks against `tokens.css`.

## Tiers

| Tier | What | Who sets it |
| --- | --- | --- |
| 0 | Theme variables: 14 generative design decisions (`--sa-accent`, `--sa-radius`, `--sa-density`, …) | Themes, usually only these |
| 1 | Foundation tokens, derived from the theme variables or fixed (`--sa-color-*`, `--sa-radius-*`, `--sa-space-*`, `--sa-weight-*`, …) | Themes, occasionally, to override one derivation (such as `--sa-color-danger` or `--sa-radius-container`) |
| 2 | Theme overrides (raw rules in `@layer sa.overrides`) | Escape hatch for structural or component-specific adjustments |

Layer order: `ui-sdk, theme, base, sa.reset, sa.tokens, sa.components, components, sa.theme, sa.overrides, utilities`. Tailwind's layers are named so that an author's utilities stay above the components on a page that also loads Tailwind CSS; the first stylesheet that declares layers fixes the order, so a Tailwind build loaded before `stellar-admin.css` starts with the same statement. Themes go in `sa.theme`, and component overrides go in `sa.overrides`.

## Themes and the Tailwind adapter

The default theme needs no file. Any other theme is a theme file the host application owns, linked after `stellar-admin.css`. The [theme builder](https://www.stellaradmin.com/theme-builder) starts from a few seeds (Ledger, Ops, Soft) and downloads one. The library ships only the default theme. The theme fixtures in `util/theme-check/presets/` drive the theme checks and the samples' theme pickers.

`stellar-admin.tailwind.css` is an `@theme inline` file for an application's own Tailwind build: spacing, small text sizes, fonts, radius steps and the shadcn colour names (`--color-primary`, `--color-muted-foreground`, …) map onto the foundation tokens. Import it after `@import "tailwindcss"`, with the layer order declared first.

## Theme scopes

Formulas resolve on `:root`, `.dark`, `.light`, `[data-sa-density]` and `[data-sa-scope]`, so a theme variable set on any of these re-derives everything inside it.

- `.dark` on any element switches that subtree to dark mode, and `.light` switches it back. Each stops at the other (`@scope (.dark) to (.light)`), so they nest to any depth; the Tailwind adapter's `dark:` variant follows them three levels deep. A theme that shifts its palette in dark mode (such as warm paper turning to cool slate) overrides Tier 0 variables inside a `.dark` rule in `@layer sa.theme`.
- `data-sa-density="compact"` (0.8×) or `"comfortable"` (1.2×) scales the theme's density for a section.
- `data-sa-scope` marks an element that sets its own theme variables, such as a branded panel.

## Theme variables (tier 0)

### Colour

| Theme variable | Default | Meaning |
| --- | --- | --- |
| `--sa-accent` | `oklch(0.5 0.16 258)` | Brand colour: primary actions, focus, selection, bold highlights |
| `--sa-neutral-hue` | `255` | Hue the greys lean toward |
| `--sa-neutral-chroma` | `0.006` | How much the greys lean (0 is pure grey; about 0.04 at most) |
| `--sa-surface-depth` | `0.8` | 0–1: separation between the page and cards (0 is one flat surface) |
| `--sa-line-strength` | `1` | 0.75–2: dividers and control borders (lower values act as 0.75) |
| `--sa-accent-tint` | `0.15` | 0–1: how much the accent tints hover, selection and highlight washes |

### Shape and depth

| Theme variable | Default | Meaning |
| --- | --- | --- |
| `--sa-radius` | `6px` | Control corners; `9999px` for pill controls |
| `--sa-pills` | `0` | 0 or 1: tags (badges, chips, the switch) are pills, or follow `--sa-radius` |
| `--sa-elevation` | `0.7` | Shadow strength: 0 flat, 1 soft, 2 or more floating |
| `--sa-relief` | `1` | Control finish: 0 flat; 1 raised (subtle sheen, outlines on filled controls and drop shadow); 2 tactile (also a bottom bevel, hover lift, 1px press nudge and recessed fields) |

### Space and type

| Theme variable | Default | Meaning |
| --- | --- | --- |
| `--sa-density` | `1` | Spacing and control sizes: 0.75 dense to 1.25 roomy; not type |
| `--sa-font-sans` | `"Inter", ui-sans-serif, system-ui, sans-serif` | Body and control font |
| `--sa-font-heading` | `var(--sa-font-sans)` | Titles |
| `--sa-font-mono` | `ui-monospace, "SFMono-Regular", Menlo, Consolas, monospace` | Code |

### Fixed tokens

`--sa-weight-control` (`500`), `--sa-weight-heading` (`600`), `--sa-leading-body` (`1.5`), `--sa-border-width` (`1px`), `--sa-focus-ring-width` (`3px`), `--sa-radius-round` (`9999px`: avatars, dots), `--sa-control-icon` (`1rem`), `--sa-motion-fast` (`150ms`), `--sa-motion-ease`, `--sa-disabled-opacity` (`0.5`). Themes may override them at Tier 1; they are not Tier 0 theme variables.

## Foundation tokens (tier 1)

Colour, all `--sa-color-*`:

- Surfaces, back to front: `canvas` (page), `surface` (cards, popovers, table body), `surface-subtle` (footers, table foot, subtle bands), `surface-sunken` (tracks, chips, secondary fills, table heads), `surface-raised` (menus, dialogs, toasts), `field`, `field-disabled`.
- Ink: `ink`, `ink-muted`, `ink-placeholder`.
- Lines: `line` (dividers, container edges), `line-control`, `line-control-hover`.
- Accent: `accent` (as set; focus, washes), `accent-fill` (solid fills, contrast-adjusted), `on-accent` (text on the fill), `accent-hover`, `accent-text` (accent as text, 4.5:1).
- Danger: `danger` (overridable at Tier 1; drives the rest), `danger-fill`, `on-danger`, `danger-soft`, `danger-soft-hover`, `danger-text`.
- Status: `success`, `warning`, `info`.
- Washes: `hover`, `selected`, `highlight`, `on-highlight`; `tint`, a translucent ink fill that steps from whatever it sits on (tab and segmented tracks, keys, chips, skeletons, the progress track).
- Navigation region: `nav-surface` (50% mix of `surface-sunken` and `canvas`), `nav-ink`, `nav-highlight`, `on-nav-highlight`, `nav-accent`, `nav-line`.
- `scrim` (dialog backdrop).

Contrast guarantees: `on-accent` and `on-danger` are white or near-black by WCAG luminance, and `accent-fill` and `danger-fill` darken a mid-tone colour until white text passes 4.5:1. `accent-text` and `danger-text` pass 4.5:1 on surfaces in both modes.

Type: `--sa-text-2xs` (`0.6875rem`), `-xs` (`0.75rem`), `-sm` (`0.875rem`), `-base` (`1rem`), `--sa-text-body`, `--sa-text-control`, `--sa-leading-ui`, `--sa-weight-control`, `--sa-weight-heading`, `--sa-leading-body`.

Shape: `--sa-radius-control`, `-control-sm`, `-box` (boxes that can grow taller than a control: textareas, multi-line input groups, alerts, items, attachment media; the control radius capped at the container's, so pill controls don't turn them into ellipses), `-container`, `-overlay`, `-item` (rows in a menu, tabs, nav items; concentric with the overlay), `-inner` (things inside controls), `-tag`, `-round`. `--sa-border-width`.

Size and space (all multiples of `--sa-unit`, 0.25rem × density): `--sa-unit`, `--sa-control-h-xs`, `-h-sm`, `-h`, `-h-lg`, `--sa-control-px`, `--sa-control-gap`, `--sa-space-container`, `-container-sm`, `-cell-x`, `-cell-y`, `-overlay`, `-item-x`, `-item-y`, `-item-gap`, `-page` (the page container's padding, larger from the md breakpoint).

Focus and validation: `--sa-focus-border`, `--sa-focus-ring-color`, `--sa-focus-ring-width`, `--sa-focus-shadow` (buttons, tabs), `--sa-focus-shadow-field` (inputs), `--sa-invalid-ring-color`, `--sa-invalid-shadow`, `--sa-invalid-focus-shadow`. The shadows are complete `box-shadow` values.

Elevation: `--sa-shadow-control`, `-container`, `-raised` (selected tab), `-overlay` (menus, toasts), `-dialog`. Never `none`: they are composed into shadow lists.

## Components

Components have no tokens of their own. Their rules read the theme variables and foundation tokens directly (`var(--sa-color-surface)`, `var(--sa-radius-control)`, `calc(4 * var(--sa-unit))`), so a theme changes every component through the tiers above.

A theme that needs one component or structural detail to differ (such as uppercase table column headers, a tinted card footer, or soft destructive buttons) writes a short rule in `@layer sa.overrides`.

## Private variables

`--_*` variables are internal and may change in any release. Modifier classes (variants, sizes) and dark mode set them to pick a component's values. Scripts also publish measured values on components (`--_slider-thumb-measured`, `--sa-table-row-detail-width`, `-inset-start`, `-inset-end`); these are internal too.
