# Theme variables

The 14 variables a theme file sets, how to turn a description into variable values, three complete themes as worked examples, and how to link the result to the theme builder. How to write, link and load a theme file is in the [skill's workflow](../SKILL.md#workflow).

The package also ships this list as `stellar-admin.theme-variables.json` (served at `/_content/StellarAdmin.UI/stellar-admin.theme-variables.json`), for the installed version. If a variable below is missing from the app's copy, the app's package predates it: don't use it.

## The variables

Every variable has a default on `:root`. Ranges are the useful ones; the theme builder's controls use the same.

### Colour

Colours accept any CSS colour. `oklch(lightness chroma hue)` is the easiest to reason about. The accent's fills and text are adjusted for contrast automatically, so any lightness works.

| Variable | Default | Range | Meaning |
| --- | --- | --- | --- |
| `--sa-accent` | `oklch(0.5 0.16 258)` | any colour | Brand colour: primary actions, focus, selection, bold highlights |
| `--sa-neutral-hue` | `255` | 0–360 | Hue the greys lean toward |
| `--sa-neutral-chroma` | `0.006` | 0–0.04 | How much the greys lean (0 is pure grey) |
| `--sa-surface-depth` | `0.8` | 0–1 | Separation between the page and cards (0 is one flat surface) |
| `--sa-line-strength` | `1` | 0.75–2 | Dividers and control borders (below 0.75 acts as 0.75) |
| `--sa-accent-tint` | `0.15` | 0–1 | How much the accent tints hover, selection and highlight washes |

### Shape and depth

| Variable | Default | Range | Meaning |
| --- | --- | --- | --- |
| `--sa-radius` | `6px` | 0–24px, or `9999px` | Control corners (`9999px` gives pill controls) |
| `--sa-pills` | `0` | 0 or 1 | Tags (badges, chips, the switch) are pills instead of following the radius |
| `--sa-elevation` | `0.7` | 0–3 | Shadow strength: 0 flat, 1 soft, 2 or more floating |
| `--sa-relief` | `1` | 0, 1, 2 | Control finish: 0 flat, 1 raised (subtle sheen, outlines and drop shadow), 2 tactile (also a bottom bevel, hover lift, 1px press nudge and recessed fields) |

### Space and type

| Variable | Default | Range | Meaning |
| --- | --- | --- | --- |
| `--sa-density` | `1` | 0.7–1.4 | Spacing and control sizes, not text: 0.75 dense to 1.25 roomy |
| `--sa-font-sans` | `"Inter", ui-sans-serif, system-ui, sans-serif` | a font stack | Body and control font |
| `--sa-font-heading` | `var(--sa-font-sans)` | a font stack | Titles |
| `--sa-font-mono` | `ui-monospace, "SFMono-Regular", Menlo, Consolas, monospace` | a font stack | Code |

End every font stack with native fallbacks. The theme builder offers Inter, Geist, IBM Plex Sans, Figtree, Source Sans 3, Space Grotesk, Lexend and Archivo for the body. It offers Fraunces, Space Grotesk and Lexend for headings, and JetBrains Mono, IBM Plex Mono and Geist Mono for code. Any family the app loads works.

## Dark mode and overrides

A theme needs nothing extra for dark mode: the formulas re-derive every colour automatically inside `.dark`. When dark mode should shift its palette (for example, warm paper turning to cool slate), override the relevant Tier 0 variables in a `.dark` rule inside `@layer sa.theme`:

```css
@layer sa.theme {
  :root {
    --sa-neutral-hue: 80;
    --sa-neutral-chroma: 0.012;
  }

  .dark {
    --sa-neutral-hue: 262;
    --sa-neutral-chroma: 0.022;
  }
}
```

For targeted adjustments beyond the 14 theme variables, override a Tier 1 foundation token (such as `--sa-color-danger`, `--sa-radius-container`, `--sa-border-width`, or `--sa-weight-heading`) inside `@layer sa.theme`, or write a short component rule in `@layer sa.overrides` (for example, uppercase table column heads or tinted card footers).

## From a description to variables

Start from the default (or the closest worked example below) and move only the variables the description asks for. Words in a description usually map like this:

| Description | Variables |
| --- | --- |
| Dense, compact, data-heavy, power users | `--sa-density` 0.78–0.9; `--sa-radius` 2–4px; `--sa-elevation` 0.3–0.5 |
| Roomy, airy, relaxed, consumer | `--sa-density` 1.1–1.2; `--sa-radius` 8–10px |
| Soft, friendly, playful, rounded | `--sa-radius: 9999px`; `--sa-pills: 1`; `--sa-relief: 0`; `--sa-elevation` 1.5–2; `--sa-accent-tint` 0.5–0.7; `--sa-line-strength` 0.75 |
| Sharp, technical, engineered, serious | `--sa-radius` 0–3px; `--sa-relief: 0`; `--sa-line-strength` 1.2–1.5; `--sa-density` 0.78–0.9 |
| Flat, minimal, quiet | `--sa-elevation` 0–0.3; `--sa-relief: 0`; `--sa-surface-depth` 0.3–0.5; `--sa-accent-tint` 0.05–0.1 |
| Tactile, physical, raised | `--sa-relief: 2` (or `1` for a lighter touch); `--sa-elevation` 1 |
| Floating, layered | `--sa-elevation` 1.5–2.5; `--sa-surface-depth` 0.9–1 |
| Editorial, literary, classic | `--sa-font-heading: "Fraunces", Georgia, serif`; warm neutrals (`--sa-neutral-hue` 60–90) |
| Warm | `--sa-neutral-hue` 60–90 with `--sa-neutral-chroma` 0.01–0.02 |
| Cool | `--sa-neutral-hue` 220–260 with `--sa-neutral-chroma` 0.01–0.02 |
| Pure grey, neutral | `--sa-neutral-chroma: 0` |
| Muted, calm accent | accent chroma 0.08–0.12; `--sa-accent-tint` 0.05–0.1 |
| Bold, vibrant | accent chroma 0.18–0.22; `--sa-accent-tint` 0.3–0.5 |

Colour names as oklch hues: red 27, orange 48, amber 70, yellow 95, green 150, teal 185, cyan 210, blue 258, indigo 270, violet 295, pink 350. Lightness 0.45–0.65 and chroma 0.12–0.2 give a typical accent. A brand colour can be given as hex instead.

## Worked examples

Three complete themes, also offered as starting points in the theme builder.

**Ledger** — warm paper that turns indigo in dark mode, an indigo accent, roomier controls and tactile buttons. Font: Lexend.

```css
@layer sa.theme {
  :root {
    --sa-accent: oklch(0.48 0.18 262);
    --sa-neutral-hue: 80;
    --sa-neutral-chroma: 0.012;
    --sa-surface-depth: 0.6;
    --sa-accent-tint: 0;
    --sa-radius: 6px;
    --sa-pills: 0;
    --sa-elevation: 1;
    --sa-relief: 2;
    --sa-density: 1.125;
    --sa-font-sans: "Lexend", system-ui, sans-serif;
  }

  .dark {
    --sa-neutral-hue: 262;
    --sa-neutral-chroma: 0.022;
  }
}
```

**Ops** — dense, flat and sharp, with strong lines and a safety-orange accent. Font: IBM Plex Sans.

```css
@layer sa.theme {
  :root {
    --sa-accent: oklch(0.66 0.18 48);
    --sa-neutral-hue: 250;
    --sa-neutral-chroma: 0.015;
    --sa-surface-depth: 0.8;
    --sa-line-strength: 1.4;
    --sa-accent-tint: 0.2;
    --sa-radius: 3px;
    --sa-pills: 0;
    --sa-elevation: 0.5;
    --sa-relief: 0;
    --sa-density: 0.78;
    --sa-font-sans: "IBM Plex Sans", system-ui, sans-serif;
  }
}
```

**Soft** — pill controls, roomy spacing, floating surfaces and a violet accent. Font: Figtree.

```css
@layer sa.theme {
  :root {
    --sa-accent: oklch(0.56 0.2 295);
    --sa-neutral-hue: 295;
    --sa-neutral-chroma: 0.012;
    --sa-surface-depth: 0.9;
    --sa-line-strength: 0.75;
    --sa-accent-tint: 0.7;
    --sa-radius: 9999px;
    --sa-pills: 1;
    --sa-elevation: 1.8;
    --sa-relief: 0;
    --sa-density: 1.15;
    --sa-font-sans: "Figtree", system-ui, sans-serif;
  }
}
```

These set more variables than a theme needs. Some repeat a default to make the choice explicit. A theme of four or five variables is normal.

## Link the result to the theme builder

The theme builder reads a theme from its URL, so a link shows the theme on real components and lets the user tune it. Build the link from the variables the theme sets:

`https://www.stellaradmin.com/theme-builder#v1:` followed by `name=value` pairs joined with `&`, where each name drops its `--sa-` prefix and each value is URL-encoded (`encodeURIComponent`: spaces become `%20`, commas `%2C`, quotes `%22`).

For a warm, editorial, dense theme with a green accent:

```css
/* StellarAdmin theme: warm, editorial, dense, green accent. Link it after stellar-admin.css.
   Builder: https://www.stellaradmin.com/theme-builder#v1:accent=oklch(0.52%200.13%20150)&neutral-hue=80&neutral-chroma=0.014&radius=4px&density=0.85&font-heading=%22Fraunces%22%2C%20Georgia%2C%20serif */
@layer sa.theme {
  :root {
    --sa-accent: oklch(0.52 0.13 150);
    --sa-neutral-hue: 80;
    --sa-neutral-chroma: 0.014;
    --sa-radius: 4px;
    --sa-density: 0.85;
    --sa-font-heading: "Fraunces", Georgia, serif;
  }
}
```

That theme needs Fraunces loaded in the layout:

```html
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Fraunces:wght@400..700&amp;display=swap"/>
```
