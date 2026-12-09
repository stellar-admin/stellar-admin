---
component: Select
tags: [sa-select, sa-select-arrow, sa-select-clear, sa-select-content, sa-select-empty, sa-select-group, sa-select-input, sa-select-item, sa-select-item-icon, sa-select-item-text, sa-select-list, sa-select-select-all, sa-select-separator, sa-select-status, sa-select-trigger, sa-select-value, sa-select-value-icon]
generated: true
---

# Select

Renders a composable custom select for choosing one or more options from a popup list.

<!-- structure:begin -->
## Composition and behavior

Use shorthand mode by setting `asp-items` on `<sa-select>` (optionally with `clearable="true"` and `clear-label`) to generate the trigger and popup automatically, or compose `<sa-select-trigger>` and `<sa-select-content>` with `<sa-select-item>`, `<sa-select-group>`, `<sa-select-separator>`, `<sa-select-input>`, `<sa-select-empty>`, `<sa-select-list>`, `<sa-select-select-all>`, and `<sa-select-status>`.

Place `<sa-select-clear>` as a direct child of `<sa-select>` beside `<sa-select-trigger>`, never inside the trigger button.

`multiple` defaults to `true` when `asp-for` binds to a collection property and `false` otherwise. For an unbound multi-select, set `multiple="true"` and pass comma-separated values to `value`.

`presentation` defaults to `SelectPresentation.Popover`, and also supports `SelectPresentation.Sheet` (bottom sheet) and `SelectPresentation.Auto` (bottom sheet on small touch screens, popover elsewhere). Listen for `valuechange` on `<sa-select>` and read `event.detail.value`.
<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-select>` | Renders a composable custom select for choosing one or more options from a popup list. |
| `<sa-select-arrow>` | Renders an arrow on a select's popup that points toward its trigger. |
| `<sa-select-clear>` | Renders a button beside a select trigger that clears the current selection. |
| `<sa-select-content>` | Renders the popup panel that holds a select's options. |
| `<sa-select-empty>` | Renders the message a searchable select shows when no items match the search. |
| `<sa-select-group>` | Groups related options inside a select's popup. |
| `<sa-select-input>` | Renders the search input inside a searchable select's popup. |
| `<sa-select-item>` | Renders an option inside a select's popup list. |
| `<sa-select-item-icon>` | Renders the leading icon of a select option without affecting its accessible name, typeahead, or search text. |
| `<sa-select-item-text>` | Renders the text of a select option and highlights the portion matched by a search. |
| `<sa-select-list>` | Renders the scrollable list of items inside a select's popup. |
| `<sa-select-select-all>` | Renders an option in a multi-select that selects or clears every enabled item in its scope. |
| `<sa-select-separator>` | Renders a visual divider between options or groups in a select's popup. |
| `<sa-select-status>` | Renders a live status line inside a select's popup for loading, error, or result counts. |
| `<sa-select-trigger>` | Renders the button that opens and closes a select's popup list. |
| `<sa-select-value>` | Renders the selected option's label, or the placeholder, inside a select trigger. |
| `<sa-select-value-icon>` | Displays the selected option's icon inside a select trigger. |

## Attributes

### `<sa-select>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `auto-complete` | `string` | — | — |
| `clearable` | `bool` | `false` | `true`, `false` |
| `clear-label` | `string` | `Clear selection` | — |
| `container` | `string` | — | — |
| `disabled` | `bool` | `false` | `true`, `false` |
| `dismissible` | `bool` | `true` | `true`, `false` |
| `filter` | `SelectFilter` | `Contains` | `Contains`, `StartsWith`, `None` |
| `form` | `string` | — | — |
| `asp-items` | `IEnumerable<SelectListItem>` | — | — |
| `loop` | `bool` | `true` | `true`, `false` |
| `modal` | `SelectModal` | `Pointer` | `Pointer`, `Modal`, `NonModal` |
| `multiple` | `bool` | — | `true`, `false` |
| `open` | `bool` | `false` | `true`, `false` |
| `placeholder` | `string` | — | — |
| `presentation` | `SelectPresentation` | `Popover` | `Popover`, `Sheet`, `Auto` |
| `readonly` | `bool` | `false` | `true`, `false` |
| `required` | `bool` | `false` | `true`, `false` |
| `size` | `SelectSize` | `Default` | `Default`, `Small` |
| `status` | `SelectStatus` | `Idle` | `Idle`, `Loading`, `Error` |
| `value` | `string` | — | — |
| `virtual-focus` | `bool` | `false` | `true`, `false` |
| `class-names` | `SelectClassNames` | — | — |

Also accepts `<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).

Also accepts implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-select-clear>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `keep-mounted` | `bool` | `false` | `true`, `false` |
| `size` | `SelectSize` | — | `Default`, `Small` |

### `<sa-select-content>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `align` | `SelectAlign` | `Start` | `Start`, `Center`, `End` |
| `align-item-with-trigger` | `bool` | `false` | `true`, `false` |
| `align-offset` | `int` | `0` | — |
| `anchor` | `string` | — | — |
| `arrow-padding` | `int` | `6` | — |
| `collision-padding` | `int` | `8` | — |
| `container` | `string` | — | — |
| `keep-mounted` | `bool` | `false` | `true`, `false` |
| `side` | `SelectSide` | `Bottom` | `Top`, `Bottom`, `Left`, `Right`, `Start`, `End` |
| `side-offset` | `int` | `4` | — |

### `<sa-select-group>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `title` | `string` | — | — |

### `<sa-select-item>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `index` | `int` | — | — |
| `label` | `string` | — | — |
| `value` | `string` | — | — |

### `<sa-select-item-icon>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `mirror` | `bool` | `false` | `true`, `false` |

### `<sa-select-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `for` | `string` | — | — |
| `size` | `SelectSize` | — | `Default`, `Small` |

### `<sa-select-value>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `max-labels` | `int` | — | — |
| `placeholder` | `string` | — | — |

## Examples

*From `Pages/Select/_Intro.cshtml`*

```razor
<sa-select id="select-intro" placeholder="Select cabin class" class="w-56">
    <sa-select-trigger />
    <sa-select-content>
        <sa-select-item value="economy">Economy</sa-select-item>
        <sa-select-item value="premium-economy">Premium Economy</sa-select-item>
        <sa-select-item value="business">Business</sa-select-item>
        <sa-select-item value="first">First Class</sa-select-item>
    </sa-select-content>
</sa-select>
```

*From `Pages/Select/_ModelBinding.cshtml`*

```razor
<sa-select asp-for="CabinClass" asp-items="@Html.GetEnumSelectList<CabinClass>()" placeholder="Select cabin class" />
```

*From `Pages/Select/_Groups.cshtml`*

```razor
<sa-select placeholder="Select a destination" class="w-60">
    <sa-select-trigger />
    <sa-select-content>
        <sa-select-group title="Europe">
            <sa-select-item value="paris">Paris</sa-select-item>
            <sa-select-item value="lisbon">Lisbon</sa-select-item>
            <sa-select-item value="rome">Rome</sa-select-item>
        </sa-select-group>
        <sa-select-separator />
        <sa-select-group title="Asia Pacific">
            <sa-select-item value="tokyo">Tokyo</sa-select-item>
            <sa-select-item value="kyoto">Kyoto</sa-select-item>
            <sa-select-item value="sydney">Sydney</sa-select-item>
        </sa-select-group>
    </sa-select-content>
</sa-select>
```

*From `Pages/Select/_Icons.cshtml`*

```razor
<sa-select value="flight" label="Transport">
    <sa-select-trigger>
        <sa-select-value-icon />
        <sa-select-value />
    </sa-select-trigger>
    <sa-select-content>
        <sa-select-item value="flight">
            <sa-select-item-icon><sa-icon name="plane" /></sa-select-item-icon>
            Flight
        </sa-select-item>
        <sa-select-item value="train">
            <sa-select-item-icon><sa-icon name="train-front" /></sa-select-item-icon>
            Train
        </sa-select-item>
        <sa-select-item value="car">
            <sa-select-item-icon><sa-icon name="car" /></sa-select-item-icon>
            Rental car
        </sa-select-item>
    </sa-select-content>
</sa-select>
```

*From `Pages/Select/_Search.cshtml`*

```razor
<sa-select id="select-search" label="Country" placeholder="Select a country">
    <sa-select-trigger />
    <sa-select-content>
        <sa-select-input placeholder="Search countries..." aria-label="Search countries" />
        <sa-select-empty>No countries found.</sa-select-empty>
        <sa-select-list>
            <sa-select-group title="Americas">
                <sa-select-item value="br" label="Brazil"><sa-select-item-text>Brazil</sa-select-item-text></sa-select-item>
                <sa-select-item value="ca" label="Canada"><sa-select-item-text>Canada</sa-select-item-text></sa-select-item>
                <sa-select-item value="mx" label="Mexico"><sa-select-item-text>Mexico</sa-select-item-text></sa-select-item>
            </sa-select-group>
            <sa-select-group title="Europe">
                <sa-select-item value="fr" label="France"><sa-select-item-text>France</sa-select-item-text></sa-select-item>
                <sa-select-item value="de" label="Germany"><sa-select-item-text>Germany</sa-select-item-text></sa-select-item>
                <sa-select-item value="es" label="Spain"><sa-select-item-text>Spain</sa-select-item-text></sa-select-item>
            </sa-select-group>
            <sa-select-group title="Asia Pacific">
                <sa-select-item value="au" label="Australia"><sa-select-item-text>Australia</sa-select-item-text></sa-select-item>
                <sa-select-item value="jp" label="Japan"><sa-select-item-text>Japan</sa-select-item-text></sa-select-item>
                <sa-select-item value="sg" label="Singapore"><sa-select-item-text>Singapore</sa-select-item-text></sa-select-item>
            </sa-select-group>
        </sa-select-list>
    </sa-select-content>
</sa-select>
```

*From `Pages/Select/_Clearable.cshtml`*

```razor
<sa-select id="select-clearable" value="business" label="Cabin class" placeholder="Any cabin">
    <sa-select-trigger />
    <sa-select-clear aria-label="Clear cabin class" />
    <sa-select-content>
        <sa-select-item value="economy">Economy</sa-select-item>
        <sa-select-item value="premium-economy">Premium Economy</sa-select-item>
        <sa-select-item value="business">Business</sa-select-item>
        <sa-select-item value="first">First Class</sa-select-item>
    </sa-select-content>
</sa-select>
```

*From `Pages/Select/_Multiple.cshtml`*

```razor
<sa-select id="select-multiple" multiple="true" value="en, ja" label="Languages" placeholder="Select languages">
    <sa-select-trigger>
        <sa-select-value max-labels="2" />
    </sa-select-trigger>
    <sa-select-content>
        <sa-select-select-all>Select all</sa-select-select-all>
        <sa-select-separator />
        <sa-select-item value="en">English</sa-select-item>
        <sa-select-item value="fr">French</sa-select-item>
        <sa-select-item value="de">German</sa-select-item>
        <sa-select-item value="ja">Japanese</sa-select-item>
        <sa-select-item value="es">Spanish</sa-select-item>
    </sa-select-content>
</sa-select>
```

*From `Pages/Select/_ChangeEvent.cshtml`*

```razor
<div class="flex flex-col gap-3">
    <sa-select id="select-change-demo" value="economy" label="Cabin class">
        <sa-select-trigger />
        <sa-select-content>
            <sa-select-item value="economy">Economy</sa-select-item>
            <sa-select-item value="premium-economy">Premium Economy</sa-select-item>
            <sa-select-item value="business">Business</sa-select-item>
            <sa-select-item value="first">First Class</sa-select-item>
        </sa-select-content>
    </sa-select>
    <p id="select-change-output" class="text-sm text-muted-foreground">Selected: economy</p>
</div>
<script>
    document.getElementById("select-change-demo")?.addEventListener("valuechange", (event) => {
        const output = document.getElementById("select-change-output");
        if (output) {
            output.textContent = `Selected: ${event.detail.value ?? "none"}`;
        }
    });
</script>
```
