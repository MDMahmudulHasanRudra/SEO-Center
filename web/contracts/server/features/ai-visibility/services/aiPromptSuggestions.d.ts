import { type BillingCustomerContext } from "@/server/billing/subscription";
import { type GenerateAiPromptsInput } from "@/types/schemas/aiPromptSuggestions";
export declare function generateAiPrompts(input: GenerateAiPromptsInput, customer: BillingCustomerContext): Promise<{
    topic: string;
    prompts: string[];
}>;
