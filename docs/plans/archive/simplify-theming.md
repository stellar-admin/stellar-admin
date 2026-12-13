# Simplify the theming system

Status: completed (merged into `master` as `3032418` in `stellar-admin` and `64fdc449` in `../website`).

## Goal

Reduce the Tier 0 theming vocabulary from **54 variables (7 groups)** to **14 generative, cross-cutting variables (3 groups)** while preserving real visual flexibility through the 3-tier architecture (Tier 0 theme variables, Tier 1 foundation tokens, Tier 2 `@layer sa.overrides`) and native `.dark` scoping.

## Target Tier 0 vocabulary (14 variables)

### Colour (6)

| Variable | Default | Meaning |
| --- | --- | --- |
| `--sa-accent` | `oklch(0.5 0.16 258)` | Brand colour: primary actions, focus, selection, active indicators |
| `--sa-neutral-hue` | `255` | Hue the greys lean toward |
| `--sa-neutral-chroma` | `0.006` | How much the greys lean (`0` pure grey to ~`0.04`) |
| `--sa-surface-depth` | `0.8` | Separation between page canvas and cards (`0` flat to `1` distinct) |
| `--sa-line-strength` | `1` | Strength of dividers and control borders (`0.75` to `2`) |
| `--sa-accent-tint` | `0.15` | How much the accent tints hover, selection and highlight washes (`0` to `1`) |

### Shape and depth (4)

| Variable | Default | Meaning |
| --- | --- | --- |
| `--sa-radius` | `6px` | Control corners (`9999px` for pill controls); derives box, container, overlay and concentric item radii |
| `--sa-pills` | `0` | `0` or `1`: tags (badges, chips, switch) are pills or follow `--sa-radius` |
| `--sa-elevation` | `0.7` | Shadow strength (`0` flat, `1` soft, `2+` floating) |
| `--sa-relief` | `1` | Control finish: `0` flat, `1` raised (subtle sheen + light shadow), `2` tactile (bevel, hover lift, press nudge, recessed fields) |

### Space and type (4)

| Variable | Default | Meaning |
| --- | --- | --- |
| `--sa-density` | `1` | Spacing and control heights (`0.75` dense to `1.25` roomy; not type) |
| `--sa-font-sans` | `"Inter", ui-sans-serif, system-ui, sans-serif` | Body and control font |
| `--sa-font-heading` | `var(--sa-font-sans)` | Heading font |
| `--sa-font-mono` | `ui-monospace, "SFMono-Regular", Menlo, Consolas, monospace` | Monospace font |

## Disposition of the 40 removed Tier 0 variables

- **Folded into `--sa-relief` (3)**: `--sa-sheen`, `--sa-outlines`, `--sa-press-offset`. Flat (`0`) is flat with no sheen or press nudge; Raised (`1`) adds subtle sheen and outlines; Tactile (`2`) adds the bottom bevel, hover lift, `1px` press nudge and recessed fields. This eliminates the 4-way nested `color-mix()` matrix in `button.css`.
- **Replaced by native `.dark` scoping (4)**: `--sa-accent-dark`, `--sa-danger-dark`, `--sa-neutral-hue-dark`, `--sa-neutral-chroma-dark`. Themes that shift palette in dark mode (such as Ledger's warm paper to indigo) write `.dark { --sa-neutral-hue: 262; --sa-neutral-chroma: 0.022; }` inside `@layer sa.theme`.
- **Already covered by Tier 1 foundation tokens (11)**: `--sa-danger`, `--sa-success`, `--sa-warning`, `--sa-info` (`--sa-color-*`); `--sa-on-accent` (`--sa-color-on-accent`); `--sa-nav-tint` (fixed formula derived from canvas/sunken; override `--sa-color-nav-surface`); `--sa-radius-outer` (`--sa-radius-container`); `--sa-stroke` (`--sa-border-width`); `--sa-focus-width` (`--sa-focus-ring-width`); `--sa-focus-offset` (`--sa-focus-shadow`); `--sa-focus-color` (`--sa-focus-ring-color`).
- **Fixed library defaults, customizable via Tier 1 or Tier 2 `@layer sa.overrides` (22)**:
  - Typography micro-knobs (5): `--sa-type-scale`, `--sa-weight-control`, `--sa-weight-heading`, `--sa-leading-body`, `--sa-kbd-font`.
  - Section label mini-system (5): `--sa-section-label-font`, `--sa-section-label-text`, `--sa-section-label-weight`, `--sa-section-label-transform`, `--sa-section-label-tracking`.
  - Structural switches (9): `--sa-footer-fill`, `--sa-footer-rule`, `--sa-dialog-footer-fill`, `--sa-dialog-footer-rule`, `--sa-column-head-label`, `--sa-column-head-fill`, `--sa-column-head-case`, `--sa-column-head-font`, `--sa-current-page-fill`.
  - Button switches (3): `--sa-solid-destructive`, `--sa-filled-secondary`, `--sa-link-decoration`.

## Locked decisions

1. **Default `--sa-relief`**: `1` (raised with subtle sheen and outlines).
2. **Danger colour**: Stays out of Tier 0 (14 variables total); `--sa-color-danger` and its derivatives live at Tier 1 alongside success, warning, and info.
3. **Sample presets (`Ledger`, `Ops`, `Soft`)**: Pure Tier 0 (+ `.dark` block for Ledger); Tier 2 `@layer sa.overrides` examples live in the docs instead.
4. **Theme Builder dark overrides**: `parseThemeCss()` is block-aware and preserves `.dark { ... }` blocks from presets in preview and exported CSS; the Theme Builder UI stays `:root`-only with 14 flat controls across 3 groups.

## Execution plan

### Phase 1 — Product CSS, tokens and manifest (`stellar-admin`)

1. **`src/StellarAdmin.UI/Client/css/tokens.css`**:
   - Trim the `:root` Tier 0 block to the 14 variables (keep fixed tokens and Tier 1 foundation tokens intact).
   - Remove `-dark` fallback indirections (`--sa-accent-dark`, `--sa-danger-dark`, `--sa-neutral-hue-dark`, `--sa-neutral-chroma-dark`) and confirm `.dark { --sa-neutral-hue: ...; }` overrides resolve cleanly inside `@scope (.dark) to (.light)`.
   - Replace `--sa-nav-tint` with a fixed `50%` mix between `--sa-color-surface-sunken` and `--sa-color-canvas` (overridable via Tier 1 `--sa-color-nav-surface`).
   - Keep `--sa-color-danger`, `--sa-color-success`, `--sa-color-warning`, `--sa-color-info` as Tier 1 foundation tokens with their light/dark derivations.
   - Keep `--sa-focus-ring-width` (`3px`), `--sa-focus-ring-color`, and `--sa-focus-shadow` as Tier 1 tokens without separate Tier 0 focus variables.
2. **Component stylesheets (`src/StellarAdmin.UI/Client/css/components/`)**:
   - Simplify all 15 component stylesheets that currently read removed Tier 0 switches: `alert-dialog.css`, `badge.css`, `button.css`, `card.css`, `chip.css`, `command.css`, `dialog.css`, `kbd.css`, `menu.css`, `pagination.css`, `select.css`, `sheet.css`, `sidebar.css`, `switch.css`, `table.css`.
   - In `button.css`, `badge.css`, `chip.css`, `kbd.css`, `switch.css`: drive sheen, outlines and press nudge cleanly from `--sa-relief` (0/1/2) instead of separate `--sa-sheen`, `--sa-outlines`, `--sa-press-offset`, `--sa-solid-destructive`, `--sa-filled-secondary`, `--sa-link-decoration`.
   - In `card.css`, `dialog.css`, `alert-dialog.css`, `sheet.css`: lock in clean default footer styling (subtle top rule, transparent background) without `--sa-footer-*` / `--sa-dialog-footer-*` switches.
   - In `table.css`, `sidebar.css`, `menu.css`, `command.css`, `select.css`: lock in clean default section-label and column-head styling (`var(--sa-text-xs)`, medium weight, sunken column head band) without the 9 `--sa-section-label-*` and `--sa-column-head-*` variables.
   - In `pagination.css` and `kbd.css`: remove `--sa-current-page-fill` and `--sa-kbd-font`.
3. **Manifest and CSS build (`theme-variables.json` & `build-css.mjs`)**:
   - Trim `src/StellarAdmin.UI/Client/css/theme-variables.json` to the 14 variables across 3 groups (`colour`, `shape`, `type`).
   - Remove `optional` / `follows` / `initial` / `essential` fields from the manifest (all 14 variables are core and required) and simplify `checkThemeVariables()` in `src/StellarAdmin.UI/Client/scripts/build-css.mjs` to match.
   - Run `npm run build` in `src/StellarAdmin.UI/Client` to regenerate `wwwroot/stellar-admin.css`, `wwwroot/stellar-admin.tailwind.css`, and `wwwroot/stellar-admin.theme-variables.json`.
   - Audit `tailwind-adapter.css` and `src/StellarAdmin/Client/css/client.css` for any references to removed variables.

### Phase 2 — Presets, theme checks and samples (`stellar-admin`)

1. **Theme fixtures (`util/theme-check/presets/`)**:
   - Rewrite `ledger.css`, `ops.css`, and `soft.css` to the 14-variable system (plus `.dark` block for Ledger and any approved Tier 2 overrides).
2. **Theme checks (`util/theme-check/`)**:
   - Update `random-theme.mjs` to generate only the 14 variables.
   - Verify `themes.mjs`, `contrast.mjs`, `page-check.mjs`, and `README.md` work with the updated presets and `.dark` blocks, and run the contrast/page check suite.
3. **Samples & fixtures**:
   - Verify `docs/DocsSamples/ThemeFixtures.cs`, `sandbox/AdminPlayground`, and `sandbox/ComponentPlayground` theme pickers load and render cleanly.

### Phase 3 — Product docs, consumer skills and contributor skills (`stellar-admin`)

1. **Architecture & token docs**:
   - Rewrite `docs/design/tokens.md` to document the 14 Tier 0 variables, `.dark` scoping, Tier 1 foundation tokens, and Tier 2 `@layer sa.overrides`.
   - Update any variable counts or references in `docs/repos/stellar-admin.md`, `docs/repos/skills.md`, and `docs/repos/website.md`.
2. **Consumer skill (`skills/stellar-admin-theme/`)**:
   - Update `SKILL.md` (remove the "don't write `.dark` blocks; use `-dark` variables" rule; document `.dark` scoping and `@layer sa.overrides`).
   - Rewrite `references/theme-variables.md` with the 14-variable table, updated "From a description to variables" mapping, and concise worked examples.
3. **Contributor skills (`.agents/skills/`)**:
   - Update `.agents/skills/create-custom-theme/SKILL.md` and `.agents/skills/port-shadcn-component/SKILL.md` so new components and themes follow the simplified vocabulary.
4. **Skill verification**:
   - Run `tools/StellarAdmin.Cli` skills check/generation to confirm everything is in sync.

### Phase 4 — Website export, Theme Builder and website docs (`../website`, branch `simplify-theming`)

1. **Create matching branch `simplify-theming` in `../website`**.
2. **Re-export generated assets**:
   - Run `tools/StellarAdmin.Cli` demo export so `../website/public/demo/ui/assets/` receives the updated `stellar-admin.css`, `stellar-admin.theme-variables.json`, and `presets/{presets.json,ledger.css,ops.css,soft.css}`.
   - Refresh inline homepage embed stylesheet (`../website/src/components/inline-example/generated/stellar-admin.css`) if changed.
3. **Theme Builder (`../website/src/routes/theme-builder.tsx`, `src/lib/theme-builder/variables.ts`, `src/components/theme-builder/variable-control.tsx`, `src/lib/theme-presets.ts`)**:
   - Remove the `Simple` / `Advanced` view toggle, `localStorage` view preference, and `essential` filtering — show all 14 variables in 3 clean groups directly.
   - Remove `optional` / `follows` control plumbing from `variable-control.tsx` and `variables.ts`.
   - Make `parseThemeCss()` block-aware (`:root` vs `.dark`) so `.dark` declarations in presets like Ledger do not overwrite `:root` values; update `themeCss()` and preview injection to preserve/apply `.dark` overrides cleanly.
   - Keep `decodeHash()` backward-compatible (already ignores removed variable names from older shared links).
4. **Website docs & reference component**:
   - Update `../website/src/components/theme-variable-reference.tsx` (remove `optional` / `essential` handling if no longer in manifest).
   - Update docs prose and examples in `../website/content/docs/ui/theming.mdx`, `theme-variables.mdx`, `design-tokens.mdx`, `dark-mode.mdx`, `density-and-scopes.mdx`, `agent-skills.mdx`, and `../website/content/docs/admin/theming.mdx`.

### Phase 5 — Verification

Completed checks:

- `npm --prefix src/StellarAdmin.UI/Client run build` passed (`checkThemeVariables()` validated all 14 variables against `tokens.css`).
- `dotnet test --no-restore tests/StellarAdmin.UI.Tests/StellarAdmin.UI.Tests.csproj` passed (1070/1070).
- `dotnet test --no-restore tests/StellarAdmin.Cli.Tests/StellarAdmin.Cli.Tests.csproj` passed (4/4).
- `dotnet run --no-restore --project tools/StellarAdmin.Cli -- skills check` passed (71 references up to date).
- `npm test`, `npm run check`, and `npm run check:export` in `build/skill-validation` passed (18/18 tests, 4 consumer skills, 103 Markdown files).
- `dotnet run --no-build --project tools/StellarAdmin.Cli -- docs generate demos` and `node ../website/scripts/export-inline-example.mjs` exported updated assets, presets, and inline examples to `../website`.
- `dotnet run --no-build --project tools/StellarAdmin.Cli -- docs generate screenshots` regenerated all 147 admin screenshot specs (fixing 8 stale selectors from the `ui-sdk` migration); `Check screenshots` reported `0 open, 0 unused, 0 misnamed`.
- `node util/theme-check/contrast.mjs` passed against `DocsSamples` (`/Showcase/ThemeShowcase` and `/Table`) across Base, Ledger, Ops, Soft, and 12 seeded random themes in light and dark modes (`0` of `15,968` texts below contrast).
- Full `dotnet test` passed across all 8 test projects (`2,706 / 2,706` tests, including `StellarAdmin.ScenarioTesting.Tests`).
- Website `oxlint`, `oxfmt --check`, `fumadocs-mdx`, `tsc --noEmit`, and `vite build` (client + SSR + prerender) all exited 0.
- Temporary prototype `sandbox/html/simplified-theming.html` removed after merge.
