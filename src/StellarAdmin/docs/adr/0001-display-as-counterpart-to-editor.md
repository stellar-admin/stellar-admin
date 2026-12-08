# Use Display as the read-only counterpart to Editor

StellarAdmin needs a single canonical noun for the reusable read-only value renderer shared across table **Columns**, **Display Fields**, cards, and **Record Summaries**. We decided to commit to **Display** as a first-class domain noun—paired directly with **Editor**—because it maps 1-to-1 to ASP.NET Core MVC's `DisplayTemplates` and `EditorTemplates` (`DisplayFor` and `EditorFor`), matches the existing `UseDisplay` and `*Display` APIs, and aligns with prior art such as Directus.

## Considered Options

- **Display Type**: Avoids the noun/verb collision with "display", but creates a category mismatch alongside **Editor** ("rendered through an editor or a display type") since a type is not the thing doing the rendering.
- **Presenter**: Cleanest standalone agent noun alongside **Editor** and fits images, badges, and async handlers, but breaks the 1-to-1 mental map to ASP.NET Core MVC's `DisplayTemplates` and introduces a permanent translation layer between docs and the `UseDisplay` / `DisplayTemplates` conventions.
- **Formatter**: Matches **Editor** grammatically, but sounds limited to string formatting and stretches poorly for images, icons, badges, and handler-backed renderers.
- **Viewer**: Mirrors Edit and View cleanly, but collides with a person viewing a page and feels heavyweight (like a PDF or image viewer) for compact cell values.
- **Renderer**: Redundant in prose ("rendered through a renderer") and collides with internal rendering services.

## Consequences

- Treat **Display** strictly as a domain noun (the same way ASP.NET Core MVC treats **View**), and never alternate between "display" and "display type" in prose.
- Prefer "show" or "render" as the verb in prose near **Display** or **Display Field** so noun and verb senses do not collide.
- Keep **Display** (the configured value renderer with settings and optional handler) distinct from a raw MVC display template.
