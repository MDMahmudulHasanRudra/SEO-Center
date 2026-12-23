import { defineConfig } from "vite";

// The one script a report may run: the rank map widget. Leaflet is bundled in, so a report loads nothing else.
export default defineConfig({
  publicDir: false,
  build: {
    lib: {
      entry: "src/report-widgets/rank-grid.ts",
      name: "SeoReportWidgets",
      formats: ["iife"],
      fileName: () => "v1.js",
    },
    outDir: "src/public/report-widgets",
    emptyOutDir: true,
    assetsInlineLimit: 16384,
  },
});
