import { fn } from "@/api/fn";

export type FormSettings = {
  language: "en" | "bn";
  color: string;
  title: string;
  intro: string;
  button: string;
  consent: string;
  thanks: string;
  contact: boolean;
  check: boolean;
  whatsapp: string;
  phone: string;
  domains: string[];
};

export type Forms = {
  enabled: boolean;
  key: string | null;
  settings: FormSettings;
  defaults: Record<"en" | "bn", Record<string, string>>;
  domain: string | null;
  address: string | null;
  canEdit: boolean;
  entries: {
    id: string;
    kind: "contact" | "check" | "test";
    name: string;
    contact: string;
    message: string | null;
    website: string | null;
    leadId: string | null;
    at: string;
  }[];
};

type Result = { ok: boolean; message: string };

export const getForms = fn<{ projectId: string }, Forms>("forms/get");
export const saveForms = fn<
  { projectId: string; enabled: boolean; settings: FormSettings },
  Result
>("forms/save");
export const testForms = fn<{ projectId: string }, Result>("forms/test");
