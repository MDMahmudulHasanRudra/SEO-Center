import type { PageAnalysis } from "./types";
/**
 * Analyze an HTML string and extract all SEO-relevant data.
 */
export declare function analyzeHtml(html: string, pageUrl: string, statusCode: number, responseTimeMs: number, redirectUrl?: string | null): PageAnalysis;
