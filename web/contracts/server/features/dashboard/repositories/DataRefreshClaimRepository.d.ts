declare function claim(key: string, organizationId: string): Promise<string>;
declare function finish(key: string, token: string, delayMs: number): Promise<void>;
export declare const DataRefreshClaimRepository: {
    claim: typeof claim;
    finish: typeof finish;
};
export {};
