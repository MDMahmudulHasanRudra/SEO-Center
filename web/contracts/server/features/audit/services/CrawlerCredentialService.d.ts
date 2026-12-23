import { type ShopifySignatureProblem } from "@/server/features/audit/services/shopifySignature";
import { type CrawlerAccess } from "@/shared/crawler-access";
/**
 * A credential as it exists at rest: in the database and in the audit
 * workflow's persisted params. The signature values are ciphertext until
 * `openCrawlerAccess` decrypts them in memory for a crawl.
 */
export interface SealedCrawlerAccess {
    host: string;
    signatureInput: string;
    signature: string;
    expiresAt: string | null;
}
/**
 * Whether crawler access can be saved and replayed here: the optional
 * CRAWLER_ACCESS_SECRET is set. The crawler-access form asks before it
 * offers to save a signature.
 */
declare function hasEncryptionKey(): Promise<boolean>;
/**
 * What the client is allowed to see. The signature values are bot-protection
 * credentials: they never leave the server, in responses, errors, logs, or
 * analytics properties.
 */
interface CrawlerCredentialSummary {
    id: string;
    projectId: string;
    host: string;
    provider: "shopify";
    createdAt: string;
    expiresAt: string | null;
}
declare function listCrawlerCredentials(organizationId: string): Promise<CrawlerCredentialSummary[]>;
/**
 * A signature Shopify would ignore on this host comes back as a problem to
 * show next to the form, instead of being stored and failing as 429s.
 */
declare function saveCrawlerCredential(input: {
    organizationId: string;
    projectId: string;
    userId: string;
    host: string;
    signatureInput: string;
    signature: string;
}): Promise<{
    credential: CrawlerCredentialSummary;
} | {
    problem: ShopifySignatureProblem;
}>;
declare function deleteCrawlerCredential(input: {
    organizationId: string;
    id: string;
}): Promise<void>;
/**
 * The credential the audit crawler should replay for this host, if any. An
 * expired one is skipped: Shopify rejects it, and the report names the expiry.
 */
declare function resolveCrawlerAccess(organizationId: string, projectId: string, host: string): Promise<{
    id: string;
    sealed: SealedCrawlerAccess;
} | null>;
/** Decrypts in memory only. The result must never be persisted or logged. */
declare function openCrawlerAccess(sealed: SealedCrawlerAccess | null | undefined): Promise<CrawlerAccess | null>;
export declare const CrawlerCredentialService: {
    readonly hasEncryptionKey: typeof hasEncryptionKey;
    readonly listCrawlerCredentials: typeof listCrawlerCredentials;
    readonly saveCrawlerCredential: typeof saveCrawlerCredential;
    readonly deleteCrawlerCredential: typeof deleteCrawlerCredential;
    readonly resolveCrawlerAccess: typeof resolveCrawlerAccess;
    readonly openCrawlerAccess: typeof openCrawlerAccess;
};
export {};
