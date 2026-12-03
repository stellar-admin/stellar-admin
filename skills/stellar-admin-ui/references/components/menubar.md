---
component: Menubar
tags: [sa-menubar]
generated: true
---

# Menubar

Renders a menubar, which joins the `sa-menu` elements inside it into one bar with a single tab stop.

## Attributes

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `loop` | `bool` | `true` | `true`, `false` |
| `modal` | `MenubarModal` | `Pointer` | `Pointer`, `Modal`, `NonModal` |
| `orientation` | `MenubarOrientation` | `Horizontal` | `Horizontal`, `Vertical` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

## Examples

*From `Pages/Menubar/_Intro.cshtml`*

```razor
<sa-menubar aria-label="Trip planner">
    <sa-menu>
        <sa-menu-trigger>Trip</sa-menu-trigger>
        <sa-menu-content class="w-56">
            <sa-menu-item shortcut="mod+alt+n">New Trip</sa-menu-item>
            <sa-menu-item shortcut="mod+o">Open Itinerary…</sa-menu-item>
            <sa-menu-separator/>
            <sa-menu-sub>
                <sa-menu-sub-trigger>Share</sa-menu-sub-trigger>
                <sa-menu-sub-content class="w-44">
                    <sa-menu-item>Email Itinerary</sa-menu-item>
                    <sa-menu-item>Copy Link</sa-menu-item>
                    <sa-menu-item>Messages</sa-menu-item>
                </sa-menu-sub-content>
            </sa-menu-sub>
            <sa-menu-separator/>
            <sa-menu-item shortcut="mod+p">Print…</sa-menu-item>
        </sa-menu-content>
    </sa-menu>
    <sa-menu>
        <sa-menu-trigger>Bookings</sa-menu-trigger>
        <sa-menu-content class="w-56">
            <sa-menu-item>Add Flight</sa-menu-item>
            <sa-menu-item>Add Hotel</sa-menu-item>
            <sa-menu-item>Add Car Rental</sa-menu-item>
            <sa-menu-separator/>
            <sa-menu-item shortcut="mod+alt+f">Find Booking…</sa-menu-item>
        </sa-menu-content>
    </sa-menu>
    <sa-menu>
        <sa-menu-trigger>View</sa-menu-trigger>
        <sa-menu-content class="w-56">
            <sa-menu-checkbox-item checked="true">Show Map</sa-menu-checkbox-item>
            <sa-menu-checkbox-item>Show Prices</sa-menu-checkbox-item>
            <sa-menu-separator/>
            <sa-menu-item>Full Screen</sa-menu-item>
            <sa-menu-item>Hide Sidebar</sa-menu-item>
        </sa-menu-content>
    </sa-menu>
    <sa-menu>
        <sa-menu-trigger>Travellers</sa-menu-trigger>
        <sa-menu-content class="w-56">
            <sa-menu-radio-group value="ibn-battuta">
                <sa-menu-radio-item value="ibn-battuta">Ibn Battuta</sa-menu-radio-item>
                <sa-menu-radio-item value="marco-polo">Marco Polo</sa-menu-radio-item>
                <sa-menu-radio-item value="zheng-he">Zheng He</sa-menu-radio-item>
            </sa-menu-radio-group>
            <sa-menu-separator/>
            <sa-menu-item>Edit Traveller…</sa-menu-item>
            <sa-menu-item>Add Traveller…</sa-menu-item>
        </sa-menu-content>
    </sa-menu>
</sa-menubar>
```

*From `Pages/Menubar/_Vertical.cshtml`*

```razor
<sa-menubar orientation="MenubarOrientation.Vertical">
    <sa-menu>
        <sa-menu-trigger>Flights</sa-menu-trigger>
        <sa-menu-content class="w-48">
            <sa-menu-item>Search Flights</sa-menu-item>
            <sa-menu-item>My Flights</sa-menu-item>
        </sa-menu-content>
    </sa-menu>
    <sa-menu>
        <sa-menu-trigger>Hotels</sa-menu-trigger>
        <sa-menu-content class="w-48">
            <sa-menu-item>Search Hotels</sa-menu-item>
            <sa-menu-item>My Stays</sa-menu-item>
        </sa-menu-content>
    </sa-menu>
    <sa-menu>
        <sa-menu-trigger>Car Rental</sa-menu-trigger>
        <sa-menu-content class="w-48">
            <sa-menu-item>Search Cars</sa-menu-item>
            <sa-menu-item>My Rentals</sa-menu-item>
        </sa-menu-content>
    </sa-menu>
</sa-menubar>
```
