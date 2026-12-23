import type { Vital } from "@/api/speed";

export const RATING = {
  good: { word: "Good", color: "var(--o-good)" },
  needs: { word: "Needs work", color: "var(--o-warn)" },
  poor: { word: "Poor", color: "var(--o-bad)" },
} as const;

export const VITALS: Record<string, { name: string; explain: string }> = {
  largest_contentful_paint: {
    name: "Main content appears (LCP)",
    explain: "How long until the biggest thing on screen shows.",
  },
  interaction_to_next_paint: {
    name: "Reaction to taps and clicks (INP)",
    explain: "How long the page takes to respond.",
  },
  cumulative_layout_shift: {
    name: "Layout jumps (CLS)",
    explain: "How much things move while you read. Lower is better.",
  },
  first_contentful_paint: {
    name: "First thing appears (FCP)",
    explain: "How long the screen stays blank.",
  },
  experimental_time_to_first_byte: {
    name: "Server answers (TTFB)",
    explain: "How long your server takes to start replying.",
  },
};

export const LAB: [string, string][] = [
  ["firstContentfulPaint", "First thing appears"],
  ["largestContentfulPaint", "Main content appears"],
  ["totalBlockingTime", "Page frozen while loading"],
  ["cumulativeLayoutShift", "Layout jumps"],
  ["speedIndex", "How fast the screen fills"],
  ["timeToInteractive", "Ready to use"],
];

export function labRating(score: number): Vital["rating"] {
  return score >= 90 ? "good" : score >= 50 ? "needs" : "poor";
}

export function vitalText(key: string, value: number) {
  if (key === "cumulative_layout_shift") return value.toFixed(2);
  return value >= 1000
    ? `${(value / 1000).toFixed(1)} s`
    : `${Math.round(value)} ms`;
}

/** Google writes its advice in Markdown; keep the words. */
export const plain = (text: string) =>
  text.replace(/\[([^\]]*)\]\([^)]*\)/g, "$1").replaceAll("`", "");

export const shortUrl = (url: string) =>
  url.replace(/^https?:\/\//, "").replace(/\/$/, "");

export const when = (iso: string) =>
  new Date(iso).toLocaleString(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  });
