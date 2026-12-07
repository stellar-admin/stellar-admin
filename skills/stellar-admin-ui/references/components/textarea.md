---
component: Textarea
tags: [sa-textarea]
generated: true
---

# Textarea

Renders a multi-line text input that grows with its content.

## Attributes

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `class-names` | `TextareaClassNames` | — | — |

Also accepts `<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).

Also accepts implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).

## Examples

*From `Pages/Textarea/_Intro.cshtml`*

```razor
<sa-field>
    <sa-field-label>Describe your experience</sa-field-label>
    <sa-textarea
        placeholder="The view from the balcony was breathtaking, but the breakfast service was a bit slow..."/>
    <sa-field-description>
        Your feedback helps other travelers make better choices. Be as descriptive as possible!
    </sa-field-description>
</sa-field>
```

*From `Pages/Textarea/_ModelBinding.cshtml`*

```razor
<sa-textarea asp-for="Review"/>
```
