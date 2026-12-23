import { type StoredLighthousePayload } from "@/server/lib/lighthouseStoredPayload";
export declare const requestCategories: readonly ["performance", "accessibility", "best_practices", "seo"];
export type LighthouseStrategy = "mobile" | "desktop";
export declare function parseDataforseoLighthousePayload(payload: unknown, input: {
    url: string;
    strategy: LighthouseStrategy;
}): StoredLighthousePayload;
