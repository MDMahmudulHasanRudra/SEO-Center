import type { BillingCustomerContext } from "@/server/billing/subscription";
export declare const SCRAPE_DEFAULT_MAX_CHARS = 8000;
export declare const SCRAPE_MAX_CHARS = 40000;
export declare const SCRAPE_PARSER_MAX_LIMIT = 200;
export declare const PREBUILT_PARSERS: readonly ["google-maps", "google-maps-reviews", "google-play", "google-play-reviews", "app-store", "app-store-reviews", "g2-reviews", "instagram-profile", "instagram-post", "instagram-feed", "tiktok-profile", "tiktok-video", "tiktok-feed", "tiktok-comments", "tiktok-followers", "tiktok-following", "tiktok-user-search", "reddit-post", "reddit-search", "reddit-subreddit", "reddit-user", "yelp-search", "yelp-reviews", "tripadvisor-reviews", "emails", "phone-numbers", "links"];
export type PrebuiltParser = (typeof PREBUILT_PARSERS)[number];
export type ParserSort = "newest" | "oldest" | "relevant" | "highest" | "lowest";
export type ScreenshotArea = "viewport" | "fullPage";
export type ScrapePageInput = {
    url: string;
    query?: string;
    maxChars: number;
    parser?: PrebuiltParser;
    parserSort?: ParserSort;
    parserLimit?: number;
    screenshot?: ScreenshotArea;
    jsonSchema?: Record<string, unknown>;
    jsonInstructions?: string;
    includeHtml?: boolean;
    viewport?: {
        width: number;
        height: number;
    };
};
export declare function scrapePage(customer: BillingCustomerContext, input: ScrapePageInput): Promise<{
    page: {
        url: string;
        finalUrl: string;
        seo: {
            title: string | null;
            metaDescription: string | null;
            canonical: string | null;
            robots: string | null;
            h1: string[];
            h2: string[];
            wordCount: number;
            schemaTypes: string[];
            internalLinks: number;
            externalLinks: number;
            nofollowLinks: number;
            images: number;
            imagesMissingAlt: number;
            hreflang: string[];
            ogTitle: string | null;
            ogDescription: string | null;
        } | null;
        content: string;
        contentTruncated: boolean;
        parser?: "app-store" | "app-store-reviews" | "emails" | "g2-reviews" | "google-maps" | "google-maps-reviews" | "google-play" | "google-play-reviews" | "instagram-feed" | "instagram-post" | "instagram-profile" | "links" | "phone-numbers" | "reddit-post" | "reddit-search" | "reddit-subreddit" | "reddit-user" | "tiktok-comments" | "tiktok-feed" | "tiktok-followers" | "tiktok-following" | "tiktok-profile" | "tiktok-user-search" | "tiktok-video" | "tripadvisor-reviews" | "yelp-reviews" | "yelp-search" | undefined;
        parsed?: Record<string, unknown> | null | undefined;
        html?: string | null | undefined;
        htmlTruncated?: boolean | undefined;
        extractedJson?: Record<string, unknown> | null | undefined;
        extractedJsonTruncated?: boolean | undefined;
        screenshot?: {
            captured: boolean;
            mimeType: string;
            bytes: number;
        } | {
            captured: boolean;
            mimeType: null;
            bytes: number;
        } | undefined;
    };
    screenshotImage: {
        mimeType: string;
        data: string;
        bytes: number;
    } | null;
}>;
