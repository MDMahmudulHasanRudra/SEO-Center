import { fn } from "@/api/fn";

export type AlertKind = "monitor" | "audit" | "search" | "weekly" | "autopilot";

export type AlertChannel = {
  id: string;
  name: string;
  connected: boolean;
  on: boolean;
  kinds: AlertKind[];
};

export type AlertSettings = {
  userEmail: string;
  channels: AlertChannel[];
  log: {
    channel: string;
    title: string;
    status: "waiting" | "sent" | "failed" | "skipped";
    error: string | null;
    at: string;
  }[];
};

export const getAlerts = fn<{ projectId: string }, AlertSettings>("alerts/get");
export const setAlert = fn<
  { projectId: string; channel: string; on: boolean; kinds?: AlertKind[] },
  AlertSettings
>("alerts/set");
export const testAlert = fn<
  { projectId: string; channel: string },
  { ok: boolean; message: string }
>("alerts/test");
