import { AsyncLocalStorage } from "node:async_hooks";
export declare const toolCreditBudget: AsyncLocalStorage<{
    remaining: number;
}>;
