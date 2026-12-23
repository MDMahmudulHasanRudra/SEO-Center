import { fn } from "@/api/fn";

export type LinkRow = {
  website: string;
  source: string;
  target: string;
  anchor: string;
  /** How many pages of that website link to you (summary exports only). */
  pages: number | null;
  origin: string;
  new: boolean;
  lost: boolean;
};

export type SiteLinks = {
  domain: string;
  looks: { origin: string; at: string; complete: boolean; found: number }[];
  rows: LinkRow[];
  truncated: boolean;
};

type Outcome = { ok: boolean; message: string };

export const getSiteLinks = fn<{ projectId: string }, SiteLinks>(
  "bing/getLinks",
);
export const refreshBingLinks = fn<{ projectId: string }, Outcome>(
  "bing/refreshLinks",
);
export const importLinks = fn<{ projectId: string; text: string }, Outcome>(
  "bing/importLinks",
);
export const getBingSearches = fn<
  { projectId: string },
  {
    ok: boolean;
    message: string | null;
    from: string | null;
    to: string | null;
    rows: {
      query: string;
      clicks: number;
      impressions: number;
      position: number | null;
    }[];
  }
>("bing/getSearches");
export const getIndexNowHistory = fn<
  { projectId: string },
  {
    sends: {
      at: string;
      host: string;
      urlCount: number;
      urls: string;
      ok: boolean;
      message: string;
    }[];
  }
>("indexnow/getIndexNowHistory");
