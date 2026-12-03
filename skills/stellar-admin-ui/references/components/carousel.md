---
component: Carousel
tags: [sa-carousel, sa-carousel-content, sa-carousel-indicator, sa-carousel-indicator-group, sa-carousel-item, sa-carousel-next, sa-carousel-play-toggle, sa-carousel-previous, sa-carousel-viewport]
generated: true
---

# Carousel

Renders a carousel that pages through slides with native scrolling, keyboard controls and optional rotation.

<!-- structure:begin -->
## Composition and behavior

Each tag renders one of ui-sdk's Carousel elements. Put `<sa-carousel-viewport>` inside `<sa-carousel>`, holding one `<sa-carousel-content>` with the `<sa-carousel-item>` slides, then add the controls you need: `<sa-carousel-previous>`, `<sa-carousel-next>`, an `<sa-carousel-indicator-group>` with one `<sa-carousel-indicator>` per slide, and `<sa-carousel-play-toggle>`. Name the carousel with `aria-label`. Slides are named by position ("2 of 5") unless they have their own `aria-label`.

Previous and Next render an outline icon button with an arrow when empty (`ButtonVariant.Outline`, `ButtonSize.IconSmall`; an `aria-label` on the tag moves to the button), or wrap one button you put inside. As direct children of the carousel, their buttons sit outside the viewport, so reserve horizontal space for them, or vertical space plus a height on the viewport for a vertical carousel. An empty indicator renders a dot button named by its `aria-label`; indicators past the page count hide themselves. The play toggle always wraps your button, which has `data-playing` while rotating (switch its label with `in-data-playing:`). Previous, Next, the indicator group and the play toggle work outside the carousel with `for="<carousel id>"`.

Root options: `orientation`, `align` (`CarouselAlign`), `slides-per-page` (a whole number or `auto`), `default-page`, `loop`, `skip-snaps`, `drag-free`, `drag="false"`, `default-playing` and `interval` (ms). Slides fill the viewport; set a `flex-basis` to show more, minus `--carousel-spacing` (the gap, set on the carousel).

Scrolling is native with CSS scroll snap, and a mouse can drag the slides. The focused viewport pages with the arrow keys, Home and End; the indicators are a tablist. Previous and Next stay focusable at the ends with `aria-disabled`, and slides out of view are inert. Rotation stops when keyboard focus moves in and doesn't start under reduced motion. Script reads and sets the element's `page`, calls its `api` (`next()`, `previous()`, `setPage()`, `play()`, `pause()`), and listens for `pagechange`, `pagechangecomplete` and `playingchange` on the carousel itself; they don't bubble.
<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-carousel>` | Renders a carousel that pages through slides with native scrolling, keyboard controls and optional rotation. |
| `<sa-carousel-content>` | Renders the row of slides inside an `<sa-carousel-viewport>`. |
| `<sa-carousel-indicator>` | Renders an indicator that shows and selects a page of an `<sa-carousel>`. |
| `<sa-carousel-indicator-group>` | Renders the group of indicators that show and select the pages of an `<sa-carousel>`. |
| `<sa-carousel-item>` | Renders a slide in an `<sa-carousel-content>`. |
| `<sa-carousel-next>` | Renders the control that shows the next page of an `<sa-carousel>`. |
| `<sa-carousel-play-toggle>` | Renders the control that starts and stops an `<sa-carousel>` rotating through its pages. |
| `<sa-carousel-previous>` | Renders the control that shows the previous page of an `<sa-carousel>`. |
| `<sa-carousel-viewport>` | Renders the scrolling window of an `<sa-carousel>`. |

## Attributes

### `<sa-carousel>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `orientation` | `CarouselOrientation` | `Horizontal` | `Horizontal`, `Vertical` |
| `align` | `CarouselAlign` | `Start` | `Start`, `Center`, `End` |
| `slides-per-page` | `string` | `1` | — |
| `default-page` | `int` | — | — |
| `loop` | `bool` | `false` | `true`, `false` |
| `skip-snaps` | `bool` | `false` | `true`, `false` |
| `drag-free` | `bool` | `false` | `true`, `false` |
| `drag` | `bool` | `true` | `true`, `false` |
| `default-playing` | `bool` | `false` | `true`, `false` |
| `interval` | `int` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-carousel-indicator>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `page` | `int` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-carousel-indicator-group>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-carousel-next>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | `null` | — |
| `size` | `ButtonSize` | `IconSmall` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Outline` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-carousel-play-toggle>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-carousel-previous>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | `null` | — |
| `size` | `ButtonSize` | `IconSmall` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Outline` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Carousel/_Intro.cshtml`*

```razor
<div class="mx-auto w-full max-w-xl px-12">
    <sa-carousel aria-label="Voyager destinations">
        <sa-carousel-viewport>
            <sa-carousel-content>
                <sa-carousel-item aria-label="Kyoto">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/kyoto.jpg" alt="Kiyomizu-dera above red autumn foliage in Kyoto" width="1200" height="800" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Kyoto</p>
                            <p class="mt-1 text-sm text-white/90">Japan</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/oP50BOGpyj0" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">Bhanu Singh</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Lisbon">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/lisbon.jpg" alt="Terracotta rooftops and historic churches in Lisbon" width="1200" height="800" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Lisbon</p>
                            <p class="mt-1 text-sm text-white/90">Portugal</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/alj8EUjeIj4" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">João Reguengos</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Cape Town">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/cape-town.jpg" alt="Waves breaking along the coast with Table Mountain beyond" width="1200" height="675" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Cape Town</p>
                            <p class="mt-1 text-sm text-white/90">South Africa</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/JiGoRzghR3E" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">Matthys Pienaar</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Chiang Mai">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/chiang-mai.jpg" alt="The ancient brick chedi of Wat Chedi Luang in Chiang Mai" width="1200" height="675" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Chiang Mai</p>
                            <p class="mt-1 text-sm text-white/90">Thailand</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/QMGGhIkljKo" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">YingChu Chen</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
            </sa-carousel-content>
        </sa-carousel-viewport>
        <sa-carousel-previous/>
        <sa-carousel-next/>
    </sa-carousel>
</div>
```

*From `Pages/Carousel/_Sizes.cshtml`*

```razor
<div class="mx-auto w-full max-w-4xl px-12">
    <sa-carousel aria-label="Voyager destinations">
        <sa-carousel-viewport>
            <sa-carousel-content>
                <sa-carousel-item aria-label="Kyoto" class="md:basis-[calc(50%-0.5rem)]">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/kyoto.jpg" alt="Kiyomizu-dera above red autumn foliage in Kyoto" width="1200" height="800" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Kyoto</p>
                            <p class="mt-1 text-sm text-white/90">Japan</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/oP50BOGpyj0" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">Bhanu Singh</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Lisbon" class="md:basis-[calc(50%-0.5rem)]">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/lisbon.jpg" alt="Terracotta rooftops and historic churches in Lisbon" width="1200" height="800" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Lisbon</p>
                            <p class="mt-1 text-sm text-white/90">Portugal</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/alj8EUjeIj4" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">João Reguengos</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Cape Town" class="md:basis-[calc(50%-0.5rem)]">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/cape-town.jpg" alt="Waves breaking along the coast with Table Mountain beyond" width="1200" height="675" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Cape Town</p>
                            <p class="mt-1 text-sm text-white/90">South Africa</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/JiGoRzghR3E" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">Matthys Pienaar</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Chiang Mai" class="md:basis-[calc(50%-0.5rem)]">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/chiang-mai.jpg" alt="The ancient brick chedi of Wat Chedi Luang in Chiang Mai" width="1200" height="675" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Chiang Mai</p>
                            <p class="mt-1 text-sm text-white/90">Thailand</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/QMGGhIkljKo" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">YingChu Chen</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
            </sa-carousel-content>
        </sa-carousel-viewport>
        <sa-carousel-previous/>
        <sa-carousel-next/>
        <sa-carousel-indicator-group aria-label="Choose a destination">
            <sa-carousel-indicator aria-label="Kyoto"/>
            <sa-carousel-indicator aria-label="Lisbon"/>
            <sa-carousel-indicator aria-label="Cape Town"/>
            <sa-carousel-indicator aria-label="Chiang Mai"/>
        </sa-carousel-indicator-group>
    </sa-carousel>
</div>
```

*From `Pages/Carousel/_Indicators.cshtml`*

```razor
<div class="mx-auto w-full max-w-xl px-12">
    <sa-carousel aria-label="Voyager destinations">
        <sa-carousel-viewport>
            <sa-carousel-content>
                <sa-carousel-item aria-label="Kyoto">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/kyoto.jpg" alt="Kiyomizu-dera above red autumn foliage in Kyoto" width="1200" height="800" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Kyoto</p>
                            <p class="mt-1 text-sm text-white/90">Japan</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/oP50BOGpyj0" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">Bhanu Singh</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Lisbon">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/lisbon.jpg" alt="Terracotta rooftops and historic churches in Lisbon" width="1200" height="800" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Lisbon</p>
                            <p class="mt-1 text-sm text-white/90">Portugal</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/alj8EUjeIj4" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">João Reguengos</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Cape Town">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/cape-town.jpg" alt="Waves breaking along the coast with Table Mountain beyond" width="1200" height="675" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Cape Town</p>
                            <p class="mt-1 text-sm text-white/90">South Africa</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/JiGoRzghR3E" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">Matthys Pienaar</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Chiang Mai">
                    <figure class="relative w-full aspect-[3/2] min-h-56 overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/chiang-mai.jpg" alt="The ancient brick chedi of Wat Chedi Luang in Chiang Mai" width="1200" height="675" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Chiang Mai</p>
                            <p class="mt-1 text-sm text-white/90">Thailand</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/QMGGhIkljKo" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">YingChu Chen</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
            </sa-carousel-content>
        </sa-carousel-viewport>
        <sa-carousel-previous/>
        <sa-carousel-next/>
        <sa-carousel-indicator-group aria-label="Choose a destination">
            <sa-carousel-indicator aria-label="Kyoto"/>
            <sa-carousel-indicator aria-label="Lisbon"/>
            <sa-carousel-indicator aria-label="Cape Town"/>
            <sa-carousel-indicator aria-label="Chiang Mai"/>
        </sa-carousel-indicator-group>
    </sa-carousel>
</div>
```

*From `Pages/Carousel/_Vertical.cshtml`*

```razor
<div class="mx-auto w-full max-w-xl px-12 py-12">
    <sa-carousel aria-label="Voyager destinations" orientation="CarouselOrientation.Vertical">
        <sa-carousel-viewport class="h-72">
            <sa-carousel-content>
                <sa-carousel-item aria-label="Kyoto">
                    <figure class="relative h-full overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/kyoto.jpg" alt="Kiyomizu-dera above red autumn foliage in Kyoto" width="1200" height="800" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Kyoto</p>
                            <p class="mt-1 text-sm text-white/90">Japan</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/oP50BOGpyj0" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">Bhanu Singh</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Lisbon">
                    <figure class="relative h-full overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/lisbon.jpg" alt="Terracotta rooftops and historic churches in Lisbon" width="1200" height="800" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Lisbon</p>
                            <p class="mt-1 text-sm text-white/90">Portugal</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/alj8EUjeIj4" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">João Reguengos</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Cape Town">
                    <figure class="relative h-full overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/cape-town.jpg" alt="Waves breaking along the coast with Table Mountain beyond" width="1200" height="675" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Cape Town</p>
                            <p class="mt-1 text-sm text-white/90">South Africa</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/JiGoRzghR3E" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">Matthys Pienaar</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
                <sa-carousel-item aria-label="Chiang Mai">
                    <figure class="relative h-full overflow-hidden rounded-xl bg-muted">
                        <img src="/cities/chiang-mai.jpg" alt="The ancient brick chedi of Wat Chedi Luang in Chiang Mai" width="1200" height="675" class="absolute inset-0 h-full w-full object-cover" loading="lazy"/>
                        <figcaption class="absolute inset-x-0 bottom-0 bg-linear-to-t from-black/90 via-black/60 to-transparent px-5 pt-16 pb-5 text-white">
                            <p class="text-2xl font-semibold tracking-tight">Chiang Mai</p>
                            <p class="mt-1 text-sm text-white/90">Thailand</p>
                            <p class="mt-3 text-xs text-white/90">Photo by <a href="https://unsplash.com/photos/QMGGhIkljKo" target="_blank" rel="noopener noreferrer" class="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">YingChu Chen</a> on Unsplash</p>
                        </figcaption>
                    </figure>
                </sa-carousel-item>
            </sa-carousel-content>
        </sa-carousel-viewport>
        <sa-carousel-previous/>
        <sa-carousel-next/>
    </sa-carousel>
</div>
```
