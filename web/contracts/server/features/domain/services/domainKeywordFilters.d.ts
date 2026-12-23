import type { ScopeFilter } from "@/server/lib/dataforseo/researchScopeFilters";
import type { DomainKeywordsFilters } from "@/types/schemas/domain";
export type DomainKeywordsSortMode = "rank" | "traffic" | "volume" | "score" | "cpc";
export type DomainKeywordsSortOrder = "asc" | "desc";
export declare function buildOrderBy(sortMode: DomainKeywordsSortMode, sortOrder: DomainKeywordsSortOrder): string[];
/**
 * Each include/exclude term is one ilike clause; numeric ranges add one per
 * bound; the free-text search term adds one OR-group of two (keyword OR url).
 * Scope clauses (research scope narrowing) are ANDed in front and consume
 * part of the same budget. The client surfaces the same condition count and
 * disables Apply when over the DataForSEO budget.
 */
export declare function buildKeywordFilters(filters: DomainKeywordsFilters, searchTerm?: string, scopeFilter?: ScopeFilter): unknown[];
