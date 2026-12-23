import { fn } from "@/api/fn";

type Input = { projectId: string; url: string };
/** `ok: false` carries the reason in plain words. */
export type Answer<T> = (T & { ok: true }) | { ok: false; message: string };

export type BotGroup = "search" | "aiSearch" | "aiUser" | "aiTraining";
export type Bot = {
  name: string;
  owner: string;
  group: BotGroup;
  note: string | null;
};
export type Verdict = {
  allowed: boolean;
  line: string | null;
  lineNumber: number | null;
  group: string | null;
};
export type RobotsReport = {
  pageUrl: string;
  robotsUrl: string;
  status: number;
  state: "found" | "missing" | "unavailable" | "unreachable";
  summary: string;
  text: string | null;
  sitemaps: string[];
  warnings: string[];
  rows: (Bot & { home: Verdict; page: Verdict | null })[];
  checkedOn: string;
};

export type Problem = { level: "error" | "warning" | "tip"; text: string };
export type SitemapReport = {
  found: boolean;
  files: { url: string; kind: string; count: number; problems: Problem[] }[];
  totalUrls: number;
  problems: Problem[];
  sample: { url: string; status: number; problem: string | null }[];
  partial: boolean;
};
export type SitemapFile = {
  xml: string;
  count: number;
  source: "check" | "crawl";
  note: string;
};

export type SchemaReport = {
  blocks: number;
  items: {
    type: string;
    name: string | null;
    known: boolean;
    missing: string[];
    recommended: string[];
    notes: string[];
  }[];
  errors: { block: number; message: string }[];
  url: string | null;
};

export type HreflangReport = {
  url: string;
  tags: { lang: string; url: string; status: number; problems: string[] }[];
  problems: Problem[];
  partial: boolean;
};

export type LlmsDraft = { text: string; pages: number; exists: boolean };

export const getBots = fn<{ projectId: string }, Bot[]>("tools-site/getBots");
export const checkRobots = fn<Input, Answer<RobotsReport>>(
  "tools-site/checkRobots",
);
export const checkSitemap = fn<Input, Answer<SitemapReport>>(
  "tools-site/checkSitemap",
);
export const makeSitemap = fn<Input, Answer<SitemapFile>>(
  "tools-site/makeSitemap",
);
export const checkSchema = fn<
  { projectId: string; url?: string; code?: string },
  Answer<SchemaReport>
>("tools-site/checkSchema");
export const checkHreflang = fn<Input, Answer<HreflangReport>>(
  "tools-site/checkHreflang",
);
export const draftLlms = fn<Input, Answer<LlmsDraft>>("tools-site/draftLlms");
