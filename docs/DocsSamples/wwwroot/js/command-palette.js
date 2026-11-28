(() => {
  const dialog = document.getElementById("docs-sample-command");
  const shortcut = document.getElementById("docs-sample-command-shortcut");
  if (!dialog) return;

  const platform = navigator.userAgentData?.platform ?? navigator.platform;
  const mac = /mac|iphone|ipad/i.test(platform);
  if (mac && shortcut) {
    shortcut.querySelector("kbd").textContent = "⌘";
  }

  // The trigger opens the palette with ⌘K on macOS, Ctrl+K elsewhere; running an item closes it
  document.getElementById("docs-sample-command-list").addEventListener("action", () => (dialog.open = false));
})();
