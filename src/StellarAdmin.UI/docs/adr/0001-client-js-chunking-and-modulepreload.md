# Four-layer client JS chunking and modulepreload

We bundle `StellarAdmin.UI` as per-component ES module entries backed by four non-recursive shared chunk layers (`ui-sdk-runtime`, `ui-sdk-lists`, `ui-sdk-popups`, `ui-sdk-sheet`) and emit build-time-derived `<link rel="modulepreload">` hints on full-page loads. This keeps minimal pages lean while cutting admin-page JS request counts by ~39% and collapsing cold-cache serial import waterfalls from depth 8 to 1.

## Considered Options

- **Single monolithic bundle (`stellar-admin.js`)**: Rejected because we previously shipped this and a simple page using one small component had to download every interactive component in the library.
- **Per-component entries with `ui-sdk-runtime` `minShareCount: 10` and no `modulepreload` (previous state)**: Kept minimal pages small (~23–25 KB gz), but produced 36 chunks (19 under 2 KB) and a depth-8 serial import waterfall (28 requests on a typical admin index page).
- **Lowering `ui-sdk-runtime` `minShareCount` to 2 or 3 without exclusions**: Rejected because shared modules that import `ui-sdk-popups` or `ui-sdk-lists` get pulled into `ui-sdk-runtime`, forcing minimal pages (`avatar`, `sidebar`) from ~23–25 KB gz up to 61–79 KB gz (~3× bloat).
- **Four-layer semantic chunking + build-time `modulepreload` manifest (chosen)**: Groups popup positioning, `accessible-name`, and `shortcuts` into `ui-sdk-popups`, groups list helpers, `typeahead`, and `roving-focus` into `ui-sdk-lists`, merges all sheet presentation files into `ui-sdk-sheet`, and keeps `ui-sdk-runtime` strictly free of popups, lists, sheets, motion physics, and components. A Rolldown plugin writes `Client/module-manifest.json` (embedded into `StellarAdmin.UI.dll`), and `ModuleScript.AppendOnce` emits deduplicated `<link rel="modulepreload">` tags for each rendered component's transitive chunks on non-htmx responses.

## Consequences

- `ui-sdk-runtime` must never match modules that import `ui-sdk-popups`, `ui-sdk-lists`, `ui-sdk-sheet`, or component-specific code, otherwise minimal pages regress in payload size.
- `Client/module-manifest.json` is generated alongside `wwwroot/js/` by `npm run build:js` and embedded into `StellarAdmin.UI.dll`.
- Full-page responses include `<link rel="modulepreload">` hints only for components rendered on that page (deduplicated per request), while htmx partial responses (`HX-Request`) emit only `<script type="module">` and rely on the browser's ES module map.
