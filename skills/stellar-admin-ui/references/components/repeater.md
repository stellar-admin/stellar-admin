---
component: Repeater
tags: [sa-repeater, sa-repeater-column]
generated: true
---

# Repeater

Renders a composable editor for a repeating list of structured items.

<!-- structure:begin -->
## Composition and behavior

`<sa-repeater>` edits an array or list of structured objects bound with `asp-for` (`List<T>`, `T[]`, `ICollection<T>`, `IEnumerable<T>`). Inside the repeater body, bind each child input to `@Html.RepeaterItem<T>().Property` so StellarAdmin scopes `ViewData.TemplateInfo.HtmlFieldPrefix` to `Prefix[i]` for every row and `Prefix[__index__]` for the hidden `<template>` cloned on the client. Alternatively, pass `item-partial="_MyItem"` to render a partial view per item instead of inline markup.

The default `layout="RepeaterLayout.Table"` requires `<sa-repeater-column>` children (any other direct child throws) and renders a table with column headers and inline cell inputs. `RepeaterLayout.Cards` renders each item as a standalone card, and `RepeaterLayout.Stacked` renders rows inside one bordered container with hairlines and an attached footer; neither layout allows `<sa-repeater-column>` children. `item-label` names each row header in `Cards` and `Stacked` layouts (for example, `Leg 1`).

`sortable="true"` adds a drag handle and `Alt`+Up/Down keyboard reordering; `numbered="true"` adds row numbers; `duplicatable="true"` adds a row duplicate action. `min-items` and `max-items` default from `[MinLength]`, `[MaxLength]`, or `[Length]` attributes on the bound property; with a maximum, the footer shows a count (for example, `2 / 6`) and disables adding when full. A hidden `__sa_collection.<Prefix>` marker lets removing every row bind as an empty collection instead of `null`. On the client, adding, duplicating, removing, or reordering rows automatically reindexes `name`, `id`, `for`, `data-valmsg-for`, and hidden `__Invariant` input values. `readonly="true"` hides mutation controls and the `<template>` while still posting existing rows; `disabled="true"` wraps the control in a disabled `<fieldset>` so nothing posts.
<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-repeater>` | Renders a composable editor for a repeating list of structured items. |
| `<sa-repeater-column>` | Defines a column inside a `<sa-repeater>` using the table layout. |

## Attributes

### `<sa-repeater>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `add-text` | `string` | — | — |
| `disabled` | `bool` | `false` | `true`, `false` |
| `duplicatable` | `bool` | `false` | `true`, `false` |
| `empty-text` | `string` | — | — |
| `item-label` | `string` | — | — |
| `item-partial` | `string` | — | — |
| `layout` | `RepeaterLayout` | — | `Table`, `Cards`, `Stacked` |
| `max-items` | `int` | — | — |
| `min-items` | `int` | — | — |
| `new-item` | `object` | — | — |
| `numbered` | `bool` | `false` | `true`, `false` |
| `readonly` | `bool` | `false` | `true`, `false` |
| `sortable` | `bool` | `false` | `true`, `false` |
| `texts` | `RepeaterTexts` | — | — |
| `class-names` | `RepeaterClassNames` | — | — |

Also accepts `<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).

Also accepts implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-repeater-column>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `align` | `RepeaterColumnAlign` | `Start` | `Start`, `End` |
| `title` | `string` | — | — |

## Examples

*From `Pages/Repeater/_Intro.cshtml`*

```razor
<sa-repeater asp-for="Options"
             sortable="true"
             numbered="true"
             duplicatable="true"
             add-text="Add option"
             empty-text="No pricing options yet."
             new-item="@(new Index.PricingOptionItem { Pieces = 1, WeightKg = 23, Currency = "AUD" })">
    <sa-repeater-column title="Pieces" align="RepeaterColumnAlign.End" class="w-24">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().Pieces" type="number" min="1" max="10" />
    </sa-repeater-column>
    <sa-repeater-column title="Weight (kg)" align="RepeaterColumnAlign.End" class="w-28">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().WeightKg" type="number" min="1" max="50" />
    </sa-repeater-column>
    <sa-repeater-column title="Amount" align="RepeaterColumnAlign.End" class="w-32">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().Amount" type="number" step="0.01" placeholder="0.00" />
    </sa-repeater-column>
    <sa-repeater-column title="Currency" class="w-28">
        <sa-native-select asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().Currency">
            <option value="AUD">AUD</option>
            <option value="USD">USD</option>
            <option value="EUR">EUR</option>
            <option value="GBP">GBP</option>
        </sa-native-select>
    </sa-repeater-column>
    <sa-repeater-column title="Name (optional)">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().Name" placeholder="Standard checked bag" />
    </sa-repeater-column>
</sa-repeater>
```

*From `Pages/Repeater/_Cards.cshtml`*

```razor
<sa-repeater asp-for="Legs"
             layout="RepeaterLayout.Cards"
             item-label="Leg"
             sortable="true"
             numbered="true"
             duplicatable="true"
             add-text="Add flight leg"
             empty-text="No flight legs added yet."
             new-item="@(new Index.FlightLegItem { Cabin = "Economy" })">
    <div class="grid grid-cols-1 gap-3 sm:grid-cols-4">
        <sa-input asp-for="@Html.RepeaterItem<Index.FlightLegItem>().Origin" placeholder="SYD" />
        <sa-input asp-for="@Html.RepeaterItem<Index.FlightLegItem>().Destination" placeholder="LHR" />
        <sa-input asp-for="@Html.RepeaterItem<Index.FlightLegItem>().FlightNumber" placeholder="QF1" />
        <sa-native-select asp-for="@Html.RepeaterItem<Index.FlightLegItem>().Cabin">
            <option value="Economy">Economy</option>
            <option value="Premium Economy">Premium Economy</option>
            <option value="Business">Business</option>
            <option value="First">First</option>
        </sa-native-select>
        <div class="sm:col-span-4">
            <sa-input asp-for="@Html.RepeaterItem<Index.FlightLegItem>().Notes" placeholder="Optional passenger or seat notes" />
        </div>
    </div>
</sa-repeater>
```

*From `Pages/Repeater/_Stacked.cshtml`*

```razor
<sa-repeater asp-for="Contacts"
             layout="RepeaterLayout.Stacked"
             item-label="Contact"
             sortable="true"
             numbered="true"
             duplicatable="true"
             add-text="Add contact"
             empty-text="No emergency contacts added.">
    <div class="grid grid-cols-1 gap-3 sm:grid-cols-3">
        <sa-input asp-for="@Html.RepeaterItem<Index.ContactItem>().FullName" placeholder="Full name" />
        <sa-input asp-for="@Html.RepeaterItem<Index.ContactItem>().Relationship" placeholder="Relationship" />
        <sa-input asp-for="@Html.RepeaterItem<Index.ContactItem>().Phone" type="tel" placeholder="+61 400 000 000" />
    </div>
</sa-repeater>
```

*From `Pages/Repeater/_Validation.cshtml`*

```razor
<sa-repeater asp-for="Options"
             numbered="true"
             duplicatable="true"
             add-text="Add option">
    <sa-repeater-column title="Pieces" align="RepeaterColumnAlign.End" class="w-24">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().Pieces" type="number" min="1" max="10" />
    </sa-repeater-column>
    <sa-repeater-column title="Weight (kg)" align="RepeaterColumnAlign.End" class="w-28">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().WeightKg" type="number" min="1" max="50" />
    </sa-repeater-column>
    <sa-repeater-column title="Amount" align="RepeaterColumnAlign.End" class="w-32">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().Amount" type="number" step="0.01" placeholder="0.00" />
    </sa-repeater-column>
    <sa-repeater-column title="Currency" class="w-24">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().Currency" maxlength="3" placeholder="AUD" />
    </sa-repeater-column>
    <sa-repeater-column title="Name (optional)">
        <sa-input asp-for="@Html.RepeaterItem<Index.PricingOptionItem>().Name" placeholder="Standard checked bag" />
    </sa-repeater-column>
</sa-repeater>
```
