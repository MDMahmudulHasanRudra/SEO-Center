/** Whether more pages exist, given the raw provider row count for this page
 *  (`response.items.length`). */
export declare function computeHasMore(offset: number, fetchedCount: number, totalCount: number | null | undefined, pageSize: number): boolean;
