---
component: NativeSelect
tags: [sa-native-select]
generated: true
---

# NativeSelect

Renders a styled native `<select>` for choosing an option.

## Attributes

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `asp-items` | `IEnumerable<SelectListItem>` | — | — |
| `size` | `NativeSelectSize` | `Default` | `Default`, `Small` |
| `class-names` | `NativeSelectClassNames` | — | — |

Also accepts `<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).

Also accepts implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

## Examples

*From `Pages/NativeSelect/_Intro.cshtml`*

```razor
<sa-native-select>
    <option value="">-- Select cabin class --</option>
    <option value="economy">Economy</option>
    <option value="premium-economy">Premium Economy</option>
    <option value="business">Business</option>
    <option value="first">First</option>
</sa-native-select>
```

*From `Pages/NativeSelect/_ModelBinding.cshtml`*

```razor
<sa-native-select asp-for="CabinClass" asp-items="@Html.GetEnumSelectList<CabinClass>()">
</sa-native-select>
```

*From `Pages/NativeSelect/_Groups.cshtml`*

```razor
<sa-native-select>
    <option value="">-- Select your program --</option>
    <optgroup label="Star Alliance">
        <option value="united">United MileagePlus</option>
        <option value="lufthansa">Lufthansa Miles & More</option>
        <option value="air-canada">Air Canada Aeroplan</option>
        <option value="ana">ANA Mileage Club</option>
        <option value="singapore">Singapore Airlines KrisFlyer</option>
    </optgroup>
    <optgroup label="Oneworld">
        <option value="american">American Airlines AAdvantage</option>
        <option value="british">British Airways Executive Club</option>
        <option value="cathay">Cathay Pacific Asia Miles</option>
        <option value="qantas">Qantas Frequent Flyer</option>
        <option value="qatar">Qatar Airways Privilege Club</option>
    </optgroup>
    <optgroup label="SkyTeam">
        <option value="delta">Delta SkyMiles</option>
        <option value="air-france">Air France-KLM Flying Blue</option>
        <option value="korean">Korean Air SKYPASS</option>
        <option value="aeromexico">Aeromexico Club Premier</option>
        <option value="virgin-atlantic">Virgin Atlantic Flying Club</option>
    </optgroup>
    <optgroup label="Other Partners">
        <option value="emirates">Emirates Skywards</option>
        <option value="etihad">Etihad Guest</option>
        <option value="jetblue">JetBlue TrueBlue</option>
    </optgroup>
</sa-native-select>
```
