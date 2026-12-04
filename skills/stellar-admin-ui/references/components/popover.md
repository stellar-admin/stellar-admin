---
component: Popover
tags: [sa-popover, sa-popover-arrow, sa-popover-close, sa-popover-content, sa-popover-description, sa-popover-header, sa-popover-shortcut, sa-popover-title, sa-popover-trigger]
generated: true
---

# Popover

Renders a floating panel of content anchored to its trigger.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-popover>` | Renders a floating panel of content anchored to its trigger. |
| `<sa-popover-arrow>` | Renders an arrow on a popover panel that points toward its trigger. |
| `<sa-popover-close>` | Wraps a button or link inside a popover that closes it. |
| `<sa-popover-content>` | Renders the floating panel that holds a popover's content. |
| `<sa-popover-description>` | Renders the description of a popover, below its title. |
| `<sa-popover-header>` | Renders the header of a popover, which usually holds its title and description. |
| `<sa-popover-shortcut>` | Renders the keyboard shortcut of a popover trigger, formatted for the user's platform. |
| `<sa-popover-title>` | Renders the title of a popover, which gives it its accessible name. |
| `<sa-popover-trigger>` | Wraps the button that opens and closes a popover. |

## Attributes

### `<sa-popover>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `close-delay` | `int` | — | — |
| `container` | `string` | — | — |
| `delay` | `int` | — | — |
| `dismissible` | `bool` | `true` | `true`, `false` |
| `modal` | `PopoverModal` | `NonModal` | `NonModal`, `TrapFocus`, `Modal` |
| `open` | `bool` | `false` | `true`, `false` |
| `open-on-hover` | `bool` | `false` | `true`, `false` |
| `presentation` | `PopoverPresentation` | `Popover` | `Popover`, `Sheet`, `Auto` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-popover-close>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-popover-content>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `align` | `PopoverAlign` | `Center` | `Start`, `Center`, `End` |
| `align-offset` | `int` | — | — |
| `anchor` | `string` | — | — |
| `arrow-padding` | `int` | — | — |
| `collision-padding` | `int` | — | — |
| `container` | `string` | — | — |
| `final-focus` | `string` | — | — |
| `initial-focus` | `string` | `auto` | — |
| `inline` | `bool` | `false` | `true`, `false` |
| `keep-mounted` | `bool` | `false` | `true`, `false` |
| `side` | `PopoverSide` | `Bottom` | `Top`, `Right`, `Bottom`, `Left` |
| `side-offset` | `int` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-popover-description>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `as-child` | `bool` | `false` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-popover-shortcut>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `shortcut` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-popover-title>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `as-child` | `bool` | `false` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-popover-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `focusable-when-disabled` | `bool` | `false` | `true`, `false` |
| `for` | `string` | — | — |
| `shortcut` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Popover/_Intro.cshtml`*

```razor
<sa-popover>
    <sa-popover-trigger>
        <sa-button variant="ButtonVariant.Outline">
            <sa-icon name="sliders-horizontal" class="text-muted-foreground"/>
            Configure View
        </sa-button>
    </sa-popover-trigger>
    <sa-popover-content>
        <div class="flex flex-col gap-y-3">
            <sa-field-set>
                <sa-field-legend variant="FieldLegendVariant.Label">Sort By</sa-field-legend>
                <sa-field-group data-slot="radio-group">
                    <sa-field orientation="FieldOrientation.Horizontal">
                        <sa-input type="radio" name="sort-by" value="departure" id="sort-departure" checked/>
                        <sa-field-label for="sort-departure" class="font-normal">
                            Departure Date
                        </sa-field-label>
                    </sa-field>
                    <sa-field orientation="FieldOrientation.Horizontal">
                        <sa-input type="radio" name="sort-by" value="posted" id="sort-posted"/>
                        <sa-field-label for="sort-posted" class="font-normal">
                            Date Posted
                        </sa-field-label>
                    </sa-field>
                </sa-field-group>
            </sa-field-set>
            <sa-separator orientation="SeparatorOrientation.Horizontal"/>
            <sa-field-set>
                <sa-field-legend variant="FieldLegendVariant.Label">View As</sa-field-legend>
                <sa-field-group data-slot="radio-group">
                    <sa-field orientation="FieldOrientation.Horizontal">
                        <sa-input type="radio" name="view-as" value="departure" id="view-list" checked/>
                        <sa-field-label for="view-list" class="font-normal">
                            List
                        </sa-field-label>
                    </sa-field>
                    <sa-field orientation="FieldOrientation.Horizontal">
                        <sa-input type="radio" name="view-as" value="posted" id="view-gallery"/>
                        <sa-field-label for="view-gallery" class="font-normal">
                            Gallery
                        </sa-field-label>
                    </sa-field>
                </sa-field-group>
            </sa-field-set>
        </div>
    </sa-popover-content>
</sa-popover>
```

*From `Pages/Popover/_Hover.cshtml`*

```razor
<p>While most tourists stick to the bustling markets of Marrakech, our resident history expert,
    <sa-popover-trigger for="popover-hover">
        <button type="button" class="underline decoration-dotted decoration-2 underline-offset-2 cursor-pointer">Ibn Battuta</button>
    </sa-popover-trigger>,
    suggests heading north to the ancient streets of Tangier to truly capture the spirit of the Maghreb
</p>
<sa-popover id="popover-hover" open-on-hover="true" delay="200" close-delay="150">
    <sa-popover-content>
        <div class="flex flex-col gap-3">
            <sa-avatar src="https://api.dicebear.com/9.x/adventurer-neutral/svg?seed=Brooklynn"/>
            <div>
                <sa-popover-title>Ibn Battuta</sa-popover-title>
                <div class="flex items-center gap-2">
                    <sa-popover-description>@@ibnbattuta</sa-popover-description>
                    <sa-badge>Follows you</sa-badge>
                </div>
            </div>
            <div class="flex items-center gap-4">
                <p><span class="font-medium">655</span> following</p>
                <p><span class="font-medium">100.3k</span> followers</p>
            </div>
            <div class="flex gap-2">
                <sa-button variant="ButtonVariant.Secondary" class="flex-1">
                    <sa-icon name="check"/>
                    Following
                </sa-button>
                <sa-button class="flex-1">
                    <sa-icon name="mail"/>
                    Message
                </sa-button>
            </div>
        </div>
    </sa-popover-content>
</sa-popover>
```

*From `Pages/Popover/_JsApi.cshtml`*

```razor
<sa-stack align="StackAlign.Center">
    <sa-group>
        <sa-button variant="ButtonVariant.Outline" id="popover-js-api-button-open">
            Open
        </sa-button>
        <sa-button variant="ButtonVariant.Outline" id="popover-js-api-button-close">
            Close
        </sa-button>
        <sa-button variant="ButtonVariant.Outline" id="popover-js-api-button-toggle">
            Toggle
        </sa-button>
    </sa-group>
    <sa-avatar src="/avatars/avatar-1.jpg" id="popover-js-api-avatar"/>
</sa-stack>
<sa-popover id="popover-js-api" dismissible="false">
    <sa-popover-content anchor="#popover-js-api-avatar">
        <sa-stack>
            <sa-skeleton class="h-4 w-[250px]"/>
            <sa-skeleton class="h-4 w-[250px]"/>
        </sa-stack>
    </sa-popover-content>
</sa-popover>
<script>
    const apiPopover = document.getElementById('popover-js-api');
    const apiPopoverButtonOpen = document.getElementById('popover-js-api-button-open');
    const apiPopoverButtonClose = document.getElementById('popover-js-api-button-close');
    const apiPopoverButtonToggle = document.getElementById('popover-js-api-button-toggle');

    apiPopoverButtonOpen.addEventListener('click', () => {
        apiPopover.api.open();
    });
    apiPopoverButtonClose.addEventListener('click', () => {
        apiPopover.api.close();
    });
    apiPopoverButtonToggle.addEventListener('click', () => {
        apiPopover.api.toggle();
    });
</script>
```
