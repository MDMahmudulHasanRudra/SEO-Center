import { z } from "zod";
export declare const backlinksOverviewSchema: z.ZodObject<{
    target: z.ZodString;
    displayTarget: z.ZodString;
    scope: z.ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>;
    summary: z.ZodObject<{
        rank: z.ZodNullable<z.ZodNumber>;
        backlinks: z.ZodNullable<z.ZodNumber>;
        referringPages: z.ZodNullable<z.ZodNumber>;
        referringDomains: z.ZodNullable<z.ZodNumber>;
        brokenBacklinks: z.ZodNullable<z.ZodNumber>;
        brokenPages: z.ZodNullable<z.ZodNumber>;
        backlinksSpamScore: z.ZodNullable<z.ZodNumber>;
        targetSpamScore: z.ZodNullable<z.ZodNumber>;
        newBacklinks: z.ZodNullable<z.ZodNumber>;
        lostBacklinks: z.ZodNullable<z.ZodNumber>;
        newReferringDomains: z.ZodNullable<z.ZodNumber>;
        lostReferringDomains: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    trends: z.ZodArray<z.ZodObject<{
        date: z.ZodString;
        backlinks: z.ZodNullable<z.ZodNumber>;
        referringDomains: z.ZodNullable<z.ZodNumber>;
        rank: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>>;
    newLostTrends: z.ZodArray<z.ZodObject<{
        date: z.ZodString;
        newBacklinks: z.ZodNullable<z.ZodNumber>;
        lostBacklinks: z.ZodNullable<z.ZodNumber>;
        newReferringDomains: z.ZodNullable<z.ZodNumber>;
        lostReferringDomains: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>>;
    fetchedAt: z.ZodString;
}, z.core.$strip>;
export type BacklinksOverviewResult = z.infer<typeof backlinksOverviewSchema>;
export declare const backlinksRowsPageResultSchema: z.ZodObject<{
    rows: z.ZodArray<z.ZodObject<{
        domainFrom: z.ZodNullable<z.ZodString>;
        urlFrom: z.ZodNullable<z.ZodString>;
        urlTo: z.ZodNullable<z.ZodString>;
        anchor: z.ZodNullable<z.ZodString>;
        itemType: z.ZodNullable<z.ZodString>;
        isDofollow: z.ZodNullable<z.ZodBoolean>;
        relAttributes: z.ZodArray<z.ZodString>;
        rank: z.ZodNullable<z.ZodNumber>;
        domainFromRank: z.ZodNullable<z.ZodNumber>;
        pageFromRank: z.ZodNullable<z.ZodNumber>;
        spamScore: z.ZodNullable<z.ZodNumber>;
        firstSeen: z.ZodNullable<z.ZodString>;
        lastSeen: z.ZodNullable<z.ZodString>;
        isLost: z.ZodBoolean;
        isBroken: z.ZodBoolean;
        linksCount: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>>;
    totalCount: z.ZodNullable<z.ZodNumber>;
    hasMore: z.ZodBoolean;
    page: z.ZodNumber;
    pageSize: z.ZodNumber;
    fetchedAt: z.ZodString;
}, z.core.$strip>;
export declare const referringDomainsPageResultSchema: z.ZodObject<{
    rows: z.ZodArray<z.ZodObject<{
        domain: z.ZodNullable<z.ZodString>;
        backlinks: z.ZodNullable<z.ZodNumber>;
        referringPages: z.ZodNullable<z.ZodNumber>;
        rank: z.ZodNullable<z.ZodNumber>;
        spamScore: z.ZodNullable<z.ZodNumber>;
        firstSeen: z.ZodNullable<z.ZodString>;
        brokenBacklinks: z.ZodNullable<z.ZodNumber>;
        brokenPages: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>>;
    totalCount: z.ZodNullable<z.ZodNumber>;
    hasMore: z.ZodBoolean;
    page: z.ZodNumber;
    pageSize: z.ZodNumber;
    fetchedAt: z.ZodString;
}, z.core.$strip>;
export declare const topPagesPageResultSchema: z.ZodObject<{
    rows: z.ZodArray<z.ZodObject<{
        page: z.ZodNullable<z.ZodString>;
        backlinks: z.ZodNullable<z.ZodNumber>;
        referringDomains: z.ZodNullable<z.ZodNumber>;
        rank: z.ZodNullable<z.ZodNumber>;
        brokenBacklinks: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>>;
    totalCount: z.ZodNullable<z.ZodNumber>;
    hasMore: z.ZodBoolean;
    page: z.ZodNumber;
    pageSize: z.ZodNumber;
    fetchedAt: z.ZodString;
}, z.core.$strip>;
export type BacklinksRowsPageResult = z.infer<typeof backlinksRowsPageResultSchema>;
export type ReferringDomainsPageResult = z.infer<typeof referringDomainsPageResultSchema>;
export type TopPagesPageResult = z.infer<typeof topPagesPageResultSchema>;
