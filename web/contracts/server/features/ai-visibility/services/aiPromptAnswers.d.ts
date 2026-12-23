import { z } from "zod";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type SearchProvider } from "../providers/search";
export declare const RESEARCH_MARKET: {
    readonly locationCode: 2840;
    readonly languageCode: "en";
};
export declare const MAX_QUESTIONS = 20;
export declare const answersSchema: z.ZodArray<z.ZodObject<{
    question: z.ZodString;
    answer: z.ZodString;
    sources: z.ZodArray<z.ZodObject<{
        domain: z.ZodString;
        url: z.ZodString;
        title: z.ZodNullable<z.ZodString>;
    }, z.core.$strip>>;
}, z.core.$strip>>;
export declare function readAnswers(runId: string, count?: number): Promise<{
    total: null;
    reviewed: boolean;
    answers: never[];
    uncited: number;
} | {
    total: number;
    reviewed: boolean;
    uncited: number;
    answers: {
        question: string;
        answer: string;
        sources: {
            domain: string;
            url: string;
            title: string | null;
        }[];
    }[];
}>;
type PromptBatch = {
    provider: SearchProvider;
    serial: boolean;
    runId: string;
    offset: number;
    questions: string[];
    deadline: number;
};
export declare function runPromptBatch(batch: PromptBatch, customer: BillingCustomerContext): Promise<{
    costUsd: number;
}>;
export declare function collectAnswers(questions: string[], customer: BillingCustomerContext, runId: string, deadline: number, provider: SearchProvider): Promise<{
    answers: never[] | {
        question: string;
        answer: string;
        sources: {
            domain: string;
            url: string;
            title: string | null;
        }[];
    }[];
    partial: boolean;
}>;
export {};
