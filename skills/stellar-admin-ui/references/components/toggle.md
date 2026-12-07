---
component: Toggle
tags: [sa-toggle]
generated: true
---

# Toggle

Renders a button that can be pressed on or off.

## Attributes

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `form` | `string` | — | — |
| `variant` | `ToggleVariant` | `Default` | `Default`, `Outline` |
| `size` | `ToggleSize` | `Default` | `Default`, `Small`, `Large` |
| `value` | `string` | — | — |
| `class-names` | `ToggleClassNames` | — | — |

Also accepts `<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).

Also accepts implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

## Examples

*From `Pages/Toggle/_Intro.cshtml`*

```razor
<sa-toggle aria-label="Save to wishlist">
    <sa-icon name="heart"/>
</sa-toggle>
```

*From `Pages/Toggle/_WithText.cshtml`*

```razor
<sa-toggle variant="ToggleVariant.Outline" aria-label="Free Wi-Fi">
    <sa-icon name="wifi"/>
    Free Wi-Fi
</sa-toggle>
```
