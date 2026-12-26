import { fileURLToPath } from "node:url";
import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import { tanstackRouter } from "@tanstack/router-plugin/vite";

const api = process.env.SEO_API_URL ?? "http://localhost:5080";
// Paths the .NET server answers itself, beside the app's own pages.
const proxied = ["/api", "/mcp", "/oauth", "/.well-known", "/r/", "/s/", "/e/", "/report-map", "/skills", "/f/"];

export default defineConfig({
  publicDir: "src/public",
  define: {
    "import.meta.env.BUILD_ID": JSON.stringify(new Date().toISOString()),
    "import.meta.env.AUTH_MODE": JSON.stringify("password"),
  },
  resolve: {
    alias: { "@": fileURLToPath(new URL("./src", import.meta.url)) },
  },
  plugins: [
    tanstackRouter({ target: "react", autoCodeSplitting: true }),
    react(),
    tailwindcss(),
  ],
  server: {
    port: 5173,
    strictPort: true,
    proxy: Object.fromEntries(proxied.map((path) => [path, { target: api }])),
  },
  build: { outDir: "dist", chunkSizeWarningLimit: 1500 },
});
