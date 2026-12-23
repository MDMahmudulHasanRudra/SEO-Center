export type LlmResponseModelSlug = "chat_gpt" | "claude" | "gemini" | "perplexity";
/** The model to use for a provider, picked from the live catalog. */
export declare function resolveLatestLlmModelName(slug: LlmResponseModelSlug): Promise<string>;
/** Whether DataForSEO's catalog accepts this model name. Checked before every
 *  paid dispatch because an unknown `model_name` fails as a BILLED task. */
export declare function isKnownLlmModelName(slug: LlmResponseModelSlug, modelName: string): Promise<boolean>;
