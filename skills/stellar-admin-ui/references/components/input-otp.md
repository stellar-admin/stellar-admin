---
component: InputOtp
tags: [sa-input-otp, sa-input-otp-group, sa-input-otp-separator, sa-input-otp-slot]
generated: true
---

# InputOtp

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-input-otp>` | Renders a one-time code input with a slot for each character. |
| `<sa-input-otp-group>` | Renders a group of slots in an `<sa-input-otp>`. |
| `<sa-input-otp-separator>` | Renders a separator between groups of slots in an `<sa-input-otp>`. |
| `<sa-input-otp-slot>` | Renders a slot that shows one character of the code in an `<sa-input-otp>`. |

## Attributes

### `<sa-input-otp>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `maxlength` | `int` | — | — |
| `pattern` | `string` | `digits` | — |
| `groups` | `string` | — | — |
| `inputmode` | `string` | — | — |
| `disabled` | `bool` | `false` | `true`, `false` |
| `readonly` | `bool` | `false` | `true`, `false` |
| `aria-invalid` | `bool` | — | `true`, `false` |
| `value` | `string` | — | — |
| `form` | `string` | — | — |
| `class-names` | `InputOtpClassNames` | — | — |

Also accepts `<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).

Also accepts implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).

### `<sa-input-otp-slot>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `index` | `int` | — | — |

## Examples

*From `Pages/InputOtp/_Intro.cshtml`*

```razor
<sa-input-otp maxlength="6"/>
```

*From `Pages/InputOtp/_Composition.cshtml`*

```razor
<sa-input-otp maxlength="6">
    <sa-input-otp-group>
        <sa-input-otp-slot/>
        <sa-input-otp-slot/>
        <sa-input-otp-slot/>
    </sa-input-otp-group>
    <sa-input-otp-separator/>
    <sa-input-otp-group>
        <sa-input-otp-slot/>
        <sa-input-otp-slot/>
        <sa-input-otp-slot/>
    </sa-input-otp-group>
</sa-input-otp>
```

*From `Pages/InputOtp/_ModelBinding.cshtml`*

```razor
<sa-input-otp asp-for="OneTimePassword" groups="3,3"/>
```
