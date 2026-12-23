import { fn } from "@/api/fn";

export type Monitor =
  | { on: false; domain: string | null }
  | {
      on: true;
      domain: string;
      state: "unknown" | "up" | "down";
      since: string | null;
      checkedAt: string | null;
      statusCode: number | null;
      ms: number | null;
      message: string | null;
      noindex: boolean;
      robotsBlocked: boolean;
      sslExpires: string | null;
      domainExpires: string | null;
      domainManual: boolean;
      uptime: number | null;
      points: { at: string; ok: boolean; ms: number | null }[];
      events: { at: string; text: string }[];
    };

export const getMonitor = fn<{ projectId: string; hours: number }, Monitor>(
  "monitor/get",
);
export const startMonitor = fn<{ projectId: string }, null>("monitor/start");
export const stopMonitor = fn<{ projectId: string }, null>("monitor/stop");
export const setDomainExpiry = fn<
  { projectId: string; date: string | null },
  null
>("monitor/setDomainExpiry");
