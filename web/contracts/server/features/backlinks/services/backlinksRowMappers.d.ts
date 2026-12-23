import type { BacklinksItem, DomainPageSummaryItem, ReferringDomainItem } from "@/server/lib/dataforseo";
export declare function normalizeHistoryDate(value: string | null | undefined): string | null;
export declare function mapBacklinksRows(rows: BacklinksItem[]): {
    domainFrom: string | null;
    urlFrom: string | null;
    urlTo: string | null;
    anchor: string | null;
    itemType: string | null;
    isDofollow: boolean | null;
    relAttributes: string[];
    rank: number | null;
    domainFromRank: number | null;
    pageFromRank: number | null;
    spamScore: number | null;
    firstSeen: string | null;
    lastSeen: string | null;
    isLost: boolean;
    isBroken: boolean;
    linksCount: number | null;
}[];
export declare function mapReferringDomainsRows(rows: ReferringDomainItem[]): {
    domain: string | null;
    backlinks: number | null;
    referringPages: number | null;
    rank: number | null;
    spamScore: number | null;
    firstSeen: string | null;
    brokenBacklinks: number | null;
    brokenPages: number | null;
}[];
export declare function mapTopPagesRows(rows: DomainPageSummaryItem[]): {
    page: string | null;
    backlinks: number | null;
    referringDomains: number | null;
    rank: number | null;
    brokenBacklinks: number | null;
}[];
export declare function buildPageResult<TRow>(input: {
    page: number;
    pageSize: number;
}, offset: number, data: {
    rows: TRow[];
    totalCount: number | null;
}): {
    rows: TRow[];
    totalCount: number | null;
    hasMore: boolean;
    page: number;
    pageSize: number;
    fetchedAt: string;
};
