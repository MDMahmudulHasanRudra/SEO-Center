import { type MapGrantScope } from "@/shared/report-map";
/**
 * One grant per distinct rank grid in the report, empty for none. Each grid
 * gets its own: a report covering several locations would otherwise share one
 * grant sized to all of them, and its zooms would hold every map far out.
 */
export declare function createReportMapGrants(blocks: unknown[]): Promise<string[]>;
/** What a grant covers, or null when it is forged or expired. */
export declare function verifyReportMapGrant(grant: string): Promise<MapGrantScope | null>;
/**
 * Whether a grant covers a web-mercator tile: one of its zooms, in its area or
 * within MARGIN_TILES of it.
 */
export declare function grantCoversTile(tile: {
    z: number;
    x: number;
    y: number;
}, { area, minZoom, maxZoom }: MapGrantScope): boolean;
