import { fn } from "@/api/fn";

export type Area = {
  label: string;
  country: string;
  west: number;
  south: number;
  east: number;
  north: number;
};
export type GoalKind = "reply" | "whatsapp" | "chithii" | "call" | "link";
export type Profile = {
  business: string;
  sells: string;
  idealCustomer: string;
  offer: string;
  kinds: string[];
  areas: Area[];
  goal: { kind: GoalKind; value: string | null };
  sender: {
    name: string;
    business: string;
    postalAddress: string;
    phone: string | null;
  };
  language: "en" | "bn";
  facts: string[];
  never: string;
  timeZone: string;
  mostNewPerDay: number;
  mostArticlesPerWeek: number;
};
export type Half = "customers" | "seo" | "system";
export type Week = Record<
  | "found"
  | "written"
  | "answered"
  | "interested"
  | "won"
  | "pages"
  | "articles",
  number
>;
export type Overview = {
  state: "off" | "working" | "paused";
  pausedAt: string | null;
  pauseReason: string | null;
  pausedBy: string | null;
  customersOn: boolean;
  seoOn: boolean;
  askCustomers: boolean;
  askSeo: boolean;
  askArticles: boolean;
  approvedAt: string | null;
  profile: Profile;
  canManage: boolean;
  needs: {
    id: number;
    half: Half;
    text: string;
    link: string | null;
    at: string;
  }[];
  waitingMessages: number;
  waitingChanges: number;
  week: Week;
  lastWeek: Week;
  next: string[];
  missing: {
    title: string;
    text: string;
    connect: string | null;
    to: "setup" | "website" | "google" | "alerts" | null;
  }[];
  connections: Record<
    "mailbox" | "ai" | "website" | "google" | "alerts" | "chithii",
    boolean
  >;
};
export type FeedItem = {
  id: number;
  at: string;
  half: Half;
  kind: string;
  text: string;
  link: string | null;
  needs: boolean;
  done: boolean;
};
export type Suggestion = {
  business: string;
  sells: string;
  idealCustomer: string;
  offer: string;
  facts: string[];
  customers: string[];
  city: string;
  postalAddress: string;
  phone: string;
  language: "en" | "bn";
};
type Project = { projectId: string };
type Done = { ok: boolean; message: string };

export const getAutopilot = fn<Project, Overview>("autopilot/get");
export const getClicks = fn<
  Project,
  { connected: boolean; now: number; before: number }
>("autopilot/clicks");
export const getFeed = fn<
  Project & { half: Half | null; before: number | null },
  { items: FeedItem[]; more: boolean }
>("autopilot/feed");
export const suggestProfile = fn<
  Project,
  { suggestion: Suggestion; source: string; message: string }
>("autopilot/suggest");
export const saveProfile = fn<Project & { profile: Partial<Profile> }, Done>(
  "autopilot/save",
);
export const startAutopilot = fn<
  Project & {
    customers: boolean;
    seo: boolean;
    askCustomers: boolean;
    askSeo: boolean;
    askArticles: boolean;
    samplesRead: boolean;
  },
  Done
>("autopilot/start");
export const switchAutopilot = fn<
  Project &
    Partial<
      Record<
        "customersOn" | "seoOn" | "askCustomers" | "askSeo" | "askArticles",
        boolean
      >
    >,
  Done
>("autopilot/switch");
export const pauseAutopilot = fn<Project, Done>("autopilot/pause");
export const resumeAutopilot = fn<Project, Done>("autopilot/resume");

// Answered by the finder and outreach parts; only what the setup needs.
export const finderKinds = fn<
  Project,
  { groups: { label: string; kinds: { id: string; label: string }[] }[] }
>("finder/kinds");
export const finderArea = fn<
  Project & { query: string },
  { ok: boolean; message: string | null; areas: Area[] }
>("finder/area");
export const finderRun = fn<Project, unknown>("finder/run");
export const finderStatus = fn<
  Project,
  { state: string; message: string | null; found: number }
>("finder/status");
export const sampleMessages = fn<
  Project,
  {
    samples: {
      leadId: string;
      leadName: string;
      subject: string;
      body: string;
    }[];
    message: string | null;
  }
>("messages/samples");
