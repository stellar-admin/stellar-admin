---
name: write-website-docs
description: 'Rules for writing and editing the public website docs pages (MDX under the website repo''s content/docs/). Use before drafting, rewriting or reviewing any docs page prose.'
metadata:
  internal: true
---

# Writing website docs

Rules for the public documentation in the website repo's `content/docs/` (the sibling `../website` checkout, or `STELLARADMIN_WEBSITE_DIR`). The audience is ASP.NET Core developers. Clarity and accuracy come before voice.

Before finishing a page, reread every paragraph as a newcomer: is it clear what the control or setting does, what to write, and what happens, with no ambiguity? Always verify attributes, types, defaults, enum members, part classes and JS behavior against the actual C# Tag Helpers and client scripts in `src/`.

## Adding rules

New rules come from Jerrie's edits. When he edits a page, compare it against the previous version, propose concise rules for genuine reader problems, and add only the rules he confirms.

## Writing rules

### Directness and clarity

- **Say it directly.** State what something is, what it does or what is required as the first thing. Cut lead-ins, filler, idioms and marketing words (such as "rapidly").
- **One instruction per sentence.** Give optional steps their own sentence with their condition instead of folding them into a clause.
- **Only mention what the reader needs at that point.** Leave out internal implementation details, pointers to unrelated features, reassurances about things the reader wasn't asking, and timing nudges (such as "Make sure you do this before you deploy").
- **Give a reason for optional advice.** When recommending an option, say "prefer" (or suggest it) and state why in the same sentence.
- **Start with the default, and state required before optional.** Explain what happens when the reader does nothing before explaining how to customize it. Show the smallest working example first, then add optional settings with the condition for needing each one (never phrase a condition backwards as when to leave a setting out).
- **State what happens in positive, concrete terms.** Say what StellarAdmin or the component supports and does, rather than opening with negatives. Only state what it doesn't do when the reader must take action because of it.
- **Explain problems from their cause.** State what causes an issue before its symptom and fix. State requirements before what happens when they are not met.
- **Don't repeat what has its own page or what the framework documents.** Name the ASP.NET Core mechanism (such as model binding or model validation) and cover only what StellarAdmin adds or changes. Never explain a feature by comparing it to another page the reader may not have read.

### Structure and paragraphs

- **One idea per paragraph.** Start a new paragraph when the topic shifts, and keep closely related points together so you don't create choppy one-sentence paragraphs. Keep a problem and its fix in the same paragraph.
- **One line per prose paragraph.** Follow `docs/conventions/markdown.md`: never hard-wrap prose paragraphs or list items.
- **No semicolons in prose.** Use separate sentences with full stops instead of joining independent clauses with semicolons.
- **Name what "this" and "it" refer to.** Never open a paragraph with a bare "This", and replace ambiguous "it" or "its" with the noun. Never leave a bare "then" without naming the condition.
- **Introduce every code block, table and screenshot.** Add a sentence before each one saying what it shows or how its entries are used. When the preceding paragraph is long or about a different point, put the intro sentence in its own paragraph. Don't narrate calls that the example right below already makes obvious.
- **Make headings descriptive.** A reader scanning the table of contents should know what each section covers from its heading alone. Don't repeat a sidebar section name in a page title.
- **Keep examples self-contained and focused.** Show only what the section is about, keep one consistent domain example (Voyager Travel) throughout a section, follow the API's own best practices, and keep code lines short enough to read without horizontal scrolling. Show complete code for anything the reader implements.

### Precision, terminology and formatting

- **Follow the domain glossaries.** Check `GLOSSARY-MAP.md` and the context glossaries (`src/StellarAdmin/GLOSSARY.md` and `src/StellarAdmin.UI/GLOSSARY.md`) for canonical domain nouns and avoided synonyms. For example, write "admin panel" rather than "dashboard" or "admin shell", "host application" rather than "consumer app", "record" rather than "resource" for a single instance, "part" rather than "sub-component", and "theme" rather than "preset".
- **Use exact code names and relationships.** Name the exact Tag Helper, attribute, property, parameter or type. Write method names with parentheses (`api.open()`, `UseItems()`). Describe delegates and parameters accurately without confusing an object's properties for separate parameters.
- **Use precise developer terms consistently.** Use the same term for a concept throughout a page (prefer the API's word). Use developer terms ("select", "enable", "overloads") rather than loose everyday words.
- **Use device-neutral interaction wording.** Prefer "activating", "selecting" and "moving focus" over mouse- or touch-specific words ("clicking", "tapping") unless literally describing a pointer interaction (such as hover, `row-click`, `Shift`+click or pointer dragging).
- **Use the product's real name.** Write "StellarAdmin" or "StellarAdmin.UI" (or "the admin panel" in lowercase when referring to the UI), never a bare "the panel".
- **Use precise verbs.** Prefer specific verbs ("renders", "shows", "returns") over "gets", "has" or "does". Treat **Display** strictly as a domain noun (per `src/StellarAdmin/docs/adr/0001-display-as-counterpart-to-editor.md`). Never alternate between "display" and "display type", and prefer "show" or "render" as the verb in prose near **Display** or **Display Field** so noun and verb senses do not collide.
- **Formatting conventions:**
  - **Bold** for on-screen labels, always paired with the element kind: "the **Save** button", "the **Log out** item".
  - *Italics* only the first time a new term is introduced: *resources*.
  - Quotation marks for literal string values: `placeholder` defaults to `"Choose an icon"`.
  - `<kbd>` for keystrokes, joined with `+` and no spaces: `<kbd>Esc</kbd>`, `<kbd>Ctrl</kbd>+<kbd>Enter</kbd>` (`<kbd>Command</kbd>+<kbd>Enter</kbd>` on a Mac). Use "press" for keys.
  - Inline code for `{…}` placeholders in MDX prose so MDX does not evaluate them as JavaScript: `` `Create {singular}` ``.
  - `<Yes />` and `<No />` MDX components for yes/no comparison tables.
- **Links.** Put links on descriptive nouns inside a sentence rather than ending with a bare "See [page]." In a "see" reference that explains why to follow the link, match the linked page's title.
- **Callout types.** Use `<Callout type="info">` for important caveats or context, `<Callout type="idea">` for helpful tips or external setup (such as EF Core configuration), and `<Callout type="warn">` for security requirements, breaking mistakes or exceptions.
- **Style choices.** Use American spelling (`color`, `behavior`, `recognize`). Write `such as`, not `e.g.`. Write `must`, not `has to`. Write `unless specified otherwise`. Match table cell phrasing to the column heading.

## UI component pages (`content/docs/ui/components/*.mdx`)

Every StellarAdmin.UI component page follows the same structure so readers get a predictable layout and table of contents.

### Frontmatter

```yaml
---
title: Component Name
description: Short, clear one-line summary of what the component does
# Include ONE of the following only when the component renders a custom element:
uiSdk: popover # for components backed by @ui-sdk/web (shows the ui-sdk badge)
webComponent: true # for components backed by a StellarAdmin.UI @ui-sdk/core custom element (shows the web component badge)
---
```

### Standard section order

1. **Intro paragraph (required).** One or two sentences directly below the frontmatter/imports stating strictly what the component is and what it is used for. Never start a page directly with `<Demo>` without an intro paragraph. Do not put technical boilerplate here about automatic script loading or ASP.NET Core model binding (those are implied by the library and covered on their own pages).
2. **Intro `<Demo>`.** Keep existing `<Demo>` and `<include>` paths unchanged, because they are generated from `docs/DocsSamples`. Never edit files under `_include/` or `public/demo/` directly.
3. **`## Usage`.** Cover component structure here — never use `## Composition` as a separate heading.
   - **Multi-part components** (components with child Tag Helpers): open with a single lead-in line (`Use the following structure for \`<sa-...>\`:` or, for two-mode components, two bolded one-line lead-ins) followed by a `text` code fence containing a bare ASCII tree using `├──`, `└──` and `│   `. Write bare tag names without `< >`. Show repeatable child tags by repeating the tag twice (never `└── ...`). Include wrapped controls under wrapper parts (such as `sa-button` under a trigger or close part). Do not put parenthetical annotations such as `(optional)`, `(your content)` or attribute lists inside the tree. Follow the tree with one short paragraph (two to four sentences) stating only structural rules the diagram cannot show: which parts are optional, which parts wrap a single control, and structural prerequisites such as unique `value` attributes, external `for` triggers or container height. Keep runtime behavior, events and feature walkthroughs out of `## Usage`.
   - **Single-tag components** (self-closing or childless Tag Helpers, or single wrappers like `<sa-button>` / `<sa-select>`): open with one short sentence introducing a minimal `razor` snippet (do not draw a one-node ASCII tree), followed by one short sentence covering essential binding or required attributes.
4. **Web component section (when applicable).**
   - For `@ui-sdk/web` components (`uiSdk` in frontmatter): add `## Built on ui-sdk` with `<UiSdkComponent tag="sa-..." element="ui-..." name="..." page="..." />`.
   - For `@ui-sdk/core` custom elements (`webComponent: true` in frontmatter): add `## Web component` with `<WebComponent tag="sa-..." element="ui-sa-..." uiSdkCore />`.
   - Add a brief sentence beneath the component tag only if there is an important conditional detail (such as plain `<sa-table>` rendering a `<div>` without JavaScript when neither `selection` nor `row-details` is set).
5. **`## Examples`.** One `###` subsection per example demo or pattern. Keep every existing `<Demo>` and `<include>` intact. Introduce each demo clearly, keep prose concise and focused on that example's topic, and explain what to look for.
6. **`## JavaScript API` (when applicable).** Place at `##` (H2) level when the component exposes custom element properties, an `api` controller, custom events or a `window.stellarAdmin` helper.
   - Always show looking up the element by `id` via `document.getElementById()` (never selecting internal custom element names with `querySelector("ui-...")`). Mention `await customElements.whenDefined(...)` when reading properties or calling `.api` right after page load.
   - Keep existing interactive JS `<Demo>` blocks here (as `###` subsections when paired with events or separate demos).
   - Document properties/methods and custom events in clear tables (with an intro sentence before each table), explicitly noting whether events bubble and whether they are cancelable.
7. **`## Accessibility` (required on every UI component page).** State the rendered native HTML elements or WAI-ARIA pattern, keyboard navigation (using `<kbd>`), focus management, ARIA attributes wired automatically, and what the developer must supply (such as `aria-label` on icon-only controls, unbound form controls or table toggles).
8. **`## Part classes` (when applicable).** Include whenever a Tag Helper accepts `class-names` (`*ClassNames` from `StellarAdmin.UI`). Open with one sentence naming the class and namespace, include any existing part-classes `<Demo>`, introduce a `Property | Target` table, and note inherited `FieldClassNames` properties (`Root`, `Label`, `Description`, `Error` and `Content`) with a link to `[Field part classes](field#part-classes)` when applicable.
9. **`## API Reference` (capital `R`).**
   - One `### \`<sa-...>\`` subsection per Tag Helper in the component.
   - Open each subsection with one sentence stating what HTML or custom element it renders and any forwarded attributes.
   - Always use `<TypeTable type={{ ... }} />` for Tag Helper attributes — never raw Markdown attribute tables.
   - **No Markdown backticks inside `<TypeTable>` strings.** `TypeTable` renders `description`, `type`, `typeDescription` and `default` as plain React nodes, not Markdown. Write plain text inside quoted strings (for example, `"The id of the <sa-popover> to open."`, not ``"The `id` of the `<sa-popover>` to open."``).
   - For Tag Helpers that render `<a>` with ASP.NET Core anchor routing attributes, add a `#### Routing attributes` subsection using `<include>./_shared/routing-attributes.mdx</include>`.
   - Omit `<TypeTable>` for childless/attribute-free wrapper Tag Helpers that add no custom attributes. One sentence describing what element they render is enough.
   - Verify every attribute name, C# type, enum value and default against the actual Tag Helper source in `src/StellarAdmin.UI/TagHelpers/`.

### Globally registered MDX components

`Demo`, `TypeTable`, `UiSdkComponent`, `WebComponent`, `Yes`, `No`, `ThemedImage` and `Screenshot` (along with Fumadocs' `Callout`) are registered globally in `../website/src/components/mdx.tsx`. Only `Tab` and `Tabs` from `"fumadocs-ui/components/tabs"` require explicit imports when used.
