// Minifies the admin panel's stylesheet into wwwroot without downleveling modern CSS.
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { transform } from "lightningcss";

const clientDir = join(dirname(fileURLToPath(import.meta.url)), "..");
const source = "css/client.css";
const target = "../wwwroot/stellar-admin-panel.css";
const targetPath = join(clientDir, target);

const css = readFileSync(join(clientDir, source), "utf8").replace(/^\uFEFF/, "");
const { code, warnings } = transform({
  filename: "stellar-admin-panel.css",
  code: Buffer.from(css),
  minify: true,
});
for (const warning of warnings) console.warn(`css warning: ${warning.message}`);

const output = code.toString("utf8");
mkdirSync(dirname(targetPath), { recursive: true });
let current;
try {
  current = readFileSync(targetPath, "utf8");
} catch {}
if (current !== output) writeFileSync(targetPath, output);
console.log(`${source} -> ${target}`);
