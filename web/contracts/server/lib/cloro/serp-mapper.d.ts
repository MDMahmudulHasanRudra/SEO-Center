import { z } from "zod";
import type { SerpLiveItem } from "@/server/lib/dataforseo/serp";
export declare const cloroGoogleResultSchema: z.ZodObject<{
    organicResults: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
        position: z.ZodOptional<z.ZodNumber>;
        title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        link: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        redirectLink: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        displayedLink: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        snippet: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    }, z.core.$loose>>>>;
    peopleAlsoAsk: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
        question: z.ZodString;
        snippet: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        link: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        markdown: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        sources: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
            url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        }, z.core.$loose>>>>;
    }, z.core.$loose>>>>;
    ads: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
        blockPosition: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        domain: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        description: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    }, z.core.$loose>>>>;
    localResults: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
        title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        link: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        redirectLink: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        description: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    }, z.core.$loose>>>>;
    topStories: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
        title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        link: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    }, z.core.$loose>>>>;
    aioverview: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        text: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        markdown: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    }, z.core.$loose>>>;
    knowledgeGraph: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        description: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        website: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    }, z.core.$loose>>>;
    videos: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        items: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
            title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            link: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        }, z.core.$loose>>>>;
    }, z.core.$loose>>>;
    shortVideos: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        items: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
            title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            link: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        }, z.core.$loose>>>>;
    }, z.core.$loose>>>;
    inlineImages: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        images: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodUnknown>>>;
    }, z.core.$loose>>>;
    shoppingCards: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodUnknown>>>;
    productResults: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodUnknown>>>;
}, z.core.$loose>;
/**
 * Maps a Cloro Google Search result into OpenSEO's flat SerpLiveItem list.
 * Organic results preserve Google's 1..N `position` order and bottom ads
 * follow organic results; Cloro returns other SERP features as separate
 * top-level blocks without cross-block page coordinates, so non-organic
 * feature placement is grouped rather than interleaved.
 */
export declare function mapCloroGoogleResultToSerpItems(raw: unknown): SerpLiveItem[];
