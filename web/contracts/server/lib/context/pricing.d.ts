export declare const contextPricing: {
    /** 1 per 10 results, +1 per 10 with highlights, +1 per result with Markdown. */
    readonly search: (input: {
        numResults: number;
        includeContent: boolean;
    }) => number;
    /** 1 base (includes Markdown, HTML, screenshot, or prebuilt parser), +1 highlights, +4 JSON extraction. */
    readonly scrape: (input: {
        query?: string;
        hasJsonSchema?: boolean;
    }) => number;
    /** 1, or 2 with a search phrase. */
    readonly map: (input: {
        search?: string;
    }) => 1 | 2;
    /** 1 per successful page. */
    readonly crawl: (input: {
        maxPages: number;
    }) => number;
    /** 1 per 10 articles; an empty page is free. */
    readonly news: (input: {
        limit: number;
    }) => number;
    readonly brand: () => number;
    /** 2 per non-empty page in fast mode, 10 in ultra mode; empty pages are free. */
    readonly companySearch: (input: {
        mode: "fast" | "ultra";
    }) => 2 | 10;
    /** 10 per non-empty page in fast or explicit mode, 50 in ultra mode; empty pages are free. */
    readonly peopleSearch: (input: {
        mode: "fast" | "ultra";
    }) => 10 | 50;
    /** 20 per matched candidate; not_found is free. */
    readonly peopleEnrich: () => number;
    readonly styleguide: () => number;
    /** 10 for fast, 100 for ultra. */
    readonly answers: (input: {
        mode: "fast" | "ultra";
    }) => 10 | 100;
};
/** OpenSEO credits for a number of Context credits, at the standard markup. */
export declare function webResearchCredits(contextCredits: number): number;
/** OpenSEO credits for typical calls, quoted in the tool descriptions. */
export declare const WEB_RESEARCH_QUOTES: {
    readonly search: number;
    readonly searchWithContent: number;
    readonly scrape: number;
    readonly scrapeWithQuery: number;
    readonly scrapeWithJson: number;
    readonly scrapeWithQueryAndJson: number;
    readonly map: number;
    readonly mapWithSearch: number;
    readonly crawl10: number;
    readonly news10: number;
    readonly brand: number;
    readonly companySearchFast: number;
    readonly companySearchUltra: number;
    readonly peopleSearchFast: number;
    readonly peopleSearchUltra: number;
    readonly peopleEnrich: number;
    readonly styleguide: number;
    readonly answersFast: number;
    readonly answersUltra: number;
};
