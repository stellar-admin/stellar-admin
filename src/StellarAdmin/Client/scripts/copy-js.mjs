// Copies vendored scripts from node_modules and minifies the admin panel's own script into wwwroot.
import { copyFileSync, mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { minifySync } from "oxc-minify";

const clientDir = join(dirname(fileURLToPath(import.meta.url)), "..");

const copiedFiles = [["node_modules/htmx.org/dist/htmx.min.js", "../wwwroot/htmx.min.js"]];

for (const [source, target] of copiedFiles) {
  const targetPath = join(clientDir, target);
  mkdirSync(dirname(targetPath), { recursive: true });
  copyFileSync(join(clientDir, source), targetPath);
  console.log(`${source} -> ${target}`);
}

const minifiedFiles = [["js/stellar-admin-panel.js", "../wwwroot/stellar-admin-panel.js"]];

for (const [source, target] of minifiedFiles) {
  const sourceText = readFileSync(join(clientDir, source), "utf8").replace(/^\uFEFF/, "");
  const result = minifySync(source, sourceText, { module: false, sourcemap: false });
  if (result.errors.length) {
    throw new Error(
      `Failed to minify ${source}:\n${result.errors.map((e) => e.message).join("\n")}`,
    );
  }

  const targetPath = join(clientDir, target);
  mkdirSync(dirname(targetPath), { recursive: true });
  let current;
  try {
    current = readFileSync(targetPath, "utf8");
  } catch {}
  if (current !== result.code) writeFileSync(targetPath, result.code);
  console.log(`${source} -> ${target}`);
}
