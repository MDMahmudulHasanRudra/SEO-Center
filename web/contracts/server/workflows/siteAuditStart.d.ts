import { type SealedCrawlerAccess } from "@/server/features/audit/services/CrawlerCredentialService";
import type { AuditConfig } from "@/server/lib/audit/types";
/**
 * The audit workflow's first step. Anchors the audit to the site's real
 * origin: a start domain that 301s elsewhere (…net -> …com, apex -> www)
 * would otherwise dead-end after one page at the same-origin crawl boundary.
 */
export declare function resolveAuditStart(input: {
    auditId: string;
    organizationId: string;
    projectId: string;
    startUrl: string;
    config: AuditConfig;
    access?: SealedCrawlerAccess | null;
}): Promise<{
    startUrl: string;
    config: AuditConfig;
    access: SealedCrawlerAccess | null;
}>;
