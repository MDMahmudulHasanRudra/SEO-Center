import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { AiModelApiEngine } from "@/shared/ai-visibility";
import type { AiSearchProvider, Answer } from "./search";
export declare const dataforseo: AiSearchProvider;
export declare function modelSearch(customer: BillingCustomerContext, locationCode: number, modelSlug: AiModelApiEngine): Promise<(userPrompt: string, retryConcurrency: () => boolean) => Promise<Answer>>;
