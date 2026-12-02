---
component: Sheet
tags: [sa-sheet, sa-sheet-close, sa-sheet-content, sa-sheet-description, sa-sheet-footer, sa-sheet-header, sa-sheet-title, sa-sheet-trigger]
generated: true
---

# Sheet

Renders a panel that slides in from an edge of the screen.

<!-- structure:begin -->

## Required structure

`<sa-sheet>` holds the trigger and the content. The trigger wraps a single button; a trigger elsewhere on the page names the sheet with `for="<sheet-id>"`. `side` and `show-close-button` go on `<sa-sheet-content>`.

```
sa-sheet
├── sa-sheet-trigger                (or elsewhere with for="<sheet-id>")
│   └── sa-button
└── sa-sheet-content                (side, show-close-button)
    ├── sa-sheet-header
    │   ├── sa-sheet-title
    │   └── sa-sheet-description    (optional)
    ├── ... body content (e.g. sa-field-group)
    └── sa-sheet-footer             (optional)
        └── sa-sheet-close
            └── sa-button
```

<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-sheet>` | Renders a panel that slides in from an edge of the screen. |
| `<sa-sheet-close>` | Wraps a button inside a sheet that closes it. |
| `<sa-sheet-content>` | Renders the panel of a sheet, which holds its header, content and footer. |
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
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-sheet-close>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `value` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-sheet-content>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `show-close-button` | `bool` | `true` | `true`, `false` |
| `side` | `SheetSide` | `Right` | `Top`, `Right`, `Bottom`, `Left` |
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
    <sa-sheet>
        <sa-sheet-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Open
            </sa-button>
        </sa-sheet-trigger>
        <sa-sheet-content>
            <sa-sheet-header>
                <sa-sheet-title>Edit traveller</sa-sheet-title>
                <sa-sheet-description>Update the traveller's details here. Click save when you're done.</sa-sheet-description>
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
        </sa-sheet-content>
    </sa-sheet>
</div>
```

*From `Pages/Sheet/_Sides.cshtml`*

```razor
<sa-group justify="GroupJustify.Center">
    <sa-sheet>
        <sa-sheet-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Top
            </sa-button>
        </sa-sheet-trigger>
        <sa-sheet-content side="SheetSide.Top" class="h-[50vh]">
            <div class="p-4">
                Open on the top
            </div>
        </sa-sheet-content>
    </sa-sheet>
    <sa-sheet>
        <sa-sheet-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Right
            </sa-button>
        </sa-sheet-trigger>
        <sa-sheet-content side="SheetSide.Right">
            <div class="p-4">
                Open on the right
            </div>
        </sa-sheet-content>
    </sa-sheet>
    <sa-sheet>
        <sa-sheet-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Bottom
            </sa-button>
        </sa-sheet-trigger>
        <sa-sheet-content side="SheetSide.Bottom" class="h-[50vh]">
            <div class="p-4">
                Open on the bottom
            </div>
        </sa-sheet-content>
    </sa-sheet>
    <sa-sheet>
        <sa-sheet-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Left
            </sa-button>
        </sa-sheet-trigger>
        <sa-sheet-content side="SheetSide.Left">
            <div class="p-4">
                Open on the left
            </div>
        </sa-sheet-content>
    </sa-sheet>
</sa-group>
```
