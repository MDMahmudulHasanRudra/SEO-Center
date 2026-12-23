/**
 * Building blocks for DataForSEO `filters` expressions, shared by the
 * feature-specific builders (domain keywords, backlinks). A "clause" is one
 * condition tuple like ["field", "ilike", "%term%"] or a nested group.
 */
export type FilterClause = unknown[];
export declare function escapeLikeTerm(term: string): string;
/** Splits a comma/plus separated terms string into trimmed lowercase terms. */
export declare function parseFilterTerms(value: string | undefined): string[];
export declare function collectNumericRange(out: FilterClause[], field: string, min: number | undefined, max: number | undefined): void;
/**
 * One ilike condition per include term, joined with "or" into a single nested
 * group (match-any semantics). Returns the group clause plus how many of the
 * DataForSEO condition budget it consumes.
 */
export declare function buildIncludeOrGroup(field: string, include: string | undefined): {
    clause: FilterClause;
    conditionCount: number;
} | null;
/**
 * DataForSEO accepts up to 8 filter conditions per request. The clients
 * surface the same condition count and disable Apply when over budget, so
 * reaching the cap here indicates a misbehaving client — we throw rather
 * than silently truncate.
 */
export declare function assertFilterConditionBudget(conditionCount: number): void;
export declare function joinClauses(clauses: FilterClause[], operator: "and" | "or"): unknown[];
