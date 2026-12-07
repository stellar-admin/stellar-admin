---
component: MessageScroller
tags: [sa-message-scroller, sa-message-scroller-button, sa-message-scroller-content, sa-message-scroller-item, sa-message-scroller-viewport]
generated: true
---

# MessageScroller

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-message-scroller>` | Renders a scrolling frame for a conversation, with its transcript and scroll-to-end button. |
| `<sa-message-scroller-button>` | Renders a control that scrolls a message scroller to the end of its transcript. |
| `<sa-message-scroller-content>` | Renders the transcript of a message scroller, which stacks its messages. |
| `<sa-message-scroller-item>` | Renders a row of a message scroller's transcript, which holds one message. |
| `<sa-message-scroller-viewport>` | Renders the scrolling area of a message scroller, which holds the transcript. |

## Attributes

### `<sa-message-scroller>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `stick-to-end` | `bool` | `true` | `true`, `false` |

### `<sa-message-scroller-button>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | `null` | — |
| `size` | `ButtonSize` | `IconSmall` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Secondary` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

## Examples

*From `Pages/MessageScroller/_Intro.cshtml`*

```razor
<div class="h-[28rem] w-full">
    <sa-message-scroller>
        <sa-message-scroller-viewport aria-label="Conversation with Mika Tanaka">
            <sa-message-scroller-content class="px-1 py-2">
                <sa-message-scroller-item>
                    <sa-marker variant="MarkerVariant.Separator">
                        <sa-marker-content>Tuesday, 12 April</sa-marker-content>
                    </sa-marker>
                </sa-message-scroller-item>
                <sa-message-scroller-item>
                    <sa-message>
                        <sa-message-avatar>
                            <sa-avatar src="/avatars/avatar-2.jpg" name="Mika Tanaka"/>
                        </sa-message-avatar>
                        <sa-message-content>
                            <sa-message-header>Mika Tanaka</sa-message-header>
                            <sa-bubble variant="BubbleVariant.Secondary">
                                <sa-bubble-content>
                                    Morning! Your Kyoto itinerary is ready - 12 to 19 April.
                                </sa-bubble-content>
                            </sa-bubble>
                        </sa-message-content>
                    </sa-message>
                </sa-message-scroller-item>
                <sa-message-scroller-item>
                    <sa-message align="MessageAlign.End">
                        <sa-message-avatar>
                            <sa-avatar src="/avatars/avatar-1.jpg" name="Priya Raman"/>
                        </sa-message-avatar>
                        <sa-message-content>
                            <sa-bubble>
                                <sa-bubble-content>
                                    Wonderful. Does it still include the Arashiyama day trip?
                                </sa-bubble-content>
                            </sa-bubble>
                        </sa-message-content>
                    </sa-message>
                </sa-message-scroller-item>
                <sa-message-scroller-item>
                    <sa-message>
                        <sa-message-avatar>
                            <sa-avatar src="/avatars/avatar-2.jpg" name="Mika Tanaka"/>
                        </sa-message-avatar>
                        <sa-message-content>
                            <sa-bubble variant="BubbleVariant.Secondary">
                                <sa-bubble-content>
                                    It does - the bamboo grove first thing, then the Sagano railway at 14:00.
                                </sa-bubble-content>
                            </sa-bubble>
                        </sa-message-content>
                    </sa-message>
                </sa-message-scroller-item>
                <sa-message-scroller-item>
                    <sa-marker>
                        <sa-marker-icon>
                            <sa-icon name="ticket"/>
                        </sa-marker-icon>
                        <sa-marker-content>E-tickets issued for 2 travellers</sa-marker-content>
                    </sa-marker>
                </sa-message-scroller-item>
                <sa-message-scroller-item>
                    <sa-message align="MessageAlign.End">
                        <sa-message-avatar>
                            <sa-avatar src="/avatars/avatar-1.jpg" name="Priya Raman"/>
                        </sa-message-avatar>
                        <sa-message-content>
                            <sa-bubble>
                                <sa-bubble-content>
                                    Perfect. Could you add a vegetarian meal on both flights?
                                </sa-bubble-content>
                            </sa-bubble>
                        </sa-message-content>
                    </sa-message>
                </sa-message-scroller-item>
                <sa-message-scroller-item>
                    <sa-message>
                        <sa-message-avatar>
                            <sa-avatar src="/avatars/avatar-2.jpg" name="Mika Tanaka"/>
                        </sa-message-avatar>
                        <sa-message-content>
                            <sa-bubble variant="BubbleVariant.Secondary">
                                <sa-bubble-content>
                                    Added to both. The airline confirms special meals 48 hours before departure.
                                </sa-bubble-content>
                            </sa-bubble>
                            <sa-message-footer>16:42</sa-message-footer>
                        </sa-message-content>
                    </sa-message>
                </sa-message-scroller-item>
            </sa-message-scroller-content>
        </sa-message-scroller-viewport>
        <sa-message-scroller-button/>
    </sa-message-scroller>
</div>
```

*From `Pages/MessageScroller/_NewMessages.cshtml`*

```razor
<div class="flex h-[26rem] w-full flex-col gap-3">
    <div class="min-h-0 flex-1">
        <sa-message-scroller>
            <sa-message-scroller-viewport aria-label="Conversation with Mika Tanaka">
                <sa-message-scroller-content id="--message-scroller-transcript" class="px-1 py-2">
                    <sa-message-scroller-item>
                        <sa-message align="MessageAlign.End">
                            <sa-message-avatar>
                                <sa-avatar src="/avatars/avatar-1.jpg" name="Priya Raman"/>
                            </sa-message-avatar>
                            <sa-message-content>
                                <sa-bubble>
                                    <sa-bubble-content>
                                        Could you check whether the Sagano railway still has seats on the 14:00?
                                    </sa-bubble-content>
                                </sa-bubble>
                            </sa-message-content>
                        </sa-message>
                    </sa-message-scroller-item>
                    <sa-message-scroller-item>
                        <sa-message>
                            <sa-message-avatar>
                                <sa-avatar src="/avatars/avatar-2.jpg" name="Mika Tanaka"/>
                            </sa-message-avatar>
                            <sa-message-content>
                                <sa-bubble variant="BubbleVariant.Secondary">
                                    <sa-bubble-content>
                                        Checking with the operator now - one moment.
                                    </sa-bubble-content>
                                </sa-bubble>
                            </sa-message-content>
                        </sa-message>
                    </sa-message-scroller-item>
                </sa-message-scroller-content>
            </sa-message-scroller-viewport>
            <sa-message-scroller-button/>
        </sa-message-scroller>
    </div>
    <div class="flex justify-center">
        <sa-button id="--message-scroller-receive" variant="ButtonVariant.Outline" size="ButtonSize.Small">
            <sa-icon name="message-circle"/>
            Receive a message
        </sa-button>
    </div>
</div>

<template id="--message-scroller-template">
    <sa-message-scroller-item>
        <sa-message>
            <sa-message-avatar>
                <sa-avatar src="/avatars/avatar-2.jpg" name="Mika Tanaka"/>
            </sa-message-avatar>
            <sa-message-content>
                <sa-bubble variant="BubbleVariant.Secondary">
                    <sa-bubble-content></sa-bubble-content>
                </sa-bubble>
            </sa-message-content>
        </sa-message>
    </sa-message-scroller-item>
</template>

<script>
    (() => {
        const transcript = document.getElementById("--message-scroller-transcript");
        const template = document.getElementById("--message-scroller-template");
        const replies = [
            "Two seats are still open on the 14:00 - carriage 3.",
            "Held them under booking VYG-4471-KX for the next hour.",
            "E-tickets are on their way to your inbox now.",
            "Anything else you would like me to sort out before you fly?",
        ];
        let next = 0;

        // Appending to the transcript is all the scroller needs: it watches the DOM, so the
        // same code works whether the markup comes from a fetch, an htmx swap or a template.
        document.getElementById("--message-scroller-receive").addEventListener("click", () => {
            const item = template.content.cloneNode(true);
            item.querySelector('[data-slot="bubble-content"]').textContent = replies[next % replies.length];
            transcript.append(item);
            next++;
        });
    })();
</script>
```
