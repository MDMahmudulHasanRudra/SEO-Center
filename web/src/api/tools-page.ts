import { fn } from "@/api/fn";

/** Every tool answers either with its result or with a sentence saying why not. */
export type ToolAnswer<T> = ({ ok: true } & T) | { ok: false; message: string };

export type PageFix = {
  id: string;
  severity: "critical" | "warning" | "info";
  title: string;
  why: string;
  how: string;
};
export type PageWord = { text: string; count: number; percent: number };
export type PageReport = {
  url: string;
  score: number;
  band: "Good" | "Needs work" | "Poor";
  fixes: PageFix[];
  good: string[];
  title: string;
  description: string;
  words: number;
  topWords: PageWord[];
  topPairs: PageWord[];
  topTriples: PageWord[];
  imagesWithoutDescription: string[];
  largeImages: { url: string; bytes: number }[];
  keyword: { where: string; found: boolean }[] | null;
};

export type PagePreview = {
  url: string;
  title: string;
  description: string;
  siteName: string;
  ogTitle: string;
  ogDescription: string;
  image: string;
  twitterCard: string;
  picture: {
    works: boolean;
    width: number | null;
    height: number | null;
    bytes: number | null;
  } | null;
};

export type LinkResult = {
  url: string;
  text: string;
  state: "ok" | "moved" | "broken" | "unsure";
  status: number | null;
  note: string | null;
  finalUrl: string | null;
};
export type LinkReport = { url: string; found: number; links: LinkResult[] };

export type RedirectReport = {
  hops: { url: string; status: number; location: string | null; ms: number }[];
  final: string | null;
  findings: { state: "good" | "warn"; text: string }[];
  variants: {
    url: string;
    final: string | null;
    status: number | null;
    hops: number;
    problem: string | null;
  }[];
  headers: {
    name: string;
    state: "good" | "warn" | "info";
    value: string | null;
    advice: string;
  }[];
};

export const checkPage = fn<
  { projectId: string; url: string; keyword?: string },
  ToolAnswer<PageReport>
>("tools-page/checkPage");
export const previewPage = fn<
  { projectId: string; url: string },
  ToolAnswer<PagePreview>
>("tools-page/preview");
export const checkLinks = fn<
  { projectId: string; url: string },
  ToolAnswer<LinkReport>
>("tools-page/checkLinks");
export const checkRedirects = fn<
  { projectId: string; url: string },
  ToolAnswer<RedirectReport>
>("tools-page/checkRedirects");
