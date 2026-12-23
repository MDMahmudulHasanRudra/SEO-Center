import type { RenderUsage } from "@/shared/audit-rendering";
type ScrapedPage = {
    url: string;
    title: string | null;
    text: string;
};
type SiteReadResult = {
    pages: ScrapedPage[];
    /** True when we couldn't read any page (blocked, offline, etc.). */
    blocked: boolean;
};
export declare function readBoundedText(response: Response): Promise<string | null>;
/** Read the homepage and representative pages from its sitemap. */
export declare function readSite(domain: string, maxPages?: number, contextUsage?: RenderUsage): Promise<SiteReadResult>;
export {};
