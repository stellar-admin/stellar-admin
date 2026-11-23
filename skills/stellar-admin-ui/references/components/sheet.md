---
component: Sheet
tags: [sa-sheet, sa-sheet-close, sa-sheet-description, sa-sheet-footer, sa-sheet-header, sa-sheet-title, sa-sheet-trigger]
generated: true
---

# Sheet

Renders a panel that slides in from an edge of the screen.

<!-- structure:begin -->

## Required structure

The trigger button lives **outside** `<sa-sheet>` and points at it via `commandfor`. The sheet's own children are shallow — header (title + description), body content, and footer.

```
(a trigger <sa-button commandfor="…" command="show-modal">)   ← outside the sheet
sa-sheet
├── sa-sheet-header
│   ├── sa-sheet-title
│   └── sa-sheet-description
├── ... body content (e.g. sa-field-group)
└── sa-sheet-footer
    └── ... action buttons (sa-button commandfor="…" command="close")
```

<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-sheet>` | Renders a panel that slides in from an edge of the screen. |
| `<sa-sheet-close>` | Wraps a button inside a sheet that closes it. |
| `<sa-sheet-description>` | Renders the description of a sheet, shown below its title. |
| `<sa-sheet-footer>` | Renders the footer of a sheet. |
| `<sa-sheet-header>` | Renders the header of a sheet. |
| `<sa-sheet-title>` | Renders the title of a sheet as a heading. |
| `<sa-sheet-trigger>` | Wraps the button that opens a sheet. |

## Attributes

### `<sa-sheet>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `close-on-outside-press` | `bool` | `false` | `true`, `false` |
| `dismissible` | `bool` | `true` | `true`, `false` |
| `show-close-button` | `bool` | `true` | `true`, `false` |
| `side` | `SheetSide` | `Right` | `Top`, `Right`, `Bottom`, `Left` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-sheet-close>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `value` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-sheet-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | — | — |
| `shortcut` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Sheet/_Intro.cshtml`*

```razor
<div class="flex justify-center">
    <sa-sheet-trigger for="--sheet-intro">
        <sa-button variant="ButtonVariant.Outline">
            Open
        </sa-button>
    </sa-sheet-trigger>
</div>
<sa-sheet id="--sheet-intro">
    <sa-sheet-header>
        <sa-sheet-title>Edit traveller</sa-sheet-title>
        <sa-sheet-description>Update the traveller's details here. Click save when you're done.
        </sa-sheet-description>
    </sa-sheet-header>
    <sa-field-group class="grid gap-6 px-4">
        <sa-field>
            <sa-label for="--sheet-intro-name">Name</sa-label>
            <sa-input id="--sheet-intro-name" name="name" value="Ibn Battuta"/>
        </sa-field>
        <sa-field>
            <sa-label for="--sheet-intro-username">Username</sa-label>
            <sa-input id="--sheet-intro-username" name="username" value="@@ibnbattuta"/>
        </sa-field>
    </sa-field-group>
    <sa-sheet-footer>
        <sa-sheet-close>
            <sa-button variant="ButtonVariant.Outline">
                Cancel
            </sa-button>
        </sa-sheet-close>
        <sa-sheet-close>
            <sa-button>
                Save Changes
            </sa-button>
        </sa-sheet-close>
    </sa-sheet-footer>
</sa-sheet>
```

*From `Pages/Sheet/_Sides.cshtml`*

```razor
<div class="flex justify-center gap-2">
    <sa-sheet-trigger for="--sheet-sides-top">
        <sa-button variant="ButtonVariant.Outline">
            Top
        </sa-button>
    </sa-sheet-trigger>
    <sa-sheet-trigger for="--sheet-sides-right">
        <sa-button variant="ButtonVariant.Outline">
            Right
        </sa-button>
    </sa-sheet-trigger>
    <sa-sheet-trigger for="--sheet-sides-bottom">
        <sa-button variant="ButtonVariant.Outline">
            Bottom
        </sa-button>
    </sa-sheet-trigger>
    <sa-sheet-trigger for="--sheet-sides-left">
        <sa-button variant="ButtonVariant.Outline">
            Left
        </sa-button>
    </sa-sheet-trigger>
</div>
<sa-sheet id="--sheet-sides-top" side="SheetSide.Top" class="data-[side=top]:h-[50vh]">
    <div class="p-4">
        Open on the top
    </div>
</sa-sheet>
<sa-sheet id="--sheet-sides-right" side="SheetSide.Right">
    <div class="p-4">
        Open on the right
    </div>
</sa-sheet>
<sa-sheet id="--sheet-sides-bottom" side="SheetSide.Bottom" class="data-[side=bottom]:h-[50vh]">
    <div class="p-4">
        Open on the bottom
    </div>
</sa-sheet>
<sa-sheet id="--sheet-sides-left" side="SheetSide.Left">
    <div class="p-4">
        Open on the left
    </div>
</sa-sheet>
```
