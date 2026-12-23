import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type CloroCreditHold } from "./cloro/metered";
import { fetchSerpTaskResult, type PostedRankCheckTask, type SerpTaskQuery } from "./dataforseo";
import type { RankCheckPostInput, SerpQuery } from "./dataforseo/serp";
import { type SerpProvider } from "./serp-provider";
type Billed = (costUsd: number) => void;
/** Website research settles all attempts together, including billed task failures. */
export declare function researchSerp(query: SerpQuery, onBilled: (provider: SerpProvider, costUsd: number) => void): Promise<({
    [x: string]: unknown;
    type: string;
    rank_group?: number | null | undefined;
    rank_absolute?: number | null | undefined;
    domain?: string | null | undefined;
    title?: string | null | undefined;
    url?: string | null | undefined;
    description?: string | null | undefined;
    breadcrumb?: string | null | undefined;
    etv?: number | null | undefined;
    estimated_paid_traffic_cost?: number | null | undefined;
    backlinks_info?: {
        [x: string]: unknown;
        referring_domains?: number | null | undefined;
        backlinks?: number | null | undefined;
    } | null | undefined;
    rank_changes?: {
        [x: string]: unknown;
        previous_rank_absolute?: number | null | undefined;
        is_new?: boolean | null | undefined;
        is_up?: boolean | null | undefined;
        is_down?: boolean | null | undefined;
    } | null | undefined;
} & {
    domain?: string | null;
})[]>;
/** Only fresh, eligible queries can run live. Existing receipts always belong to DataForSEO. */
export declare function keywordSerps(customer: BillingCustomerContext, onBilled?: Billed): Promise<{
    post: (queries: SerpTaskQuery[]) => Promise<PromiseSettledResult<string>[]>;
    live: {
        supports: (query: SerpTaskQuery) => boolean;
        fetch: (queries: SerpTaskQuery[]) => Promise<PromiseSettledResult<({
            [x: string]: unknown;
            type: string;
            rank_group?: number | null | undefined;
            rank_absolute?: number | null | undefined;
            domain?: string | null | undefined;
            title?: string | null | undefined;
            url?: string | null | undefined;
            description?: string | null | undefined;
            breadcrumb?: string | null | undefined;
            etv?: number | null | undefined;
            estimated_paid_traffic_cost?: number | null | undefined;
            backlinks_info?: {
                [x: string]: unknown;
                referring_domains?: number | null | undefined;
                backlinks?: number | null | undefined;
            } | null | undefined;
            rank_changes?: {
                [x: string]: unknown;
                previous_rank_absolute?: number | null | undefined;
                is_new?: boolean | null | undefined;
                is_up?: boolean | null | undefined;
                is_down?: boolean | null | undefined;
            } | null | undefined;
        } & {
            domain?: string | null;
        })[]>[]>;
    } | undefined;
    collect: typeof fetchSerpTaskResult;
}>;
export declare function postRankSerps(provider: SerpProvider, customer: BillingCustomerContext, input: RankCheckPostInput): Promise<{
    tasks: PostedRankCheckTask[];
    hold: CloroCreditHold | null;
}>;
export declare function pollRankSerp(task: PostedRankCheckTask, targetDomain: string): Promise<import("./serp-results").RankCheckTaskOutcome>;
export {};
