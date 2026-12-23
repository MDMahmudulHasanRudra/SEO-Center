import { type BillingCustomerContext } from "./subscription";
import type { CreditFeature } from "@/shared/billing-credit-features";
export type ResearchSpend = {
    provider: "openrouter" | "dataforseo" | "context" | "cloro";
    creditFeature: CreditFeature;
    operation: string;
    costUsd: number;
};
/**
 * Runs paid research that by default any positive balance admits, holding some of
 * that balance until it finishes (see holdTaskCredits). Its provider calls
 * finish and bill even if the balance goes negative meanwhile. Self-hosted
 * research has no balance and runs ungated.
 */
export declare function withResearchAdmission<T>(customer: BillingCustomerContext, refusal: string, work: (availableCredits: number | null) => Promise<T>, minimumCredits?: number): Promise<T>;
/** Settle admitted research after it finishes; depletion must never block it. */
export declare function billResearchSpend(customer: BillingCustomerContext, spend: ResearchSpend[]): Promise<void>;
