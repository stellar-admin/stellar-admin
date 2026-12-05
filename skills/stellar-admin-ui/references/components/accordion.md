---
component: Accordion
tags: [sa-accordion, sa-accordion-item, sa-accordion-panel, sa-accordion-trigger]
generated: true
---

# Accordion

Renders a vertical stack of items that each expand to show their content.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-accordion>` | Renders a vertical stack of items that each expand to show their content. |
| `<sa-accordion-item>` | Renders a collapsible item in an `<sa-accordion>`. |
| `<sa-accordion-panel>` | Renders the content panel of an `<sa-accordion-item>`. |
| `<sa-accordion-trigger>` | Renders the heading and trigger button of an `<sa-accordion-item>`. |

## Attributes

### `<sa-accordion>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `collapsible` | `bool` | `true` | `true`, `false` |
| `default-value` | `string` | `null` | — |
| `disabled` | `bool` | `false` | `true`, `false` |
| `heading-level` | `int` | `3` | — |
| `hidden-until-found` | `bool` | `false` | `true`, `false` |
| `keep-mounted` | `bool` | `false` | `true`, `false` |
| `multiple` | `bool` | `false` | `true`, `false` |
| `variant` | `AccordionVariant` | `Default` | `Default`, `Contained` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-accordion-item>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `open` | `bool` | `false` | `true`, `false` |
| `value` | `string` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-accordion-panel>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `hidden-until-found` | `bool` | `null` | `true`, `false` |
| `keep-mounted` | `bool` | `null` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-accordion-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `icon` | `string` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Accordion/_Intro.cshtml`*

```razor
<sa-accordion>
    <sa-accordion-item value="payment">
        <sa-accordion-trigger>
            What payment methods do you accept?
        </sa-accordion-trigger>
        <sa-accordion-panel>
            We accept all major credit and debit cards (Visa, Mastercard, Amex) and popular digital wallets like Apple
            Pay and Google Pay for your convenience.
        </sa-accordion-panel>
    </sa-accordion-item>
    <sa-accordion-item value="confirmation">
        <sa-accordion-trigger>
            When will I receive my booking confirmation?
        </sa-accordion-trigger>
        <sa-accordion-panel>
            Your confirmation and e-tickets are usually emailed within minutes. If not, please check your spam folder or
            view the details in your account's "My Trips" section.
        </sa-accordion-panel>
    </sa-accordion-item>
    <sa-accordion-item value="loyalty">
        <sa-accordion-trigger>
            Can I earn loyalty points or frequent flyer miles?
        </sa-accordion-trigger>
        <sa-accordion-panel>
            Yes, you can enter your frequent flyer number during flight booking. For hotels and packages, eligibility
            depends on the specific service provider's loyalty program rules.
        </sa-accordion-panel>
    </sa-accordion-item>
</sa-accordion>
```

*From `Pages/Accordion/_Multiple.cshtml`*

```razor
<sa-accordion multiple="true">
    <sa-accordion-item value="payment">
        <sa-accordion-trigger>
            What payment methods do you accept?
        </sa-accordion-trigger>
        <sa-accordion-panel>
            We accept all major credit and debit cards (Visa, Mastercard, Amex) and popular digital wallets like Apple
            Pay and Google Pay for your convenience.
        </sa-accordion-panel>
    </sa-accordion-item>
    <sa-accordion-item value="confirmation">
        <sa-accordion-trigger>
            When will I receive my booking confirmation?
        </sa-accordion-trigger>
        <sa-accordion-panel>
            Your confirmation and e-tickets are usually emailed within minutes. If not, please check your spam folder or
            view the details in your account's "My Trips" section.
        </sa-accordion-panel>
    </sa-accordion-item>
    <sa-accordion-item value="loyalty">
        <sa-accordion-trigger>
            Can I earn loyalty points or frequent flyer miles?
        </sa-accordion-trigger>
        <sa-accordion-panel>
            Yes, you can enter your frequent flyer number during flight booking. For hotels and packages, eligibility
            depends on the specific service provider's loyalty program rules.
        </sa-accordion-panel>
    </sa-accordion-item>
</sa-accordion>
```

*From `Pages/Accordion/_Collapsible.cshtml`*

```razor
<sa-accordion collapsible="false" default-value="overview">
    <sa-accordion-item value="overview">
        <sa-accordion-trigger>
            Overview
        </sa-accordion-trigger>
        <sa-accordion-panel>
            A summary of the itinerary, dates and travelers included in this booking.
        </sa-accordion-panel>
    </sa-accordion-item>
    <sa-accordion-item value="schedule">
        <sa-accordion-trigger>
            Schedule
        </sa-accordion-trigger>
        <sa-accordion-panel>
            Departure on 14 October with return flights on 22 October.
        </sa-accordion-panel>
    </sa-accordion-item>
    <sa-accordion-item value="pricing">
        <sa-accordion-trigger>
            Pricing
        </sa-accordion-trigger>
        <sa-accordion-panel>
            All flights, accommodation and local transfers are included in the quoted total.
        </sa-accordion-panel>
    </sa-accordion-item>
</sa-accordion>
```
