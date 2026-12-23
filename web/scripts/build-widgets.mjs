// Builds the page behind embed links and MCP tool results: one HTML file with its script and styles inside.
// The server reads it from the wwwroot folder's sibling, so it is written beside dist, not into it.
import { mkdir, writeFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
import { build } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";

const result = await build({
  configFile: false,
  publicDir: false,
  logLevel: "warn",
  resolve: { alias: { "@": fileURLToPath(new URL("../src", import.meta.url)) } },
  plugins: [react(), tailwindcss()],
  define: { "process.env.NODE_ENV": JSON.stringify("production"), "import.meta.env.AUTH_MODE": JSON.stringify("password") },
  build: {
    write: false,
    cssCodeSplit: false,
    lib: { entry: "src/client/widgets/main.tsx", formats: ["iife"], name: "SeoWidgets" },
  },
});
const files = [result].flat().flatMap((item) => item.output);
const script = files.filter((f) => f.type === "chunk").map((f) => f.code).join("\n");
const css = files.filter((f) => f.type === "asset" && f.fileName.endsWith(".css")).map((f) => String(f.source)).join("\n");
if (!script || !css) throw new Error("The widget build produced no script or styles");
const html = `<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>SEO</title><style>${css.replaceAll("</style", "<\\/style")}</style></head><body><div id="root"></div><script>${script.replaceAll("</script", "<\\/script")}</script></body></html>`;
const folder = new URL("../../api/src/Seo.Api/Assets/", import.meta.url);
await mkdir(folder, { recursive: true });
await writeFile(new URL("widget.html", folder), html);
console.log(`widget.html ${(html.length / 1024).toFixed(0)} KB`);
