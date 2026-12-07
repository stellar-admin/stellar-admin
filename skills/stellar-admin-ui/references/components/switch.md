---
component: Switch
tags: [sa-switch]
generated: true
---

# Switch

Renders a control that switches between on and off.

## Attributes

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `form` | `string` | — | — |
| `size` | `SwitchSize` | `Default` | `Default`, `Small` |
| `value` | `string` | — | — |
| `class-names` | `SwitchClassNames` | — | — |

Also accepts `<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).

Also accepts implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

## Examples

*From `Pages/Switch/_Intro.cshtml`*

```razor
<sa-field orientation="FieldOrientation.Horizontal">
    <sa-switch id="intro-notifications" checked/>
    <sa-field-content>
        <sa-field-label for="intro-notifications">Flight alerts</sa-field-label>
        <sa-field-description>
            Receive an email when a flight on your itinerary changes.
        </sa-field-description>
    </sa-field-content>
</sa-field>
```

*From `Pages/Switch/_ModelBinding.cshtml`*

```razor
<sa-switch asp-for="EmailNotifications"/>
```
