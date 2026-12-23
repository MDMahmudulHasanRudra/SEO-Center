import type { AiReservation, PromptResearchCheck } from "./search";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type AiEngine } from "@/shared/ai-visibility";
interface Market {
    locationCode: number;
    languageCode: string;
}
export declare function cloroLiveAnswers(customer: BillingCustomerContext, market: Market, tasks: {
    engine: AiEngine;
    prompt: string;
}[], retryConcurrency?: (index: number) => boolean, research?: PromptResearchCheck): Promise<PromiseSettledResult<{
    readonly status: "completed";
    readonly answer: import("./aiEvidence").ParsedAiAnswer;
}>[]>;
export declare function postCloroAnswers(customer: BillingCustomerContext, market: Market, { engine, tasks, reservation, }: {
    engine: AiEngine;
    tasks: {
        tag: string;
        prompt: string;
    }[];
    reservation?: AiReservation;
}, onRejected?: (tag: string, upstream: boolean, code?: string) => void): Promise<{
    tasks: ({
        tag: string;
        taskId: string;
        costUsd: number;
    } | {
        tag: string;
        taskId: string;
        costUsd: number;
        confirmedChargesOnly: true;
    })[];
    hold: import("@/server/billing/search").SearchHold | null;
    postedCostUsd?: number;
}>;
export declare function readCloroAnswer(task: {
    taskId: string;
    engine: AiEngine;
    confirmedChargesOnly?: true;
}): Promise<{
    readonly status: "pending";
    readonly message?: undefined;
    readonly upstreamFailure?: undefined;
    readonly providerCode?: undefined;
    readonly result?: undefined;
    readonly costUsd?: undefined;
    readonly legacyQuoteUsd?: undefined;
} | {
    readonly status: "failed";
    readonly kind: "task_failed";
    readonly costUsd: number;
    readonly charged: boolean;
    readonly providerCode: "CONCURRENCY_LIMIT_EXCEEDED" | "INTERNAL_SERVER_ERROR" | "UPSTREAM_ERROR" | "VALIDATION_ERROR" | undefined;
    readonly code: "UPSTREAM_UNAVAILABLE";
    readonly retryable: boolean;
    readonly answer?: undefined;
} | {
    readonly providerCode?: undefined;
    readonly status: "failed";
    readonly kind: "invalid_response";
    readonly costUsd: number;
    readonly charged: boolean;
    readonly code: "INTERNAL_ERROR";
    readonly retryable: false;
    readonly answer?: undefined;
} | {
    readonly providerCode?: undefined;
    readonly kind?: undefined;
    readonly charged?: undefined;
    readonly code?: undefined;
    readonly retryable?: undefined;
    readonly status: "completed";
    readonly answer: import("./aiEvidence").ParsedAiAnswer;
    readonly costUsd: number;
}>;
export {};
