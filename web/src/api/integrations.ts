import { fn } from "@/api/fn";

export type IntegrationStatus = "on" | "off" | "problem";

export type IntegrationField = {
  key: string;
  label: string;
  kind: "secret" | "text" | "select" | "file";
  placeholder: string | null;
  help: string | null;
  required: boolean;
  pattern: string | null;
  patternHelp: string | null;
  choices: { value: string; label: string }[] | null;
  default: string | null;
  isSet: boolean;
  /** The saved text, or the last four characters of a secret. */
  hint: string | null;
};

export type Integration = {
  /** Whether this person may connect, change or remove it. */
  canManage: boolean;
  /** One for the whole server; every other service each team connects itself. */
  shared: boolean;
  id: string;
  name: string;
  group: "start" | "google" | "ai" | "customers" | "data" | "alerts" | "advanced";
  summary: string;
  unlocks: string[];
  cost: "free" | "freeTier" | "paid";
  costNote: string;
  steps: { text: string; url: string | null; urlLabel: string | null }[];
  recommended: boolean;
  /** Its place in the free setup, or null. */
  rank: number | null;
  minutes: number | null;
  keyPage: string | null;
  fields: IntegrationField[];
  status: IntegrationStatus;
  /** What the last test said. */
  message: string | null;
  /** The value comes from the server's .env file, not from this page. */
  fromFile: boolean;
  updatedAt: string | null;
  checkedAt: string | null;
  checks: { ok: boolean; message: string; at: string }[];
};

type TestResult = { ok: boolean; message: string; fix: string | null };

export const listIntegrations = fn<
  Record<string, never>,
  { canManage: boolean; runsServer: boolean; items: Integration[] }
>("integrations/list");
export const saveIntegration = fn<
  { id: string; values: Record<string, string>; anyway?: boolean },
  TestResult & { canSaveAnyway: boolean; item?: Integration }
>("integrations/save");
export const testIntegration = fn<
  { id: string },
  TestResult & { item: Integration }
>("integrations/test");
export const removeIntegration = fn<{ id: string }, Integration>(
  "integrations/remove",
);

/** Choices come back when the pasted key could belong to more than one service. */
export const quickConnect = fn<
  { text: string; choice?: string },
  TestResult & {
    choices?: { id: string; label: string; replaces: boolean }[];
    item?: Integration;
  }
>("integrations/quick");
export const startOpenRouter = fn<
  { back: string },
  { ok: boolean; message: string; url: string | null }
>("integrations/openrouter");
export const speedSignIn = fn<
  Record<string, never>,
  TestResult & { item?: Integration }
>("integrations/speedSignIn");
