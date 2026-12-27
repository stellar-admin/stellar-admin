# StellarAdmin OSS development

Read this guide before working on the product. Shared instructions are in [AGENTS.md](../../AGENTS.md), with conventions in [docs/conventions](../conventions/). Paths below are relative to the product repository root.

Guidance for working in this repository.

## What this is

**StellarAdmin.UI** is a library of ASP.NET Core **Tag Helpers** that mirror [shadcn/ui](https://ui.shadcn.com/) components, for building MVC and Razor Pages UIs. It ships as the `StellarAdmin.UI` NuGet package. Host applications register it, add the Tag Helpers to `_ViewImports.cshtml`, and link `stellar-admin.css` (optionally followed by their own theme file, for example one downloaded from the [theme builder](https://www.stellaradmin.com/theme-builder)). Interactive components emit their own ES module `<script>` tags automatically. **A theme is a stylesheet of theme variable values**: switching themes is switching the `<link>`, with no server-side involvement.

Each component is a server-rendered Tag Helper (`<sa-*>`). Interactivity that cannot be done with HTML and CSS alone is powered by light-DOM **web components** built on `@ui-sdk/web` (`<ui-*>`) and `@ui-sdk/core` (`<ui-sa-*>`), plus small plain-JavaScript scripts where needed, code-split by Rolldown into per-component ES modules under `wwwroot/js/`.

**This repo contains the complete open-source product.** `StellarAdmin` (the admin panel), `StellarAdmin.EntityFrameworkCore` (EF Core resources), `StellarAdmin.Mcp` (Streamable HTTP MCP server and staged Approvals UI), and `StellarAdmin.Mcp.EntityFrameworkCore` (EF Core MCP resource exposure) all share the MIT license. `sandbox/AdminPlayground` demonstrates Identity management through ordinary resources as well as MCP endpoints.

### Registration

`StellarAdmin.UI` owns the UI entry point, and the admin panel's entry point calls it:

```csharp
services.AddStellarAdminUI();   // namespace StellarAdmin.UI — returns StellarAdminUIBuilder
services.AddStellarAdmin();     // namespace StellarAdmin — returns StellarAdminBuilder; calls AddStellarAdminUI()
```

`AddStellarAdminUI(Action<StellarAdminUIBuilder>)` and `AddStellarAdmin(Action<StellarAdminBuilder>)` are also available, and `admin.ConfigureUI(ui => ...)` configures the UI builder from the admin panel. `AddStellarAdminUI()` registers `IconOptions` (namespace `StellarAdmin.UI.Icons`), which includes Lucide icons by default. Custom icons, icon packs, and form defaults (`ConfigureForms()`) are configured by `StellarAdminUIBuilder`, and each service provider owns its options instance. Consumers inject `IOptions<IconOptions>` and resolve `.Value` in their constructors. Repeated registration preserves overrides. UI-only applications select a theme by linking their own theme file, and admin panel host applications add it with `admin.AddStylesheet(...)`.

## Repository layout

| Path | What |
|------|------|
| `src/StellarAdmin.UI/` | Tag helpers, icons (namespace `StellarAdmin.UI.Icons`), theming, client assets, the `AddStellarAdminUI()` entry point and `StellarAdminUIBuilder`, and the form and menu options. |
| `src/StellarAdmin.UI/TagHelpers/<Component>/` | One folder per component (e.g. `Sidebar/`, `Button/`, `Sheet/`). |
| `src/StellarAdmin.UI/Client/` | All client sources: the plain JavaScript and CSS (`css/reset.css`, `css/tokens.css`, `css/structure.css`, `css/components/<component>.css`, `css/tailwind-adapter.css`) and the theme variable manifest (`css/theme-variables.json`), built into `src/StellarAdmin.UI/wwwroot/`. |
| `src/StellarAdmin.UI/Client/js/` | Entry wrappers (`entries/`), `@ui-sdk/core` custom elements (`web-components/ui-sa-*.js`, `rich-text-editor/`), helpers (`wrappers/`), and component scripts, built into `wwwroot/js/`. |
| `src/Shared/` | Internal source-linked helpers shared between assemblies without `InternalsVisibleTo` (`ComputedValue`, `DisplayNames`, `EnumMemberLabel`, `GridTiers`, `ResourcePropertyPath`, `ResponsiveGrid`). |
| `src/StellarAdmin/` | Admin panel shell, resources, controllers, views, widgets, actions, and `ResourceRegistry`/`ResourceValidator` extensibility services. |
| `src/StellarAdmin.EntityFrameworkCore/` | EF Core resource data source, queries, relationships, form/delete events, and lookup/choice item providers. |
| `src/StellarAdmin.Mcp/` | EF-free Streamable HTTP MCP server, generic tool handler, `IMcpApprovalStore`, and staged Approvals UI. |
| `src/StellarAdmin.Mcp.EntityFrameworkCore/` | EF Core MCP resource adapter and `EfCoreResourceBuilder<TEntity>.EnableMcp(...)` integration. |
| `gen/`, `util/`, gen projects | Source generators (icons), the theme checks (`util/theme-check/`: contrast and screenshots across theme fixtures and random themes), visual regression (`util/visual-regression/`) and the skills generator. |
| `sandbox/` | Throwaway prototypes (e.g. `sandbox/html/*.html` for validating CSS approaches). For a new visual design, use the product `prototype-component` skill; for an existing upstream design, use `port-shadcn-component`. The development skills live in `.agents/skills/` (product-root-relative). Prototypes are point-in-time artifacts, code flows prototype → library only. |

Solution file: `StellarAdmin.slnx`. SDK pinned in `global.json` (`.NET 10`). Packages are centrally managed in `Directory.Packages.props`.

## Build & dev commands

The build, test and validation commands for each kind of change are in [commands and validation](../development.md#commands-and-validation).

### Client assets (run from `src/StellarAdmin.UI/Client/`)
```bash
npm run build                 # build:js + build:css
npm run build:js              # rolldown -> ../wwwroot/js/<component>.js + chunks/*.js (ES modules, minified, with source maps)
npm run build:css             # plain CSS -> ../wwwroot/stellar-admin.css, stellar-admin.tailwind.css, stellar-admin.theme-variables.json
npm run check                 # tsc --checkJs over the JavaScript
npm run fmt                   # oxfmt (format the JavaScript)
```
The JavaScript is plain ES modules with types in JSDoc, which `npm run check` checks (CI runs it). A single code-split Rolldown build in `rolldown.config.js` emits one entry per interactive component under `wwwroot/js/<component>.js` plus content-hashed shared chunks under `wwwroot/js/chunks/` (`ui-sdk-runtime`, `ui-sdk-popups`, `ui-sdk-lists`, `ui-sdk-sheet`, etc.) with `includeDependenciesRecursively: false` so non-popup components like the sidebar stay small. Each interactive tag helper appends its own `<script type="module">` once per HTTP request with the internal `ModuleScript` helper, resolving `MapStaticAssets()` fingerprints via `ResourceAssetCollection` (and falling back to `IFileVersionProvider` `?v=` under `UseStaticFiles()`), so pages download JS only for the interactive components they actually render, including htmx responses. Entries never import other entries (enforced by a Rolldown plugin): wrap shared modules in `Client/js/entries/` so shared code lands in `wwwroot/js/chunks/`. `MapStellarAdmin` adds the static asset metadata to its own routes, because `.WithStaticAssets()` does nothing on conventional controller routes ([dotnet/aspnetcore#59003](https://github.com/dotnet/aspnetcore/issues/59003)), so `asp-append-version` and `ModuleScript` give the admin panel layout's stylesheets and component scripts fingerprinted URLs.

`build:css` (`Client/scripts/build-css.mjs`) runs no CSS compiler: it concatenates the layer order, `reset.css`, `tokens.css`, `structure.css` and every `components/*.css` file in name order into `stellar-admin.css`, and copies `tailwind-adapter.css` as it is. It also writes `stellar-admin.theme-variables.json` from `css/theme-variables.json`, the 14-variable manifest the website's theme builder reads (label, group, meaning, type, range or choices, default), and fails when the manifest and `tokens.css` disagree: a theme variable in `tokens.css` without an entry, an entry that is no theme variable, or a different default. Adding or changing a theme variable means updating `theme-variables.json` too. Native nesting and the colour functions stay as written, which sets the [browser baseline](../../readme.md#browser-support). Theme variables, foundation tokens and the theme grammar are documented in [tokens](../design/tokens.md).

The library ships only the default theme. Additional themes come from the [theme builder](https://www.stellaradmin.com/theme-builder), which starts from seeds built from the theme fixtures. Adding a client output: add a `ClientOutput` line for it inside the `ClientItems` target in `StellarAdmin.UI.csproj`. The `ClientOutput` items are declared in that target rather than a top-level `ItemGroup` on purpose: Rider silently strips evaluation-time items whose file is deleted in the IDE (that's how they once went missing, leaving the `Client` target's `Outputs` empty — and MSBuild *skips* a target with inputs but no outputs, so client builds silently stopped running). Execution-time items are invisible to Rider but fully visible to the `Client` target's up-to-date check.

`dotnet build` runs `npm run build` for you via the `Client` target in `build/Client.targets`, which every project with a `Client` folder imports, and which skips when no `ClientInput` is newer than a `ClientOutput`. It hooks `ResolveProjectStaticWebAssets` rather than `Build`: `wwwroot/` is gitignored, so on a clean checkout a `BeforeTargets="Build"` target would run *after* static web asset discovery had already found the folder empty — leaving the first build with no `_content/` assets.

Theme web fonts are optional: each font stack prefers its family and falls back to native fonts, and the library never downloads fonts (a builder theme file may `@import` its Google Fonts). DocsSamples and website exports share the sample `wwwroot/js/theme-fonts.js` loader, which requests only the selected theme's family with `display=swap`.

### Formatting
- **C#:** CSharpier (local dotnet tool, `.config/dotnet-tools.json`); see [commands and validation](../development.md#commands-and-validation), or rely on format-on-save. Match the existing formatting in edits.
- **TS/JS:** `oxfmt` via `npm run fmt`.

## Architecture & conventions

### Tag helpers
- Inherit `StellarAdminTagHelperBase` (or `StellarAdminAnchorTagHelperBase` for anchors). Most tag helpers need no constructor at all; inject extras (e.g. `IOptions<IconOptions>`) when needed.
- A **templated component** (whose markup should be overridable by the host application) derives from `StellarAdminTemplatedTagHelperBase` instead: it names a view (`ViewName`, swappable per instance via the `view` attribute) that resolves like a partial view — so applications override by shadowing the view — rendered with `GetViewModel()`'s result as its model (abstract — every subclass states its model explicitly). Child content is executed so `<sa-slot-content>` children register their slots (the base passes itself to the view through its `ViewDataDictionary`), and any other child output is discarded. The view renders a slot with `<sa-slot-outlet name="...">`, whose own children are the fallback when the slot is unfilled or the view renders as a plain partial. Demos: DocsSamples `Pages/TemplatedTagHelper/` and `Pages/SlotOutlet/`.
- **Pass shared configuration through a typed context.** A compound Tag Helper publishes an internal sealed `<Component>Context` with `SetContext(context, value)` before children render; children read it with `GetContext<T>(context)`. Store generated IDs and resolved option values in required init-only properties, so defaults are resolved once by the parent. Do not add internal properties to the parent Tag Helper merely for children to retrieve with `GetParentTagHelper`. References: `CarouselContext`, `CarouselTagHelper`, and `MenuContext`. Razor scopes `TagHelperContext.Items` to descendants, so a nested component can publish its own context without overwriting its outer sibling's configuration.
- `GetParentTagHelper<TParent>()` remains available when a child needs the ancestor instance itself. Existing uses such as `SidebarTriggerTagHelper` are historical patterns, not the template for passing IDs/configuration in new components. Do not refactor unrelated components as a drive-by.
- Any StellarAdmin tag helper can host **named slots**: a caller puts `<sa-slot-content name="x">` among the children; it assigns its content to the nearest StellarAdmin ancestor (`TryAddNamedSlot`) and suppresses itself. The host executes its child content (`GetChildContentAsync` — legitimate relocation) and reads slots back with `TryGetNamedSlot` to render them wherever it chooses; a filled slot the host never reads renders nothing. Demo: DocsSamples `TagHelpers/BookingSummaryTagHelper.cs` + `Pages/SlotContent/`.
- Classes are composed with `JoinCssClasses("sa-...", output.GetUserSuppliedClass())` (a static on the base class) — a plain null-skipping string join, nothing more. **Styling belongs in `Client/css/components/<component>.css`, not in C# literals.** Tag helpers emit component classes and `data-*` attributes only, plus the few structure classes in `structure.css`: `sr-only`, `size-4` on icons (component rules size an icon only when its class names no size, `svg:not([class*="size-"])`) and the `anchored-*` position classes. Conflict resolution is the cascade's job (author classes out-rank component rules by layer order).
- `output.GetUserSuppliedClass()` (extension in `TagHelpers/TagHelperOutputExtensions.cs`) reads the author's `class` (read-only; leaves it on `output`).
- Emit a `data-slot="..."` on the primary element (shadcn convention; also used as a styling/query hook).

### Theming & component styling
- **A theme is a set of theme variables.** `tokens.css` holds the theme variables (tier 0) and the foundation tokens derived from them (tier 1). Components read only those and their own private `--_*` variables. An application's theme file sets theme variables in `@layer sa.theme`, and theme overrides (raw `.sa-*` rules in `@layer sa.overrides`) are the escape hatch. See [tokens](../design/tokens.md).
- Each component's rules live in `Client/css/components/<component>.css`, in `@layer sa.components` (private variables that differ by mode in `@layer sa.tokens`). A file must not rely on another file's order: a rule that adjusts another component's part out-ranks it by selector.
- A component class name passed to `JoinCssClasses` is emitted verbatim on the element. A name with no rule renders as a harmless dead class.
- State/variant styling keys off the `data-*` attributes tag helpers emit (`[data-side]`, `[data-orientation]`, `[data-anchor-side]`, …) and native state (`:checked`, `:has()`), never off marker classes.

### Established C# patterns (follow these — they're enforced in review)

- **Formatting:** follow [method spacing and braces](../conventions/csharp-file-organization.md#method-formatting) and [multiline XML comments](../conventions/xml-documentation.md#formatting). Always brace `if`/`else`; separate logical sections in `ProcessAsync`. A formatter pass alone does not enforce these choices.
- **Enum → data-attribute text** is generated, not an inline `switch`/`if` or a hand-written extension. Mark the enum `[GenerateDataAttributeText]` and `gen/StellarAdmin.Generators/DataAttributeTextGenerator.cs` adds its `GetDataAttributeText()`: each member's name in kebab-case, or the text of its `[DataAttributeText("sm")]`. Reference: `TagHelpers/Avatar/AvatarSize.cs`, `TagHelpers/Sidebar/SidebarSide.cs`.
- **No default values on bound enum/bool properties.** Make them nullable and resolve at the top of `ProcessAsync`: `var effectiveSide = Side ?? SidebarSide.Left;`. Reference: `SeparatorTagHelper`, `SidebarTagHelper`.
- **Inline single-use locals** rather than naming a value used exactly once.
- **Don't fetch child content just to re-append it.** A tag helper that never processes child content gets it rendered inside the tag automatically — `output.Content.AppendHtml(await output.GetChildContentAsync())` is redundant, and without it `ProcessAsync` can be synchronous (`return Task.CompletedTask;`). Only call `GetChildContentAsync()` when the content must actually be relocated or wrapped (e.g. `TabListTagHelper` nesting it in an inner `TagBuilder`). Reference: `PageContainerTagHelper`.
- **Rendering a button:** prefer calling `ButtonRenderingHelper.RenderAttributes(output, variant, size)` directly on the element you're rendering, rather than instantiating a `ButtonTagHelper` and suppressing a wrapper. Reference: `InputGroupButtonTagHelper`, `PaginationLinkTagHelper`, `SidebarTriggerTagHelper`. (`RenderAttributes` only sets `data-slot="button"` if none is already present, and folds in the user class.)

### CSS consumption model
A host application links `_content/StellarAdmin.UI/stellar-admin.css`, then optionally its own theme file. Nothing CSS-related is shipped in the nupkg besides that stylesheet, the Tailwind adapter and the theme variable manifest — no packed sources, no extra theme files, no `.targets`.

- **Theming customization is plain CSS**: an application sets theme variables in its own stylesheet (`@layer sa.theme { :root { --sa-accent: …; --sa-radius: … } }`), and every component reads them through the foundation tokens.
- An application whose *own markup* uses Tailwind utilities imports `stellar-admin.tailwind.css` (source: `Client/css/tailwind-adapter.css`) after Tailwind in its own build. It maps spacing, small text, fonts, radii and the shadcn colour names (`bg-primary`, `text-muted-foreground`, …) onto the foundation tokens, inline, so those utilities follow density and dark mode. The sample apps and the admin panel import it repo-relatively (see `docs/DocsSamples/Client/css/site.css`).

### Cascade layers
`stellar-admin.css` declares `theme, base, sa.reset, sa.tokens, sa.components, components, sa.theme, sa.overrides, utilities`. Tailwind's layer names are included so that, in an app that also uses Tailwind, preflight sits below the components and utilities above them, so an author's classes win. The first stylesheet to declare layers fixes the order, so an app's Tailwind entry declares the same order before `@import "tailwindcss"` (the adapter's header shows it).

Optional webfonts are linked from the app layout, **not** `@import`ed in CSS. A remote `@import` inside a nested imported file gets emitted after the `@layer` blocks, and browsers drop it per spec — silently, with no console error.

### Client web components

- **JavaScript formatting:** separate logical groups of statements with blank lines inside methods. Keep related statements together, and separate completed conditional blocks from the next independent operation. Do not insert a blank line between every statement. Running oxfmt alone does not enforce this spacing.
- **Light-DOM custom elements:** Keep all custom elements in **light DOM** (no shadow DOM) so server-rendered children remain styleable by the page's CSS and participate in layout. Types go in JSDoc, with no TypeScript syntax.
  - Standard interactive components render `@ui-sdk/web` custom elements (`<ui-*>`, such as `<ui-dialog>`, `<ui-popover>`, `<ui-menu>`, `<ui-select>`, `<ui-tooltip>`, `<ui-accordion>`, and `<ui-tabs>`), imported from per-component `@ui-sdk/web/*` entries.
  - StellarAdmin.UI custom primitives that `@ui-sdk/web` does not ship (`<ui-sa-sidebar>`, `<ui-sa-table>`, `<ui-sa-icon-picker>`, `<ui-sa-image-upload>`, `<ui-sa-list-editor>`, `<ui-sa-dictionary-editor>`, `<ui-sa-questionnaire>`, and `<ui-sa-rich-text-editor>`) are built with `@ui-sdk/core`'s `definePrimitive` and `@ui-sdk/web`'s `createParts` under `Client/js/web-components/` and `Client/js/rich-text-editor/`.
  - Admin panel custom elements in `src/StellarAdmin/Client/js/stellar-admin-panel.js` (`<admin-remote-sheet>`, `<admin-create-sheet>`, `<admin-lookup-created>`, `<admin-lookup-select>`, and `<admin-dependent-field>`) extend `HTMLElement` directly and coordinate with htmx and `@ui-sdk/web` elements.
- Register each interactive UI component as an entry in `Client/rolldown.config.js` (wrapping shared entries under `Client/js/entries/` so no entry imports another entry) and emit its script from the root Tag Helper via `ModuleScript.AppendOnce(output, ViewContext, "<component>.js")`. Relative imports carry the `.js` extension.
- **Interaction wiring:** `@ui-sdk/web` (`<ui-*>`) and `@ui-sdk/core` (`<ui-sa-*>`) components wire triggers, close controls, and overlays through part elements (such as `<ui-dialog-trigger>`, `<ui-popover-trigger>`, and `<ui-sa-sidebar-trigger>`) and external `for="<id>"` links when a trigger sits outside its root, alongside `.api` controllers on the root custom element. Reference: `Client/js/web-components/ui-sa-sidebar.js`, `SidebarWrapperTagHelper`, and `SidebarTriggerTagHelper`.
- State is exposed to CSS by reflecting it onto `data-*` attributes that the component rules select on.

## Verifying changes
Follow the [unit testing conventions](../conventions/unit-testing.md) for new and migrated .NET tests: mirror the owning SUT's project and folders, use TUnit, and write explicit arrange–act–assert sections. `StellarAdmin.UI.Tests` uses TUnit for component rendering, icon configuration and UI registration tests. Admin panel builder tests live in `StellarAdmin.Tests`; admin panel rendering/binding and EF resource behavior live in their respective `.IntegrationTests` projects. Both CI and release discover the TUnit test projects in `StellarAdmin.slnx` automatically through `dotnet test`; adding a test project to the solution needs no workflow entry. Also verify component work by running the DocsSamples site (`docs/DocsSamples`) and exercising the relevant `Pages/<Component>/` sample in the browser (desktop + mobile widths where applicable).

DocsSamples and ComponentPlayground link `stellar-admin.css` and have a theme picker (`?theme=ledger|ops|soft&mode=light|dark`) over the theme fixtures (see below). ComponentPlayground additionally runs the `@tailwindcss/forms` plugin in its own build. Both import the Tailwind adapter into their own Tailwind builds, keeping that consumer path exercised. `util/theme-check/` checks text contrast and takes screenshots across the theme fixtures and seeded random themes (see its README).

### Theme fixtures

The library ships only the default theme. The themes the samples' pickers, the website theme builder's seeds and the theme checks offer all come from one folder, `util/theme-check/presets/`. Each file's header comment starts `Theme fixture: <label>` with a description paragraph under it. Its font is its `--sa-font-sans`, matched against the theme variable manifest's Google Fonts choices. The default theme is no file: the reader adds it, and it means `stellar-admin.css` alone. Adding a theme is adding a file there.

```
util/theme-check/presets/<name>.css
│
├── docs/DocsSamples/ThemeFixtures.cs   reads default + each file: name, label, description, font
│   │
│   ├── DocsSamples           Program.cs serves the folder at /presets/; _Layout and
│   │                         _NavigationLayout render the picker, the theme link and
│   │                         window.saThemeFonts (read by theme-fonts.js)
│   ├── ComponentPlayground   same reader (linked Compile); serves /presets/, renders its picker
│   └── StellarAdmin.Cli      docs generate demos exports into the website's public/demo/ui/:
│                               assets/presets/<name>.css   (fetched from /presets/)
│                               assets/presets/presets.json (name, label, description)
│                               *.html, default theme only (light/dark sync, default font)
│                             website src/lib/theme-presets.ts reads those files for
│                               the theme builder's "Start from" seeds
│
└── util/theme-check          contrast.mjs and screenshots.mjs append each file (default --presets)
```

The samples and the theme checks read the folder on their next start or run, and the website sees a change only after the generator runs and its output is committed there. The theme variable manifest (`Client/css/theme-variables.json`) is the library's own source, used here only for the font lookup. The prototype theme fixtures in `sandbox/html/token-spec/presets/` are a separate set, for the prototype and as an optional `--presets` stress test.

### Visual-regression tool
`util/visual-regression/vrt.mjs` (Node + system chromium over CDP; pixelmatch/pngjs via its own `package.json`) screenshots every DocsSamples page at two viewports plus overlay open-state scenarios, then pixel-diffs two capture runs (anti-aliasing-classified pixels are counted separately as hairline changes — same-environment captures are byte-identical, so they are signal, not noise). Pixel comparison is only deterministic within one environment: capture base and head on the same machine in one sitting — never compare captures from different machines or browser builds. Captures are on-demand and gitignored (`util/visual-regression/snapshots/`).
```bash
node util/visual-regression/vrt.mjs capture --url http://localhost:5205 --out util/visual-regression/snapshots/<name>   # DocsSamples must be running
node util/visual-regression/vrt.mjs compare util/visual-regression/snapshots/<base> util/visual-regression/snapshots/<head>   # report.md, summary.json + diff images
```
PRs run this automatically (`.github/workflows/vrt.yml`): an ephemeral base-vs-head comparison on one runner, reported as an advisory sticky PR comment (`vrt-comment.yml`) with the screenshot pairs in the run artifact — contributors never regenerate baselines.

## Resources, Identity, and Entity Framework Core

The admin panel and resource layer live in `src/StellarAdmin/`, with the EF Core integration in `src/StellarAdmin.EntityFrameworkCore/`, the MCP server and staged approvals in `src/StellarAdmin.Mcp/`, and the EF Core MCP integration in `src/StellarAdmin.Mcp.EntityFrameworkCore/`. Register the application with `AddStellarAdmin(admin => ...)`. Its assets use `_content/StellarAdmin/` (`stellar-admin-panel.css`, `stellar-admin-panel.js`, and `htmx.min.js`). The admin panel links `stellar-admin.css` and then each stylesheet registered with `admin.AddStylesheet(...)`, in registration order. A theme file (`~/css/theme.css`) and a web font link are both added that way. The admin panel's own Tailwind build (`src/StellarAdmin/Client/css/client.css`) imports the Tailwind adapter, so its utilities follow the foundation tokens. `sandbox/AdminPlayground/` demonstrates host-owned Identity user and role resources. `admin.RequireAuthorization(...)` and `resource.RequireAuthorization(...)` mirror the framework's endpoint overloads. `MapStellarAdmin` applies them as endpoint metadata, returns the route's convention builder, and the resource sidebar provider hides links the current user cannot open. Resource routes use lowercase kebab-case plural slugs by default, overridable through `AddResource<TResource>(slug)`. The slug is the MVC controller name, so host application view overrides live in `Areas/StellarAdmin/Views/{slug}/`. The admin panel route lowercases generated controller and action segments without affecting host routes, while action and view names keep their PascalCase. The admin panel layout and the views it renders (the sidebar view component view, `_CommandPalette`, `_RemoteSheet` and `_SheetLoading`) reference each other by full path, so host pages can use the layout through `StellarAdminLayouts.Default`. Keep new layout partials on full paths. The playground requires a signed-in user and restricts users and roles to administrators. The former dedicated Identity package designs in `docs/design/identity-configuration.md` and `docs/design/identity-user-forms.md` are retained as superseded history.

`docs/DocsSamples/` includes DataGrid. `tools/StellarAdmin.Cli/` (`docs generate all`) exports website demos and admin docs screenshots. Neither the admin panel nor the EF Core HTTP integration tests need AdminPlayground or its database; see [commands and validation](../development.md#commands-and-validation).
