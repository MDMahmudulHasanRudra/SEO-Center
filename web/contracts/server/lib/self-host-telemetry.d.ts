type ClaimedHeartbeat = {
    installId: string;
    installedAt: Date | null;
    lastHeartbeatAt: Date | null;
    lastVersion: string | null;
    mcpToolCallCount: number;
};
type HeartbeatCounts = {
    userCount: number;
    projectCount: number;
    siteAuditCount: number;
    rankTrackingKeywordCount: number;
    savedKeywordCount: number;
    gscConnected: boolean;
};
type HeartbeatProperties = HeartbeatCounts & {
    deployTarget: "cloudflare" | "docker";
    dbBackend: "d1" | "postgres";
    version: string;
    prevVersion?: string;
    firstRun: boolean;
    minutesSinceInstall?: number;
    mcpToolCalls: number;
    setupIssues: string[];
    $process_person_profile: false;
};
export type SelfHostTelemetryDependencies = {
    now: () => Date;
    isNonProductionBuild: () => boolean;
    claimHeartbeat: (now: Date) => Promise<ClaimedHeartbeat | null>;
    collectCounts: () => Promise<HeartbeatCounts>;
    collectSetupIssues: () => Promise<string[]>;
    sendHeartbeat: (installId: string, properties: HeartbeatProperties) => Promise<void>;
    markHeartbeatSent: (currentVersion: string, reportedMcpToolCalls: number) => Promise<void>;
    getDbBackend: () => "d1" | "postgres";
    version: string;
};
type SelfHostTelemetryOptions = {
    dependencies?: Partial<SelfHostTelemetryDependencies>;
    /** Lets unit tests exercise the database CAS as if calls came from separate isolates. */
    skipMemoryThrottle?: boolean;
};
export declare function maybeSendSelfHostHeartbeat(pathname: string, options?: SelfHostTelemetryOptions): Promise<void>;
export declare function incrementSelfHostMcpToolCallCount(): Promise<void>;
export {};
