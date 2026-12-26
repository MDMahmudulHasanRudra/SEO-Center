import { fn } from "@/api/fn";

export type LeadStage =
  "new" | "contacted" | "replied" | "interested" | "won" | "lost";
export type LeadFilter = {
  projectId: string;
  search?: string;
  stage?: string;
  category?: string;
  city?: string;
  email?: boolean;
  phone?: boolean;
  website?: boolean;
  minScore?: number;
  sort?: string;
  ascending?: boolean;
  page?: number;
};
export type LeadShort = {
  id: string;
  name: string;
  domain: string | null;
  email: string | null;
  phone: string | null;
  website: string | null;
  city: string | null;
  category: string | null;
  score: number | null;
  stage: LeadStage;
  stageAt: string;
  value: number | null;
  currency: string | null;
  createdAt: string;
};
export type LeadList = {
  rows: LeadShort[];
  total: number;
  page: number;
  pageSize: number;
  numbers: {
    newThisWeek: number;
    writtenTo: number;
    answered: number;
    interested: number;
    won: number;
    all: number;
  };
  categories: string[];
  cities: string[];
  canRemove: boolean;
};
export type LeadBoard = {
  columns: { stage: LeadStage; total: number; rows: LeadShort[] }[];
};
export type LeadDetails = {
  lead: Omit<LeadShort, "stage"> & {
    stage: LeadStage;
    emailKind: string | null;
    country: string | null;
    address: string | null;
    source: string;
    sourceUrl: string | null;
    licence: string | null;
    reasons: string[];
    contacts: {
      kind: string;
      value: string;
      sourceUrl: string;
      at: string;
    }[];
    signals: { id: string; text: string; url: string; at: string }[];
    lostReason: string | null;
    consent: { at: string; words: string; channel: string } | null;
    checkedAt: string | null;
    chithiiId: string | null;
  };
  events: { at: string; kind: string; text: string; by: string | null }[];
  blocked: boolean;
  call: string | null;
  whatsapp: string | null;
  canRemove: boolean;
};
export type LeadRow = Partial<
  Record<
    | "name"
    | "website"
    | "email"
    | "phone"
    | "city"
    | "country"
    | "address"
    | "category"
    | "note",
    string
  >
>;
export type ImportResult = {
  added: number;
  duplicates: number;
  blocked: number;
  empty: number;
  blockedNames: string[];
};

type One = { projectId: string; id: string };
type Done = { ok: boolean };

export const listLeads = fn<LeadFilter, LeadList>("leads/list");
export const leadBoard = fn<LeadFilter, LeadBoard>("leads/board");
export const getLead = fn<One, LeadDetails>("leads/get");
export const moveLead = fn<
  One & { stage: LeadStage; reason?: string },
  { moved: boolean }
>("leads/move");
export const addLeadNote = fn<One & { text: string }, Done>("leads/note");
export const setLeadValue = fn<
  One & { value: number | null; currency?: string },
  Done
>("leads/value");
export const blockLead = fn<One, Done>("leads/block");
export const deleteLead = fn<One & { neverAgain: boolean }, Done>(
  "leads/delete",
);
export const addLead = fn<
  { projectId: string; lead: LeadRow },
  { ok: boolean; message: string; id: string | null }
>("leads/add");
export const importLeads = fn<
  { projectId: string; rows: LeadRow[]; country?: string; preview: boolean },
  ImportResult
>("leads/import");
export const exportLeads = fn<LeadFilter, { csv: string; count: number }>(
  "leads/export",
);
