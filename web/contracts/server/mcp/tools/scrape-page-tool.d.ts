import { z } from "zod";
export declare const scrapePageTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly url: z.ZodString;
            readonly query: z.ZodOptional<z.ZodString>;
            readonly maxChars: z.ZodOptional<z.ZodNumber>;
            readonly parser: z.ZodOptional<z.ZodEnum<{
                "app-store": "app-store";
                "app-store-reviews": "app-store-reviews";
                emails: "emails";
                "g2-reviews": "g2-reviews";
                "google-maps": "google-maps";
                "google-maps-reviews": "google-maps-reviews";
                "google-play": "google-play";
                "google-play-reviews": "google-play-reviews";
                "instagram-feed": "instagram-feed";
                "instagram-post": "instagram-post";
                "instagram-profile": "instagram-profile";
                links: "links";
                "phone-numbers": "phone-numbers";
                "reddit-post": "reddit-post";
                "reddit-search": "reddit-search";
                "reddit-subreddit": "reddit-subreddit";
                "reddit-user": "reddit-user";
                "tiktok-comments": "tiktok-comments";
                "tiktok-feed": "tiktok-feed";
                "tiktok-followers": "tiktok-followers";
                "tiktok-following": "tiktok-following";
                "tiktok-profile": "tiktok-profile";
                "tiktok-user-search": "tiktok-user-search";
                "tiktok-video": "tiktok-video";
                "tripadvisor-reviews": "tripadvisor-reviews";
                "yelp-reviews": "yelp-reviews";
                "yelp-search": "yelp-search";
            }>>;
            readonly parserSort: z.ZodOptional<z.ZodEnum<{
                highest: "highest";
                lowest: "lowest";
                newest: "newest";
                oldest: "oldest";
                relevant: "relevant";
            }>>;
            readonly parserLimit: z.ZodOptional<z.ZodNumber>;
            readonly screenshot: z.ZodOptional<z.ZodEnum<{
                fullPage: "fullPage";
                viewport: "viewport";
            }>>;
            readonly viewport: z.ZodOptional<z.ZodObject<{
                width: z.ZodNumber;
                height: z.ZodNumber;
            }, z.core.$strip>>;
            readonly includeHtml: z.ZodOptional<z.ZodBoolean>;
            readonly jsonSchema: z.ZodOptional<z.ZodRecord<z.ZodString, z.ZodUnknown>>;
            readonly jsonInstructions: z.ZodOptional<z.ZodString>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            url: z.ZodString;
            finalUrl: z.ZodString;
            seo: z.ZodNullable<z.ZodObject<{
                title: z.ZodNullable<z.ZodString>;
                metaDescription: z.ZodNullable<z.ZodString>;
                canonical: z.ZodNullable<z.ZodString>;
                robots: z.ZodNullable<z.ZodString>;
                h1: z.ZodArray<z.ZodString>;
                h2: z.ZodArray<z.ZodString>;
                wordCount: z.ZodNumber;
                schemaTypes: z.ZodArray<z.ZodString>;
                internalLinks: z.ZodNumber;
                externalLinks: z.ZodNumber;
                nofollowLinks: z.ZodNumber;
                images: z.ZodNumber;
                imagesMissingAlt: z.ZodNumber;
                hreflang: z.ZodArray<z.ZodString>;
                ogTitle: z.ZodNullable<z.ZodString>;
                ogDescription: z.ZodNullable<z.ZodString>;
            }, z.core.$loose>>;
            content: z.ZodString;
            contentTruncated: z.ZodBoolean;
            parser: z.ZodOptional<z.ZodString>;
            parsed: z.ZodOptional<z.ZodNullable<z.ZodRecord<z.ZodString, z.ZodUnknown>>>;
            extractedJson: z.ZodOptional<z.ZodNullable<z.ZodRecord<z.ZodString, z.ZodUnknown>>>;
            extractedJsonTruncated: z.ZodOptional<z.ZodBoolean>;
            html: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            htmlTruncated: z.ZodOptional<z.ZodBoolean>;
            screenshot: z.ZodOptional<z.ZodObject<{
                captured: z.ZodBoolean;
                mimeType: z.ZodNullable<z.ZodString>;
                bytes: z.ZodNumber;
            }, z.core.$loose>>;
        }, z.core.$loose>;
        annotations: {
            readonly readOnlyHint: false;
            readonly openWorldHint: true;
            readonly destructiveHint: false;
        };
    };
    handler: {
        (args: {
            projectId: string;
            url: string;
            query?: string | undefined;
            maxChars?: number | undefined;
            parser?: "app-store" | "app-store-reviews" | "emails" | "g2-reviews" | "google-maps" | "google-maps-reviews" | "google-play" | "google-play-reviews" | "instagram-feed" | "instagram-post" | "instagram-profile" | "links" | "phone-numbers" | "reddit-post" | "reddit-search" | "reddit-subreddit" | "reddit-user" | "tiktok-comments" | "tiktok-feed" | "tiktok-followers" | "tiktok-following" | "tiktok-profile" | "tiktok-user-search" | "tiktok-video" | "tripadvisor-reviews" | "yelp-reviews" | "yelp-search" | undefined;
            parserSort?: "highest" | "lowest" | "newest" | "oldest" | "relevant" | undefined;
            parserLimit?: number | undefined;
            screenshot?: "fullPage" | "viewport" | undefined;
            viewport?: {
                width: number;
                height: number;
            } | undefined;
            includeHtml?: boolean | undefined;
            jsonSchema?: Record<string, unknown> | undefined;
            jsonInstructions?: string | undefined;
        }, toolContext: import("../context").ToolContext): Promise<{
            [x: string]: unknown;
            _meta?: {
                [x: string]: unknown;
                "io.modelcontextprotocol/serverInfo"?: {
                    version: string;
                    websiteUrl?: string | undefined;
                    description?: string | undefined;
                    icons?: {
                        src: string;
                        mimeType?: string | undefined;
                        sizes?: string[] | undefined;
                        theme?: "dark" | "light" | undefined;
                    }[] | undefined;
                    name: string;
                    title?: string | undefined;
                } | undefined;
            } | undefined;
            content: ({
                type: "text";
                text: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                type: "image";
                data: string;
                mimeType: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                type: "audio";
                data: string;
                mimeType: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                uri: string;
                description?: string | undefined;
                mimeType?: string | undefined;
                size?: number | undefined;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
                icons?: {
                    src: string;
                    mimeType?: string | undefined;
                    sizes?: string[] | undefined;
                    theme?: "dark" | "light" | undefined;
                }[] | undefined;
                name: string;
                title?: string | undefined;
                type: "resource_link";
            } | {
                type: "resource";
                resource: {
                    uri: string;
                    mimeType?: string | undefined;
                    _meta?: {
                        [x: string]: unknown;
                    } | undefined;
                    text: string;
                } | {
                    uri: string;
                    mimeType?: string | undefined;
                    _meta?: {
                        [x: string]: unknown;
                    } | undefined;
                    blob: string;
                };
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            })[];
            structuredContent?: unknown;
            isError?: boolean | undefined;
        } & {
            structuredContent: {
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
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
