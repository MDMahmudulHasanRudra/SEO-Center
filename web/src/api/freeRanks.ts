import { fn } from "@/api/fn";

export type FreeRankNumbers = {
  position: number | null;
  change7: number | null;
  change28: number | null;
  latestPosition: number | null;
  latestDay: string | null;
  clicks: number;
  impressions: number;
  /** One entry per day, oldest first; null means Google did not report the site. */
  chart: (number | null)[];
};

export type LiveCheck = {
  checkedAt: string;
  country: string;
  place: string | null;
  device: "desktop" | "mobile";
  pages: number;
  position: number | null;
  url: string | null;
};

export type FreeRankKeyword = {
  id: string;
  keyword: string;
  page: string | null;
  pending: boolean;
  numbers: FreeRankNumbers;
  check: LiveCheck | null;
};

export type FreeRanks = {
  website: string | null;
  connected: boolean;
  syncing: boolean;
  error: string | null;
  dataDay: string | null;
  ownCountry: string;
  ownCountryOnly: boolean;
  live: { connected: boolean; used: number; budget: number; left: number };
  keywords: FreeRankKeyword[];
};

export type Suggestion = {
  keyword: string;
  clicks: number;
  impressions: number;
  position: number | null;
};

type Project = { projectId: string };

export const getFreeRanks = fn<Project, FreeRanks>("freeRanks/get");
export const addFreeRanks = fn<
  Project & { keywords: string[] },
  { added: number; overLimit: number }
>("freeRanks/add");
export const removeFreeRanks = fn<
  Project & { ids: string[] },
  { removed: number }
>("freeRanks/remove");
export const setFreeRankPlace = fn<
  Project & { ownCountryOnly: boolean },
  { ok: boolean }
>("freeRanks/setPlace");
export const refreshFreeRanks = fn<Project, { ok: boolean }>(
  "freeRanks/refresh",
);
export const getFreeRankSuggestions = fn<
  Project,
  { items: Suggestion[]; message: string | null }
>("freeRanks/suggestions");
export const getFreeRankHistory = fn<
  Project,
  {
    keyword: string;
    date: string;
    position: number;
    clicks: number;
    impressions: number;
  }[]
>("freeRanks/history");
export const checkFreeRankLive = fn<
  Project & {
    id: string;
    device: "desktop" | "mobile";
    place?: string;
    pages: number;
  },
  {
    ok: boolean;
    message: string | null;
    position: number | null;
    used: number;
    left: number;
  }
>("freeRanks/checkLive");
