import type { BacklinksRowsFilters, BacklinksRowsSortField, BacklinksSortOrder, ReferringDomainsFilters, ReferringDomainsSortField, TopPagesFilters, TopPagesSortField } from "@/types/schemas/backlinks";
export declare function buildBacklinksRowsOrderBy(field: BacklinksRowsSortField, order: BacklinksSortOrder): string[];
export declare function buildReferringDomainsOrderBy(field: ReferringDomainsSortField, order: BacklinksSortOrder): string[];
export declare function buildTopPagesOrderBy(field: TopPagesSortField, order: BacklinksSortOrder): string[];
/**
 * Translates the Backlinks tab filters into DataForSEO filter expressions.
 * Include/exclude terms match the source URL (which contains the linking
 * domain): include terms are OR'd (match any), exclude terms AND'd (drop all).
 */
export declare function buildBacklinksRowsApiFilters(filters: BacklinksRowsFilters): unknown[];
export declare function buildReferringDomainsApiFilters(filters: ReferringDomainsFilters): unknown[];
export declare function buildTopPagesApiFilters(filters: TopPagesFilters): unknown[];
