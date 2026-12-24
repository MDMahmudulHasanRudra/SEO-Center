// Rebuilds the function table in docs/api.md from the code.
// Usage: node scripts/api-table.mjs          (prints the table)
//        node scripts/api-table.mjs --write  (replaces the text between the markers in docs/api.md)
import { readFileSync, readdirSync, writeFileSync } from "node:fs";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";
const repo = join(dirname(fileURLToPath(import.meta.url)), "..");
const write = process.argv.includes("--write");
const apiDir = join(repo, "api/src/Seo.Api");
const scopeText = { project: "Needs a `projectId` you can open", user: "Signed in, no project", public: "Anyone" };
const rows = new Map(); // name -> {scope, file, contract, web}

// 1. contract list
for (const line of readFileSync(join(repo, "web/contracts/functions.tsv"), "utf8").split("\n")) {
  if (!line.trim()) continue;
  const [name, scope] = line.trim().split("\t");
  rows.set(name, { scope: scope.toLowerCase(), contract: true, web: [] });
}
// 2. server attributes (scope and file)
function walk(dir) {
  return readdirSync(dir, { withFileTypes: true }).flatMap((e) =>
    e.isDirectory() ? walk(join(dir, e.name)) : e.name.endsWith(".cs") ? [join(dir, e.name)] : []);
}
for (const file of walk(apiDir)) {
  const text = readFileSync(file, "utf8");
  for (const m of text.matchAll(/\[Rpc\("([^"]+)"(?:,\s*Scope\.(\w+))?\)\]/g)) {
    const name = m[1], scope = (m[2] ?? "Project").toLowerCase();
    const rel = file.slice(apiDir.length + 1).replaceAll("\\", "/");
    const old = rows.get(name) ?? { contract: false, web: [] };
    rows.set(name, { ...old, scope: old.scope ?? scope, file: rel });
  }
}
// 3. browser calls in web/src/api
const apiTs = join(repo, "web/src/api");
for (const f of readdirSync(apiTs).filter((f) => f.endsWith(".ts") && f !== "fn.ts")) {
  for (const m of readFileSync(join(apiTs, f), "utf8").matchAll(/fn<[\s\S]*?>\(\s*"([\w-]+\/\w+)"/g)) {
    const r = rows.get(m[1]);
    if (r) r.web.push(f); else rows.set(m[1], { scope: "project", web: [f], missing: true });
  }
}
const modules = new Map();
for (const [name, r] of rows) {
  const mod = name.split("/")[0];
  if (!modules.has(mod)) modules.set(mod, []);
  modules.get(mod).push({ name, ...r });
}
const out = [];
out.push(`Total: ${rows.size} functions (${[...rows.values()].filter((r) => r.contract).length} in the contract file, the rest used by the web app or defined on the server).`);
out.push("");
for (const mod of [...modules.keys()].sort((a, b) => a.toLowerCase().localeCompare(b.toLowerCase()))) {
  out.push(`### ${mod}`, "", "| Function | Who may call it | Defined in | Contract | Web file |", "| --- | --- | --- | --- | --- |");
  for (const r of modules.get(mod).sort((a, b) => a.name.localeCompare(b.name))) {
    out.push(`| \`${r.name}\` | ${scopeText[r.scope] ?? r.scope} | ${r.file ?? "?"} | ${r.contract ? "yes" : "no"} | ${r.web.length ? r.web.join(", ") : "-"} |`);
  }
  out.push("");
}
const table = out.join("\n");
if (write) {
  const doc = join(repo, "docs/api.md");
  const start = "<!-- functions:start -->", end = "<!-- functions:end -->";
  const text = readFileSync(doc, "utf8");
  const a = text.indexOf(start), b = text.indexOf(end);
  if (a < 0 || b < a) throw new Error("markers not found in docs/api.md");
  writeFileSync(doc, text.slice(0, a + start.length) + "\n\n" + table.trimEnd() + "\n\n" + text.slice(b));
} else process.stdout.write(table);
const missing = [...rows].filter(([, r]) => r.missing || !r.file).map(([n]) => n);
console.error("missing on server:", missing);
