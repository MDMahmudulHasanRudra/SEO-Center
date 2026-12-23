import { fn } from "@/api/fn";

export type SpeedDevice = "mobile" | "desktop";

export type SpeedRun = {
  id: string;
  url: string;
  strategy: SpeedDevice;
  status: "running" | "done" | "failed";
  source: "google" | "dataforseo" | "sample";
  error: string | null;
  performance: number | null;
  accessibility: number | null;
  bestPractices: number | null;
  seo: number | null;
  createdAt: string;
};

export type SpeedOverview = {
  source: SpeedRun["source"] | null;
  visitorData: boolean;
  homepage: string;
  pages: string[];
  runs: SpeedRun[];
};

export type SpeedReport = {
  finalUrl: string;
  metrics: Record<
    string,
    { score: number | null; displayValue: string | null }
  >;
  issues: {
    category: string;
    auditKey: string;
    title: string;
    description: string;
    displayValue: string | null;
    impactMs: number | null;
    impactBytes: number | null;
    severity: string;
  }[];
};

export type Vital = {
  key: string;
  value: number;
  rating: "good" | "needs" | "poor";
  history: { date: string; value: number | null }[];
};

export type FieldData = {
  scope: "page" | "site";
  lastDate: string | null;
  vitals: Vital[];
};

export type SpeedVitals = {
  ok: boolean;
  message: string | null;
  mobile: FieldData | null;
  desktop: FieldData | null;
};

export const getSpeedOverview = fn<{ projectId: string }, SpeedOverview>(
  "speed/overview",
);
export const runSpeedTest = fn<
  { projectId: string; url: string },
  { ok: boolean; message: string | null; url: string | null }
>("speed/run");
export const getSpeedReport = fn<
  { projectId: string; id: string },
  SpeedReport
>("speed/report");
export const getSpeedVitals = fn<
  { projectId: string; url: string },
  SpeedVitals
>("speed/vitals");
