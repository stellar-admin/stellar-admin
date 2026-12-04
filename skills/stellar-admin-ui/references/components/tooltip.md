---
component: Tooltip
tags: [sa-tooltip, sa-tooltip-arrow, sa-tooltip-content, sa-tooltip-shortcut, sa-tooltip-trigger]
generated: true
---

# Tooltip

Renders a small hint that appears when the pointer rests on or keyboard focus reaches its trigger.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-tooltip>` | Renders a small hint that appears when the pointer rests on or keyboard focus reaches its trigger. |
| `<sa-tooltip-arrow>` | Renders an arrow on a tooltip that points toward its trigger. |
| `<sa-tooltip-content>` | Renders the floating panel that holds a tooltip's hint. |
| `<sa-tooltip-shortcut>` | Renders a tooltip's keyboard shortcut hint, formatted for the user's platform. |
| `<sa-tooltip-trigger>` | Wraps the element that shows a tooltip on hover and keyboard focus. |

## Attributes

### `<sa-tooltip>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `close-delay` | `int` | — | — |
| `close-on-press` | `bool` | `true` | `true`, `false` |
| `container` | `string` | — | — |
| `delay` | `int` | — | — |
| `disabled` | `bool` | `false` | `true`, `false` |
| `open` | `bool` | `false` | `true`, `false` |
| `shortcut` | `string` | — | — |
| `toggleable` | `bool` | `false` | `true`, `false` |
| `type` | `TooltipType` | — | `Label`, `Description` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-tooltip-content>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `align` | `TooltipAlign` | `Center` | `Start`, `Center`, `End` |
| `align-offset` | `int` | — | — |
| `anchor` | `string` | — | — |
| `arrow-padding` | `int` | — | — |
| `collision-padding` | `int` | — | — |
| `container` | `string` | — | — |
| `side` | `TooltipSide` | `Top` | `Top`, `Right`, `Bottom`, `Left` |
| `side-offset` | `int` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-tooltip-shortcut>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `shortcut` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-tooltip-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Tooltip/_Intro.cshtml`*

```razor
<sa-tooltip>
    <sa-tooltip-trigger>
        <sa-button variant="ButtonVariant.Outline">
            <sa-icon name="calendar-plus"/>
            Add to Calendar
        </sa-button>
    </sa-tooltip-trigger>
    <sa-tooltip-content>
        Save your flight or hotel dates to your calendar.
    </sa-tooltip-content>
</sa-tooltip>
```

*From `Pages/Tooltip/_Position.cshtml`*

```razor
<div class="grid grid-cols-2 gap-4">
    <sa-tooltip>
        <sa-tooltip-trigger>
            <sa-button variant="ButtonVariant.Outline" class="size-30">
                Top<br/>Start
            </sa-button>
        </sa-tooltip-trigger>
        <sa-tooltip-content side="TooltipSide.Top" align="TooltipAlign.Start">
            Above the trigger, lined up with its start edge
        </sa-tooltip-content>
    </sa-tooltip>
    <sa-tooltip>
        <sa-tooltip-trigger>
            <sa-button variant="ButtonVariant.Outline" class="size-30">
                Right<br/>Center
            </sa-button>
        </sa-tooltip-trigger>
        <sa-tooltip-content side="TooltipSide.Right" align="TooltipAlign.Center">
            To the right of the trigger, centered
        </sa-tooltip-content>
    </sa-tooltip>
    <sa-tooltip>
        <sa-tooltip-trigger>
            <sa-button variant="ButtonVariant.Outline" class="size-30">
                Left<br/>End
            </sa-button>
        </sa-tooltip-trigger>
        <sa-tooltip-content side="TooltipSide.Left" align="TooltipAlign.End">
            To the left of the trigger, lined up with its bottom edge
        </sa-tooltip-content>
    </sa-tooltip>
    <sa-tooltip>
        <sa-tooltip-trigger>
            <sa-button variant="ButtonVariant.Outline" class="size-30">
                Bottom<br/>End
            </sa-button>
        </sa-tooltip-trigger>
        <sa-tooltip-content side="TooltipSide.Bottom" align="TooltipAlign.End">
            Below the trigger, lined up with its end edge
        </sa-tooltip-content>
    </sa-tooltip>
</div>
```

*From `Pages/Tooltip/_Shortcut.cshtml`*

```razor
<sa-group>
    <sa-tooltip shortcut="mod+s">
        <sa-tooltip-trigger>
            <sa-button variant="ButtonVariant.Outline" size="ButtonSize.IconSmall" aria-label="Save">
                <sa-icon name="save"/>
            </sa-button>
        </sa-tooltip-trigger>
        <sa-tooltip-content>
            Save
            <sa-tooltip-shortcut/>
        </sa-tooltip-content>
    </sa-tooltip>
    <sa-tooltip shortcut="mod+shift+e">
        <sa-tooltip-trigger>
            <sa-button variant="ButtonVariant.Outline">Share</sa-button>
        </sa-tooltip-trigger>
        <sa-tooltip-content>
            Share with your team
            <sa-tooltip-shortcut/>
        </sa-tooltip-content>
    </sa-tooltip>
</sa-group>
```
