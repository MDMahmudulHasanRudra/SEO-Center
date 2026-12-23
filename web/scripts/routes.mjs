// Rebuilds src/routeTree.gen.ts after a route file was added or removed.
import { createRequire } from "node:module";
import { pathToFileURL } from "node:url";

const plugin = createRequire(import.meta.url).resolve("@tanstack/router-plugin/vite");
const generator = createRequire(plugin).resolve("@tanstack/router-generator");
const { Generator, getConfig } = await import(pathToFileURL(generator));
const root = process.cwd();
await new Generator({ config: getConfig({ target: "react", autoCodeSplitting: true }, root), root }).run();
