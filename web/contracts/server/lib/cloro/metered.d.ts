import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type SearchHold } from "@/server/billing/search";
import { type PostedRankCheckTask, type RankCheckPostInput, type SerpQuery } from "@/server/lib/dataforseo/serp";
export declare const CLORO_INTERACTIVE_TIMEOUT_MS = 300000;
export type CloroCreditHold = Pick<SearchHold, "hold" | "creditFeature" | "path">;
export declare function fetchCloroLiveSerpsBatch(customer: BillingCustomerContext, queries: SerpQuery[], onBilled?: (costUsd: number) => void): Promise<PromiseSettledResult<({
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
export declare function postCloroRankCheckTasksOnHold(customer: BillingCustomerContext, input: RankCheckPostInput): Promise<{
    tasks: PostedRankCheckTask[];
    hold: CloroCreditHold | null;
}>;
export declare function settleCloroHold(customer: BillingCustomerContext, hold: CloroCreditHold, costs: number[]): Promise<void>;
