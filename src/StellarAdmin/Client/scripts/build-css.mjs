// Copies the admin panel's stylesheet into wwwroot.
import { copyFileSync, mkdirSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const clientDir = join(dirname(fileURLToPath(import.meta.url)), "..");
const source = "css/client.css";
const target = "../wwwroot/stellar-admin-panel.css";
const targetPath = join(clientDir, target);

mkdirSync(dirname(targetPath), { recursive: true });
copyFileSync(join(clientDir, source), targetPath);
console.log(`${source} -> ${target}`);
