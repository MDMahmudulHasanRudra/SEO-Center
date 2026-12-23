type SetupCheck = {
    status: "ok" | "warn" | "error";
    detail?: string;
};
type SelfHostSetupStatus = {
    version: string;
    authMode: string;
    checks: Record<string, SetupCheck>;
};
export declare function getSelfHostSetupStatus(options?: {
    skipDatabaseCheck?: boolean;
}): Promise<SelfHostSetupStatus>;
export declare function getSetupIssueSummary(): Promise<string[]>;
export {};
