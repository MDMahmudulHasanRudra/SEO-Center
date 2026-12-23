type Fetcher<Input, Output> = (options: { data: Input }) => Promise<Output>;
type CrawlerCredential = {
    id: string;
    projectId: string;
    host: string;
    provider: "shopify";
    createdAt: string;
    expiresAt: string | null;
};
export declare const listCrawlerCredentials: () => Promise<CrawlerCredential[]>;
export declare const saveCrawlerCredential: Fetcher<{
    projectId: string;
    host: string;
    signatureInput: string;
    signature: string;
}, {
    credential: CrawlerCredential;
} | {
    problem: {
        reason: "wrong_domain";
        host: string;
        signedHost: string;
    } | {
        reason: "invalid";
        host: string;
    };
}>;
export declare const deleteCrawlerCredential: Fetcher<{
    id: string;
}, {
    success: boolean;
}>;
export {};
