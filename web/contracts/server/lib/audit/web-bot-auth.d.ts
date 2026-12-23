import { type CrawlerAccess } from "@/shared/crawler-access";
export declare const CRAWL_USER_AGENT = "OpenSEO-Audit/1.0";
/**
 * Headers for one crawler request to `url`. Shopify crawler access already
 * carries its own `Signature*` headers for that store, so ours are only added
 * when no crawler-access credential applies.
 */
export declare function auditRequestHeaders(url: string, access: CrawlerAccess | null | undefined): Promise<Record<string, string>>;
/** The signed public key directory verifiers fetch, or 404 when signing is off. */
export declare function webBotAuthDirectoryResponse(request: Request): Promise<Response>;
