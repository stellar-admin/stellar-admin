# Building forms with StellarAdmin

This guide covers the *patterns* for StellarAdmin forms. Wrap fields in a standard `<form method="post">`, because StellarAdmin adds no `<form>` element of its own. For a specific component's attributes and values, open its file under `components/` — for example [field.md](components/field.md), [input.md](components/input.md), or [select.md](components/select.md). Read [conventions.md](conventions.md) for cross-cutting rules (fully-qualified enums, attribute pass-through, and model binding).

## Contents

- [The field is the unit of a form](#the-field-is-the-unit-of-a-form)
- [Explicit vs implicit — prefer implicit for model-bound forms](#explicit-vs-implicit--prefer-implicit-for-model-bound-forms)
- [Validation](#validation)
- [Grouping: `<sa-field-group>`, `<sa-field-set>`, and `<sa-form-section>`](#grouping-sa-field-group-sa-field-set-and-sa-form-section)
- [The input family (what tag to use)](#the-input-family-what-tag-to-use)
- [Choice cards](#choice-cards)
- [Your own field inputs](#your-own-field-inputs)
- [Read-only and disabled](#read-only-and-disabled)

## The field is the unit of a form

A form field is a `<sa-field>` composing, **in this order**: label → input → description → error. (Horizontal checkbox/radio/switch rows invert the first two — input first, then the label — see [Choice cards](#choice-cards) and the implicit-field note below.)

```razor
<sa-field>
    <sa-field-label for="email">Email</sa-field-label>
    <sa-input id="email" type="email" placeholder="you@example.com" />
    <sa-field-description>Where we send your confirmation.</sa-field-description>
    <sa-field-error>Enter a valid email address.</sa-field-error>
</sa-field>
```

Any StellarAdmin input goes in the input position: `<sa-input>`, `<sa-select>`, `<sa-native-select>`, `<sa-textarea>`, `<sa-switch>`, `<sa-slider>`, `<sa-toggle>`, `<sa-toggle-group>`, `<sa-segmented-control>`, `<sa-input-otp>`, `<sa-icon-picker>`, `<sa-image-upload>`, `<sa-rich-text-editor>`, `<sa-list-editor>`, `<sa-dictionary-editor>`, or `<sa-repeater>`.

### Which label tag?

- **Inside a `<sa-field>` → `<sa-field-label>`.** It renders the same `<label>` but is marked as the field's label, so horizontal and responsive field layouts can position it.
- **Outside a field → `<sa-label>`.** For a standalone control, or a caption for something that isn't a form control.
- **Most of the time, neither.** Inputs render their own label (see below).

## Explicit vs implicit — prefer implicit for model-bound forms

StellarAdmin inputs can **render their own wrapping field** (label + description + error) so you don't write `<sa-field>` by hand. This is the default, preferred style for model-bound forms.

An input renders an implicit field when **any** of `asp-for`, `label`, `description`, or `error` is present — **unless** it is already inside a `<sa-field>` (it never double-wraps). Force it either way with `wrap-in-field="true|false"`.

**Implicit + model binding (the recommended default):**

```razor
@model CheckoutModel
<sa-field-set>
    <sa-field-group>
        <sa-input asp-for="Email" />
        <sa-input asp-for="Password" />
        <sa-select asp-for="CabinClass" asp-items="@Html.GetEnumSelectList<CabinClass>()"></sa-select>
        <sa-textarea asp-for="Notes" />
    </sa-field-group>
</sa-field-set>
```

The label, description, placeholder, and input type all come from the property's `[Display]` and `[DataType]` metadata (see [conventions.md §5](conventions.md#5-model-binding)).

**Implicit without a model** — supply the copy via attributes:

```razor
<sa-input label="Email address"
          description="Where we send your confirmation"
          placeholder="you@example.com"
          type="email" />
```

**Explicit** — use when you need full control over structure (write every part yourself, as in the first example). Inside an explicit `<sa-field>`, inputs never auto-wrap.

## Validation

The validation message element is **`<sa-field-error>`**.

**Automatic (model-bound) — preferred.** With a validated model property, an implicit input renders its error on its own. There's nothing else to wire:

```razor
<sa-input asp-for="Email" />   @* shows the model error for Email when invalid *@
```

In an explicit field, write every part yourself and bind the error to the same property:

```razor
<sa-field orientation="FieldOrientation.Horizontal">
    <sa-input asp-for="BedType" type="radio" value="king" id="bed-king" />
    <sa-field-label for="bed-king">1 King</sa-field-label>
    <sa-field-error asp-for="BedType" />
</sa-field>
```

Note the label is a real `<sa-field-label>` element here. Inside an explicit `<sa-field>` the input's own `label` / `description` / `error` **attributes render nothing** — they only take effect when the input builds its own field wrapper, which it never does inside a `<sa-field>`.

Server side, standard model validation applies (`[Required]`, `ModelState`, etc.):

```csharp
if (!ModelState.IsValid) return Page();
```

**Manual.** Set `aria-invalid="true"` on the input and provide the message explicitly:

```razor
<sa-input aria-invalid="true" type="email" />
<sa-field-error>Enter your email address</sa-field-error>
```

...or implicitly via the `error` attribute, which sets `aria-invalid="true"` automatically:

```razor
<sa-input label="Email address" error="Enter your email address" type="email" />
```

(jQuery-unobtrusive-validation's `input-validation-error` class also triggers the error styling.)

## Grouping: `<sa-field-group>`, `<sa-field-set>`, and `<sa-form-section>`

- `<sa-field-group>` — spacing container for a set of fields (nestable).
- [`<sa-grid>`](components/grid.md) — fields in responsive columns. Fields set their own `column-span` (a number or `full`) and `column-start` (a column or `auto`), while other content uses `<sa-grid-item>`.
- `<sa-field-set>` — a semantic fieldset holding a `<sa-field-legend>` (heading), an optional `<sa-field-description>`, and a `<sa-field-group>`.
- [`<sa-form-section>`](components/form-section.md) — a titled form section (`title`, optional `description`, and `layout` from `FormSectionLayout`: `Split` default, `Stacked`, or `Card`). Set the application-wide default layout in `Program.cs` with `builder.Services.AddStellarAdminUI().ConfigureForms(forms => forms.SectionLayout = FormSectionLayout.Stacked)`.
- `<sa-field-content>` — a flex column grouping label + description, for horizontal fields.
- `<sa-field-separator />` — a horizontal divider **between fields** inside a group, optionally with content (such as a label) centered on the line.

```razor
<sa-form-section title="Address" description="We use this to deliver your tickets.">
    <sa-field-group>
        <sa-input asp-for="Street" />
        <sa-grid columns-md="2">
            <sa-input asp-for="City" />
            <sa-input asp-for="PostalCode" />
        </sa-grid>
    </sa-field-group>
</sa-form-section>
```

## The input family (what tag to use)

| Need | Use |
|------|-----|
| Text / email / password / number / date... | `<sa-input>` with `type="..."` (or `[DataType]` via `asp-for`) |
| **Checkbox** | `<sa-input type="checkbox" asp-for="...">` — there is **no** `<sa-checkbox>` tag |
| **Radio** | `<sa-input type="radio" asp-for="..." value="..." label="...">` — no `<sa-radio>` tag |
| Checkbox group bound to a collection | [`<sa-checkbox-group>`](components/checkbox-group.md) with `<sa-checkbox-group-item>` children |
| Radio group bound to one property | [`<sa-radio-group>`](components/radio-group.md) with `<sa-radio-group-item>` children |
| Dropdown (custom) | `<sa-select asp-for="..." asp-items="...">` (or compose `<sa-select-trigger>` / `<sa-select-content>` / `<sa-select-item>`) |
| Dropdown (native) | `<sa-native-select asp-for="..." asp-items="...">` (supports inline `<option>` / `<optgroup>`) |
| Multi-line | `<sa-textarea asp-for="...">` |
| On/off toggle | `<sa-switch asp-for="...">` |
| Pressed-state button | `<sa-toggle asp-for="...">`, `<sa-toggle-group>` |
| Single-choice segmented control | [`<sa-segmented-control>`](components/segmented-control.md) with `<sa-segmented-control-item>` children |
| Numeric range | `<sa-slider asp-for="..." min="0" max="100">` |
| Icon name | [`<sa-icon-picker asp-for="...">`](components/icon-picker.md) with child `<sa-icon>` elements or `icons-url` |
| Image upload | [`<sa-image-upload asp-for="..." upload-url="...">`](components/image.md) |
| Formatted HTML | [`<sa-rich-text-editor asp-for="...">`](components/rich-text-editor.md) |
| List of text or numbers (`List<string>`, `int[]`) | [`<sa-list-editor asp-for="...">`](components/list-editor.md): a row per item, Add, remove, optional reordering |
| Dictionary of keys and values | [`<sa-dictionary-editor asp-for="..." key-label="..." value-label="...">`](components/dictionary-editor.md) |
| List of structured objects (`List<TItem>`, `TItem[]`) | [`<sa-repeater asp-for="...">`](components/repeater.md) with `@Html.RepeaterItem<TItem>()` bindings in table, card, or stacked layouts |
| One-time code | `<sa-input-otp asp-for="..." groups="3,3">` |
| Input with an addon | `<sa-input-group>` with `<sa-input-group-input>` + `<sa-input-group-addon>` |
| Read-only value (no input) | [`<sa-display-field asp-for="...">`](components/details.md) among inputs, or a block of them in `<sa-details>` |

Bound to a `bool`, `<sa-input asp-for="...">` renders a checkbox without an explicit `type`.

Prefer a [checkbox group](components/checkbox-group.md) when selected options should bind to one array or collection. Use individual checkboxes for separate boolean properties.

Prefer a [radio group](components/radio-group.md) when related options share one bound property, label, and validation message. Use individual radio inputs when you need to compose the fields and layout yourself.

Both group helpers support `asp-for` or unbound usage with `name` and `value` (radio) or `values` (checkbox).

For manually composed groups, put `data-slot="checkbox-group"` (or `radio-group`) on the enclosing `<sa-field-group>`, inside a `<sa-field-set>` with a `<sa-field-legend>`, one `<sa-input>` per option.

**Horizontal fields** (checkbox/switch/radio rows): in an **explicit** field, set `orientation="FieldOrientation.Horizontal"` on the `<sa-field>` and wrap the label and description in `<sa-field-content>`.

You don't need to do this for **implicit** fields: a checkbox, radio or switch that renders its own field is laid out horizontally with the input first, automatically. So a bool property is just:

```razor
<sa-input asp-for="RememberMe" />   @* checkbox, horizontal row, label + description, all automatic *@
```

`wrap-in-field` only toggles the wrapping field on or off — it doesn't control orientation. To change the layout, write the field explicitly.

## Choice cards

For group helpers, set `variant="CheckboxGroupVariant.ChoiceCard"` or `variant="RadioGroupVariant.ChoiceCard"`. The helper composes the card markup and shared validation message.

For a richer selectable row, wrap a horizontal field in a `<sa-field-label>` so the whole card is clickable:

```razor
<sa-field-set class="w-full max-w-md">
    <sa-field-legend>Trip Add-ons</sa-field-legend>
    <sa-field-description>Enhance your trip with optional extras.</sa-field-description>
    <sa-field-group data-slot="checkbox-group">
        <sa-field-label for="addon-insurance">
            <sa-field orientation="FieldOrientation.Horizontal">
                <sa-field-content>
                    <sa-field-title>Travel Insurance</sa-field-title>
                    <sa-field-description>
                        Covers cancellations, medical costs, and lost luggage
                    </sa-field-description>
                </sa-field-content>
                <sa-input type="checkbox" name="addons" value="insurance" id="addon-insurance" checked/>
            </sa-field>
        </sa-field-label>
        <!-- more options -->
    </sa-field-group>
</sa-field-set>
```

The same shape with `data-slot="radio-group"` and `type="radio"` gives radio choice cards.

## Your own field inputs

To build a control that gets the label, description, error and `<sa-grid>` placement of `<sa-input>`, derive from `FieldInputBaseTagHelper`. Render the control in `RenderInput`, call `ApplyFieldAttributes` so the control points at its description and error, and return the layout of the field's parts:

```csharp
[HtmlTargetElement("app-color-input", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ColorInputTagHelper : FieldInputBaseTagHelper
{
    private readonly IHtmlGenerator _generator;

    public ColorInputTagHelper(IHtmlGenerator generator)
        : base(generator)
    {
        _generator = generator;
    }

    protected override Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    )
    {
        output.TagName = "input";
        output.TagMode = TagMode.SelfClosing;
        if (For != null)
        {
            output.MergeAttributes(
                _generator.GenerateTextBox(ViewContext, For.ModelExplorer, For.Name, For.Model, null, htmlAttributes)
            );
        }

        output.Attributes.SetAttribute("type", "color");
        ApplyFieldAttributes(context, output.Attributes, FieldLayout.Stacked);
        return Task.FromResult(FieldLayout.Stacked);
    }
}
```

Register the assembly with `@addTagHelper *, MyApp` and use it like any input. `asp-for`, `name`, `label`, `description`, `error`, `wrap-in-field` and the `column-span-*` and `column-start-*` attributes all work:

```razor
<sa-grid columns-md="2">
    <app-color-input asp-for="BrandColor" description="Used for buttons and links." />
</sa-grid>
```

- Bind with the framework's `IHtmlGenerator`, as above, so a bound control gets the `id` and `name` that its label and validation expect. Without `asp-for`, the base class gives the control an `id` and copies `name` for you.
- `FieldLayout.Stacked`, `FieldLayout.StackedDescriptionFirst` and `FieldLayout.ControlFirst` cover the usual arrangements. Build a `FieldLayout` to choose other parts, order or orientation.
- To accept `class-names` for the field's parts, derive from `FieldInputBaseTagHelper<TClassNames>` with a class that inherits `FieldClassNames`, and add `ClassNames?.Control` to the control's classes yourself.

## Read-only and disabled

Every input follows the browser's own controls. **Read-only** looks like the editable input, can't be changed, can still be focused, and **posts** its value. **Disabled** fades, can't be focused, and posts **nothing**. Use read-only for a value the user should see in the form but not change, and use disabled for an input that doesn't apply. Never trust either on the server: ignore fields the user may not change when saving.

- `<sa-input>` (including checkboxes and radios), `<sa-textarea>`, `<sa-native-select>`, `<sa-switch>`, and `<sa-toggle>` pass `readonly` and `disabled` to the native element, so the bare attributes work.
- The other inputs bind `readonly` and `disabled` as `bool` attributes that need a value (`readonly="true"`, `disabled="true"`). That covers `<sa-select>`, `<sa-checkbox-group>`, `<sa-radio-group>`, `<sa-segmented-control>`, `<sa-slider>`, `<sa-icon-picker>`, `<sa-image-upload>`, `<sa-input-otp>`, `<sa-rich-text-editor>`, `<sa-list-editor>`, `<sa-dictionary-editor>`, and `<sa-repeater>`. `<sa-toggle-group>` binds `readonly="true"` on the group, while `disabled="true"` belongs on `<sa-toggle-group-item>`.
- Browsers ignore `readonly` on checkboxes, radios, and native selects, so the tag helpers add inline handlers that keep their value: `onclick="return false"` on a checkbox or radio, and `onmousedown` and `onkeydown` on `<sa-native-select>`, which shows no dropdown icon and doesn't open. A strict Content Security Policy must allow inline handlers for them to work.
