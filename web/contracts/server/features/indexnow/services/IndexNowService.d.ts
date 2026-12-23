interface ProjectScope {
    projectId: string;
    organizationId: string;
}
type IndexNowHostResult = {
    host: string;
    urlCount: number;
    status: "submitted" | "failed";
    message: string;
};
declare function getSetup(scope: ProjectScope): Promise<{
    domain: string | null;
    key: string | null;
}>;
/** The project's key, created on first use. The project needs a website. */
declare function setUp(scope: ProjectScope): Promise<{
    domain: string;
    key: string;
    created: boolean;
}>;
type KeyFileStatus = "found" | "missing" | "wrong_content" | "redirects" | "moved" | "unreachable" | "unknown";
/** Where the key file is hosted, for the bare domain and its www host. */
declare function checkKeyFiles(scope: ProjectScope): Promise<{
    hosts: {
        host: string;
        status: KeyFileStatus;
    }[];
}>;
/**
 * Sends URLs on the project's website to IndexNow, one request per host.
 * URLs off the website are skipped rather than failing the whole call.
 */
declare function submitUrls(scope: ProjectScope, urls: string[]): Promise<{
    key: string;
    keyCreated: boolean;
    hosts: IndexNowHostResult[];
    skipped: string[];
}>;
export declare const IndexNowService: {
    readonly getSetup: typeof getSetup;
    readonly setUp: typeof setUp;
    readonly checkKeyFiles: typeof checkKeyFiles;
    readonly submitUrls: typeof submitUrls;
};
export {};
