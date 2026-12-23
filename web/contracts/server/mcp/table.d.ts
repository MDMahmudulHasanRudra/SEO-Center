export type McpTableColumn<T> = {
    header: string;
    value: (row: T) => unknown;
    /** Override the default cell formatting for this column. */
    format?: (value: unknown) => string;
};
/** Format a single cell. Nullish/empty -> "—"; integers stay exact; other
 *  numbers get 2 decimals; text is collapsed to a single line and its pipes
 *  become "¦" so provider prose ("Best Software | Brand") can't split one cell
 *  across two columns. */
export declare function formatMcpCell(value: unknown): string;
/** Column `format` for a 0-1 ratio rendered as a percentage (GSC/GA4 CTR). */
export declare function percentCell(value: unknown): string;
/** Column `format` for an average SERP position, which is fractional. */
export declare function positionCell(value: unknown): string;
/** Column `format` that truncates long text after normal cell formatting, so
 *  provider prose can't dominate the table (full text stays in
 *  structuredContent). */
export declare function truncatedCell(maxLength: number): (value: unknown) => string;
/** Row budget for each of `sections` tables sharing one response. Each section
 *  keeps 500 characters back for its own header and "more rows" notice plus
 *  its share of the footer, so the last table ends on that notice instead of
 *  being cut mid-row by the response cap. */
export declare function sectionTableBudget(sections: number): number;
/** Render complete table rows up to a target size. Multi-query tools split
 *  this allowance so the first query cannot crowd out every later query.
 *  Headers, notices and a single wide row can exceed this target; mcpResponse
 *  applies the actual combined text cap. */
export declare function formatMcpTable<T>(rows: readonly T[], columns: readonly McpTableColumn<T>[], budget?: number): string;
/** Walk a chain of keys through nested unknown records (provider rows).
 *  Returns undefined if any hop isn't an object. */
export declare function readPath(source: unknown, ...path: string[]): unknown;
