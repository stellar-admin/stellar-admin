# Menu verification

Run ComponentPlayground on an available port, then run the browser checks using Node and system Chromium:

```bash
dotnet run --project sandbox/ComponentPlayground --no-launch-profile --urls http://localhost:5207
node util/menu/check.mjs http://localhost:5207
```

The script drives the `Demo/MenuItems` fixture with trusted mouse and keyboard input through the DevTools Protocol, since synthetic events skip a native button's activation. It checks that plain and link (`as-child`) items look the same in each playground theme, that shortcut hints render, that a click, Enter or Space runs a plain item once through the menu's `action` event and closes the menu, `close-on-select="false"`, disabled items, type-ahead, a submit button item posting its form by mouse but not by Enter or Space (ui-sdk runs a bound button through `select` without clicking it), a disabled submit button item not posting, link navigation, submenus and Escape. It starts and stops its own Chromium process; the playground remains running.

Set `CHROME_PATH` to override the Chromium executable.
