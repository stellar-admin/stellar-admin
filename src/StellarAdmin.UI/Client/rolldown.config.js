import fs from "node:fs";
import path from "node:path";
import { defineConfig } from "rolldown";

const outDir = path.resolve("../wwwroot/js");

// One shared ES-module build emits a small entry per interactive component under wwwroot/js/
// plus content-hashed shared chunks under wwwroot/js/chunks/. Each component's tag helper renders
// a <script type="module"> for its own entry, so pages download only the JS for components they
// actually use.
export default defineConfig({
  input: {
    accordion: "@ui-sdk/web/accordion",
    "alert-dialog": "js/entries/alert-dialog.js",
    avatar: "@ui-sdk/web/avatar",
    carousel: "@ui-sdk/web/carousel",
    collapsible: "@ui-sdk/web/collapsible",
    "collection-editor": "js/web-components/ui-sa-collection-editor.js",
    command: "@ui-sdk/web/command",
    dialog: "js/entries/dialog.js",
    diff: "js/entries/diff.js",
    "icon-picker": "js/web-components/ui-sa-icon-picker.js",
    image: "js/entries/image.js",
    "image-upload": "js/web-components/ui-sa-image-upload.js",
    menu: "js/entries/menu.js",
    menubar: "@ui-sdk/web/menubar",
    "message-scroller": "@ui-sdk/web/scroll-area",
    "otp-input": "@ui-sdk/web/otp-input",
    popover: "js/entries/popover.js",
    progress: "@ui-sdk/web/progress",
    questionnaire: "js/web-components/ui-sa-questionnaire.js",
    repeater: "js/web-components/ui-sa-repeater.js",
    "rich-text-editor": "js/entries/rich-text-editor.js",
    "segmented-control": "@ui-sdk/web/segmented-control",
    select: "@ui-sdk/web/select",
    sidebar: "js/web-components/ui-sa-sidebar.js",
    slider: "@ui-sdk/web/slider",
    table: "js/web-components/ui-sa-table.js",
    tabs: "@ui-sdk/web/tabs",
    toast: "js/entries/toast.js",
    tooltip: "js/entries/tooltip.js",
  },
  preserveEntrySignatures: false,
  plugins: [
    {
      name: "clean-js-out-dir",
      buildStart() {
        fs.rmSync(outDir, { recursive: true, force: true });
      },
    },
    {
      name: "no-entry-to-entry-imports",
      generateBundle(_, bundle) {
        const entryFiles = new Set(
          Object.values(bundle)
            .filter((item) => item.type === "chunk" && item.isEntry)
            .map((item) => item.fileName),
        );
        for (const item of Object.values(bundle)) {
          if (item.type !== "chunk") continue;
          for (const target of [...item.imports, ...item.dynamicImports]) {
            if (entryFiles.has(target)) {
              throw new Error(
                `${item.fileName} imports entry "${target}". Wrap shared entries in js/entries/ so shared code lives in chunks/.`,
              );
            }
          }
        }
      },
    },
  ],
  output: {
    dir: outDir,
    format: "esm",
    minify: true,
    sourcemap: true,
    entryFileNames: "[name].js",
    chunkFileNames: "chunks/[name]-[hash].js",
    codeSplitting: {
      // Keep chunk groups non-recursive so higher-priority popup/sheet chunks don't pull the
      // shared ui-sdk runtime into themselves and force non-popup components (like sidebar) to
      // download popup positioning code.
      includeDependenciesRecursively: false,
      groups: [
        { name: "ui-sdk-sheet", test: /sheet-presentation/, priority: 50 },
        {
          name: "ui-sdk-popups",
          test: /@ui-sdk\/(core\/dist\/foundation\/popups\/(?!layers)|web\/dist\/popup)/,
          minShareCount: 2,
          priority: 40,
        },
        {
          name: "ui-sdk-lists",
          test: /@ui-sdk\/core\/dist\/foundation\/lists/,
          minShareCount: 2,
          priority: 35,
        },
        { name: "ui-sdk-runtime", minShareCount: 10, priority: 30 },
      ],
    },
  },
});
