type PreflightLevel = "ok" | "info" | "warn" | "fail";
type PreflightItem = {
    key: "auth" | "dataforseo" | "gsc" | "ai" | "rendering" | "runtime";
    name: string;
    level: PreflightLevel;
    message: string;
};
type PreflightResult = {
    items: PreflightItem[];
    failed: boolean;
};
type EnvRecord = Record<string, string | undefined>;
export declare function runSelfhostChecks(env: EnvRecord): PreflightItem[];
export declare function runSelfhostPreflight(env: EnvRecord): PreflightResult;
export declare function formatPreflightReport(result: PreflightResult): string;
export {};
