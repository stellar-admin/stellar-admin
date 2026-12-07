---
component: Questionnaire
tags: [sa-questionnaire, sa-questionnaire-actions, sa-questionnaire-choice, sa-questionnaire-choice-description, sa-questionnaire-choices, sa-questionnaire-description, sa-questionnaire-error, sa-questionnaire-input, sa-questionnaire-item, sa-questionnaire-next, sa-questionnaire-previous, sa-questionnaire-progress, sa-questionnaire-skip, sa-questionnaire-submit, sa-questionnaire-title]
generated: true
---

# Questionnaire

Renders a container for one or more questionnaire items.

<!-- structure:begin -->
## Composition and behavior

Wrap `<sa-questionnaire>` inside your own `<form>`. It loads `questionnaire.js` automatically to handle keyboard shortcuts, arrow-key navigation between answers, and free-text input interaction.

Inside `<sa-questionnaire>`, add optional `<sa-questionnaire-progress current="..." total="...">`, one or more `<sa-questionnaire-item>` fieldsets, and optional `<sa-questionnaire-actions>` holding `<sa-questionnaire-previous>`, `<sa-questionnaire-skip>`, `<sa-questionnaire-next>`, or `<sa-questionnaire-submit>`.

Each `<sa-questionnaire-item>` binds the answer with `asp-for` (or `name`) and holds `<sa-questionnaire-title>`, optional `<sa-questionnaire-description>`, and `<sa-questionnaire-choices>`. Bound items render their validation message automatically unless `show-error="false"` is set or you place `<sa-questionnaire-error>` explicitly. Set `multiple="true"` on `<sa-questionnaire-item>` to render checkboxes instead of radio buttons.

Inside `<sa-questionnaire-choices>` (optionally with `shortcuts="QuestionnaireShortcuts.Letters"` or `QuestionnaireShortcuts.Numbers`), add `<sa-questionnaire-choice value="...">` options (each with optional `<sa-questionnaire-choice-description>`) and optionally `<sa-questionnaire-input asp-for="...">` for a free-text answer. By default, `<sa-questionnaire-input>` replaces the choices on single-answer items (`replaces-choices` defaults to `true`) and posts alongside them on `multiple="true"` items (`replaces-choices` defaults to `false`).
<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-questionnaire>` | Renders a container for one or more questionnaire items. |
| `<sa-questionnaire-actions>` | Renders the row that holds a questionnaire's navigation buttons. |
| `<sa-questionnaire-choice>` | Renders a fixed answer to a questionnaire item. |
| `<sa-questionnaire-choice-description>` | Renders text that explains a choice. |
| `<sa-questionnaire-choices>` | Renders the list of choices for a questionnaire item. |
| `<sa-questionnaire-description>` | Renders text that explains a questionnaire item. |
| `<sa-questionnaire-error>` | Renders the validation message for a questionnaire item's answer. |
| `<sa-questionnaire-input>` | Renders a free-text answer beside a questionnaire item's choices. |
| `<sa-questionnaire-item>` | Renders a question, with its title, description, choices and validation message. |
| `<sa-questionnaire-next>` | Renders a button that moves on to the next question. |
| `<sa-questionnaire-previous>` | Renders a button that moves back to the previous question. |
| `<sa-questionnaire-progress>` | Renders how far through a questionnaire the reader is. |
| `<sa-questionnaire-skip>` | Renders a button that leaves the current question unanswered and moves on. |
| `<sa-questionnaire-submit>` | Renders a button that completes the questionnaire. |
| `<sa-questionnaire-title>` | Renders the question that a questionnaire item asks, as the item's `<legend>`. |

## Attributes

### `<sa-questionnaire-choice>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `checked` | `bool` | `false` | `true`, `false` |
| `disabled` | `bool` | `false` | `true`, `false` |
| `shortcut` | `string` | — | — |
| `value` | `string` | — | — |

### `<sa-questionnaire-choices>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `shortcuts` | `QuestionnaireShortcuts` | `null` | `Letters`, `Numbers` |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-questionnaire-input>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `asp-for` | `ModelExpression` | — | — |
| `asp-format` | `string` | — | — |
| `type` | `string` | — | — |
| `show-error` | `bool` | `true` | `true`, `false` |
| `replaces-choices` | `bool` | — | `true`, `false` |
| `value` | `string` | — | — |

### `<sa-questionnaire-item>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `asp-for` | `ModelExpression` | — | — |
| `multiple` | `bool` | `false` | `true`, `false` |
| `name` | `string` | — | — |
| `show-error` | `bool` | `true` | `true`, `false` |
| `required` | `bool` | `false` | `true`, `false` |

### `<sa-questionnaire-next>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `ButtonSize` | `Default` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Default` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |

### `<sa-questionnaire-previous>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `ButtonSize` | `Default` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Outline` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |

### `<sa-questionnaire-progress>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `current` | `int` | — | — |
| `total` | `int` | — | — |

### `<sa-questionnaire-skip>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `ButtonSize` | `Default` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Outline` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |

### `<sa-questionnaire-submit>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `ButtonSize` | `Default` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Default` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |

## Examples

*From `Pages/Questionnaire/_Intro.cshtml`*

```razor
<form method="post">
    <sa-questionnaire>
        <sa-questionnaire-item asp-for="TravelStyle" required="true">
            <sa-questionnaire-title>How would you like to travel?</sa-questionnaire-title>
            <sa-questionnaire-description>
                We will shape the rest of your itinerary around this.
            </sa-questionnaire-description>
            <sa-questionnaire-choices>
                <sa-questionnaire-choice value="direct">
                    Direct flights only
                    <sa-questionnaire-choice-description>
                        Fewest connections, usually the highest fare.
                    </sa-questionnaire-choice-description>
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="one-stop">
                    One stop is fine
                    <sa-questionnaire-choice-description>
                        A good balance of price and travel time.
                    </sa-questionnaire-choice-description>
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="cheapest">
                    Cheapest route, any stops
                    <sa-questionnaire-choice-description>
                        Longer journeys in exchange for the lowest fare.
                    </sa-questionnaire-choice-description>
                </sa-questionnaire-choice>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
    </sa-questionnaire>
</form>
```

*From `Pages/Questionnaire/_Multiple.cshtml`*

```razor
<form method="post">
    <sa-questionnaire>
        <sa-questionnaire-item asp-for="Extras" multiple="true">
            <sa-questionnaire-title>What should we add to your booking?</sa-questionnaire-title>
            <sa-questionnaire-description>
                Select everything you would like included. You can remove extras later.
            </sa-questionnaire-description>
            <sa-questionnaire-choices>
                <sa-questionnaire-choice value="transfers">
                    Airport transfers
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="insurance">
                    Travel insurance
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="tours">
                    Guided day tours
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="lounge">
                    Airport lounge access
                </sa-questionnaire-choice>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
    </sa-questionnaire>
</form>
```

*From `Pages/Questionnaire/_Freeform.cshtml`*

```razor
<form method="post">
    <sa-questionnaire>
        <sa-questionnaire-item asp-for="Destination">
            <sa-questionnaire-title>Where would you like to go next?</sa-questionnaire-title>
            <sa-questionnaire-description>
                Pick one of our most requested trips, or tell us somewhere else.
            </sa-questionnaire-description>
            <sa-questionnaire-choices>
                <sa-questionnaire-choice value="kyoto">
                    Kyoto, Japan
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="patagonia">
                    Patagonia, Chile
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="lisbon">
                    Lisbon, Portugal
                </sa-questionnaire-choice>
                <sa-questionnaire-input asp-for="OtherDestination"
                                        aria-label="Somewhere else"
                                        placeholder="Somewhere else..."/>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
    </sa-questionnaire>
</form>
```

*From `Pages/Questionnaire/_Validation.cshtml`*

```razor
<form method="post">
    <sa-questionnaire>
        <sa-questionnaire-item asp-for="CabinClass" required="true">
            <sa-questionnaire-title>Which cabin class should we book?</sa-questionnaire-title>
            <sa-questionnaire-description>
                Fares are held for 20 minutes once you continue.
            </sa-questionnaire-description>
            <sa-questionnaire-choices>
                <sa-questionnaire-choice value="economy">
                    Economy
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="premium">
                    Premium economy
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="business">
                    Business
                </sa-questionnaire-choice>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
        <sa-questionnaire-item asp-for="Occasion">
            <sa-questionnaire-title>What is the trip built around?</sa-questionnaire-title>
            <sa-questionnaire-description>
                We time the itinerary around whatever you are travelling for.
            </sa-questionnaire-description>
            <sa-questionnaire-choices>
                <sa-questionnaire-choice value="festival">
                    A festival or event
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="wedding">
                    A wedding
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="birthday">
                    A big birthday
                </sa-questionnaire-choice>
                <sa-questionnaire-input asp-for="OtherOccasion"
                                        aria-label="Something else"
                                        placeholder="Something else..."/>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
    </sa-questionnaire>
</form>
```

*From `Pages/Questionnaire/_Steps.cshtml`*

```razor
<form method="post">
    <sa-questionnaire>
        <sa-questionnaire-progress current="2" total="4"/>
        <sa-questionnaire-item asp-for="Pace" required="true">
            <sa-questionnaire-title>What pace suits this trip?</sa-questionnaire-title>
            <sa-questionnaire-description>
                You can still adjust individual days once the itinerary is drafted.
            </sa-questionnaire-description>
            <sa-questionnaire-choices>
                <sa-questionnaire-choice value="relaxed">
                    Relaxed
                    <sa-questionnaire-choice-description>
                        Two or three plans a day, with time to wander.
                    </sa-questionnaire-choice-description>
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="balanced">
                    Balanced
                    <sa-questionnaire-choice-description>
                        A full morning and afternoon, evenings left open.
                    </sa-questionnaire-choice-description>
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="packed">
                    Packed
                    <sa-questionnaire-choice-description>
                        See as much as possible, early starts included.
                    </sa-questionnaire-choice-description>
                </sa-questionnaire-choice>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
        <sa-questionnaire-actions>
            <sa-questionnaire-previous name="step" value="back"/>
            <sa-questionnaire-skip name="step" value="skip"/>
            <sa-questionnaire-next name="step" value="next"/>
        </sa-questionnaire-actions>
    </sa-questionnaire>
</form>
```

*From `Pages/Questionnaire/_LongForm.cshtml`*

```razor
<form method="post">
    <sa-questionnaire>
        <sa-questionnaire-item asp-for="Budget" required="true">
            <sa-questionnaire-title>What is your budget per person?</sa-questionnaire-title>
            <sa-questionnaire-choices shortcuts="QuestionnaireShortcuts.Letters">
                <sa-questionnaire-choice value="under-2000">
                    Under $2,000
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="2000-5000">
                    $2,000 to $5,000
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="over-5000">
                    Over $5,000
                </sa-questionnaire-choice>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
        <sa-questionnaire-item asp-for="Accommodation" required="true">
            <sa-questionnaire-title>Where would you like to stay?</sa-questionnaire-title>
            <sa-questionnaire-choices shortcuts="QuestionnaireShortcuts.Letters">
                <sa-questionnaire-choice value="hotel">
                    International hotels
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="boutique">
                    Boutique guesthouses
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="apartment">
                    Self-catering apartments
                </sa-questionnaire-choice>
                <sa-questionnaire-input asp-for="OtherAccommodation"
                                        aria-label="Something else"
                                        placeholder="Something else..."/>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
        <sa-questionnaire-item asp-for="Interests" multiple="true">
            <sa-questionnaire-title>What would you like to build the trip around?</sa-questionnaire-title>
            <sa-questionnaire-choices shortcuts="QuestionnaireShortcuts.Letters">
                <sa-questionnaire-choice value="food">
                    Food and markets
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="history">
                    History and museums
                </sa-questionnaire-choice>
                <sa-questionnaire-choice value="outdoors">
                    Hiking and the outdoors
                </sa-questionnaire-choice>
            </sa-questionnaire-choices>
        </sa-questionnaire-item>
        <sa-questionnaire-actions>
            <sa-questionnaire-submit>Save preferences</sa-questionnaire-submit>
        </sa-questionnaire-actions>
    </sa-questionnaire>
</form>
```
