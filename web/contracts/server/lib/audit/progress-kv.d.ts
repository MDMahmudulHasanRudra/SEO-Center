import { z } from "zod";
declare const crawledUrlEntrySchema: z.ZodObject<{
    url: z.ZodString;
    statusCode: z.ZodNumber;
    title: z.ZodString;
    crawledAt: z.ZodNumber;
}, z.core.$strip>;
type CrawledUrlEntry = z.infer<typeof crawledUrlEntrySchema>;
/**
 * Append multiple crawled URL entries in one KV write.
 * New entries are prepended and the list is capped.
 */
declare function pushCrawledUrls(auditId: string, nextEntries: CrawledUrlEntry[]): Promise<void>;
/**
 * Read all crawled URL entries for a running audit.
 * Returns newest-first.
 */
declare function getCrawledUrls(auditId: string): Promise<CrawledUrlEntry[]>;
/**
 * Delete the progress key (called after audit completes).
 */
declare function clear(auditId: string): Promise<void>;
export declare const AuditProgressKV: {
    readonly pushCrawledUrls: typeof pushCrawledUrls;
    readonly getCrawledUrls: typeof getCrawledUrls;
    readonly clear: typeof clear;
};
export {};
