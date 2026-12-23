import { type FilterClause } from "@/server/lib/dataforseo/filters";
import type { ResearchScope, ResearchTarget } from "@/shared/researchScope";
/**
 * Provider-side scope filters for the DataForSEO Labs endpoints. A Labs domain
 * target rolls up the hostname AND all of its subdomains (verified against the
 * live API), so every scope narrower than `subdomains` needs filter conditions:
 *
 * - ranked_keywords rows expose `serp_item.domain` (exact result hostname,
 *   which reports `www.` for www-canonical sites) and `serp_item.relative_url`
 *   (path + query string).
 * - relevant_pages rows only expose `page_address` (absolute URL), so both the
 *   host pin and the path prefix ride on `like` patterns. `regex` is unusable:
 *   the API rejects any pattern containing `/`.
 *
 * Query-string URL variants (`/path?x=y`) are covered for ranked_keywords but
 * not for relevant_pages, where query-string page addresses are rare and each
 * extra pattern costs one of the 8 filter conditions.
 */
export type ScopeFilter = {
    /** Clauses to AND in front of user filters. Empty for subdomains scope. */
    clauses: FilterClause[];
    /** How many of the 8-condition budget the clauses consume. */
    conditionCount: number;
};
/**
 * Leaf conditions in a clause list or joined expression, counting through
 * nested OR/AND groups and skipping "and"/"or" separators.
 * RESEARCH_SCOPE_FILTER_SLOTS mirrors these counts for the client; a test
 * pins the two together.
 */
export declare function countExpressionConditions(clauses: readonly unknown[]): number;
/**
 * Scope filter on an absolute-URL field of the Backlinks API (`url_to` for
 * backlink rows, `url` for domain pages). Only subfolder scope needs filters —
 * the API has no prefix targeting — every other scope rides on the target.
 */
export declare function buildBacklinksScopeFilter(field: "url_to" | "url", target: {
    scope: ResearchScope;
    apiTarget: string;
    path: string;
}): ScopeFilter;
/** ANDs scope clauses in front of an already-joined flat filter expression. */
export declare function prependScopeClauses(scope: ScopeFilter, expression: unknown[]): unknown[];
export declare function buildRankedKeywordsScopeFilter(target: ResearchTarget): ScopeFilter;
export declare function buildRelevantPagesScopeFilter(target: ResearchTarget): ScopeFilter;
