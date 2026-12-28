// Builds the stylesheets into ../wwwroot. The sources are plain CSS, and native nesting and colour
// functions stay as written (see the browser baseline in the readme); lightningcss minifies the
// concatenated bundle without downleveling.
//
//   stellar-admin.css                   the layer order, reset.css, tokens.css, structure.css and
//                                       every components/*.css file in name order, so a component
//                                       never relies on another's file order and out-ranks another
//                                       component's part by selector instead
//   stellar-admin.tailwind.css          css/tailwind-adapter.css, as it is
//   stellar-admin.theme-variables.json  css/theme-variables.json, the theme variable manifest for
//                                       tools such as the website's theme builder, after checking it
//                                       against tokens.css
//
//   node ./scripts/build-css.mjs

import { readdirSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { transform } from "lightningcss";

const css = resolve(import.meta.dirname, "../css");
const wwwroot = resolve(import.meta.dirname, "../../wwwroot");

const cssFiles = (folder) =>
  readdirSync(resolve(css, folder))
    .filter((file) => file.endsWith(".css"))
    .sort();
const read = (path) => readFileSync(resolve(css, path), "utf8").replace(/^﻿/, "");

// Writes only on change, so the build's up-to-date check and static asset fingerprints stay stable.
function write(path, content) {
  const output = resolve(wwwroot, path);
  let current;
  try {
    current = readFileSync(output, "utf8");
  } catch {}
  if (current !== content) writeFileSync(output, content);
  console.log(`css: ${path}`);
}

const header =
  "@layer ui-sdk, theme, base, sa.reset, sa.tokens, sa.components, components, sa.theme, sa.overrides, utilities;\n";
const sources = ["reset.css", "tokens.css", "structure.css", ...cssFiles("components").map((file) => `components/${file}`)];
const combined = header + sources.map((path) => `\n/* ${path} */\n${read(path).trim()}\n`).join("");
const { code, warnings } = transform({
  filename: "stellar-admin.css",
  code: Buffer.from(combined),
  minify: true,
});
for (const warning of warnings) console.warn(`css warning: ${warning.message}`);
write("stellar-admin.css", code.toString("utf8"));

write("stellar-admin.tailwind.css", read("tailwind-adapter.css"));

write("stellar-admin.theme-variables.json", JSON.stringify(checkThemeVariables(JSON.parse(read("theme-variables.json"))), null, 2) + "\n");

// Fails the build when the manifest and the stylesheet disagree: every theme variable declared on the
// theme variable :root block of tokens.css (above its fixed tokens) has an entry with the same default,
// and every manifest entry matches a declared theme variable.
function checkThemeVariables(manifest) {
  const errors = [];
  const normalize = (value) => value.replace(/\s+/g, " ").trim();
  const declarations = (text) =>
    new Map(
      [...text.replace(/\/\*[\s\S]*?\*\//g, "").matchAll(/(--sa-[\w-]+)\s*:\s*([^;]+);/g)].map((m) => [m[1], normalize(m[2])]),
    );

  const tokens = read("tokens.css");
  const start = tokens.indexOf(":root {", tokens.indexOf("@layer sa.tokens {"));
  const block = tokens.slice(start, tokens.indexOf("\n  }", start));
  const fixedAt = block.indexOf("/* Fixed tokens */");
  if (start < 0 || fixedAt < 0) throw new Error("variables: cannot find the variable block in tokens.css");
  const variables = declarations(block.slice(0, fixedAt));

  const groups = new Set(manifest.groups.map((group) => group.id));
  const entries = new Map();
  for (const variable of manifest.variables) {
    if (entries.has(variable.name)) errors.push(`${variable.name}: listed twice`);
    entries.set(variable.name, variable);
    if (!groups.has(variable.group)) errors.push(`${variable.name}: unknown group ${variable.group}`);
    if (!["color", "number", "length", "choice", "font", "switch"].includes(variable.type)) errors.push(`${variable.name}: unknown type ${variable.type}`);
    if ((variable.type === "choice" || variable.type === "font") && !variable.choices?.length) errors.push(`${variable.name}: no choices`);
    if ((variable.type === "number" || variable.type === "length") && [variable.min, variable.max, variable.step].some((n) => typeof n !== "number"))
      errors.push(`${variable.name}: needs min, max and step`);

    const declared = variables.get(variable.name);
    if (declared === undefined) errors.push(`${variable.name}: not a variable in tokens.css`);
    else if (normalize(variable.default) !== declared) errors.push(`${variable.name}: default ${variable.default}, tokens.css has ${declared}`);
    if (variable.choices && !variable.choices.some((choice) => choice.value === variable.default)) errors.push(`${variable.name}: the default is not a choice`);
  }
  for (const name of variables.keys()) if (!entries.has(name)) errors.push(`${name}: a variable in tokens.css without a manifest entry`);

  if (errors.length) throw new Error(`theme-variables.json disagrees with the stylesheets:\n  ${errors.join("\n  ")}`);
  return manifest;
}
