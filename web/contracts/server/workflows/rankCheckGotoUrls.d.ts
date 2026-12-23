import { type createDataforseoClient } from "@/server/lib/dataforseo";
/**
 * Replace the run's google.com/goto ranking URLs with the real pages. Each
 * chunk is saved as it resolves, so a failure keeps the chunks already done. A
 * URL that can't be resolved keeps its goto link, which still redirects to the
 * page.
 */
export declare function resolveRunGotoUrls(client: ReturnType<typeof createDataforseoClient>, runId: string): Promise<void>;
