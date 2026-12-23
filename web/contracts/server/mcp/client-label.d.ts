/**
 * ChatGPT's calls, from the plugin and from custom connections alike, carry an
 * `openai-mcp/<version>` User-Agent, which resolves to this label.
 */
export declare const CHATGPT_CLIENT_LABEL = "openai-mcp";
/**
 * What a call with no usable User-Agent and no client info is labelled. API-key
 * calls are the realistic case: they reach the same entry point as every other
 * request, carrying whatever (or no) User-Agent the caller sent.
 */
export declare const DEFAULT_CLIENT_LABEL = "API key";
export declare function resolveClientLabel(input: {
    userAgent?: string | null;
    /** The reserved clientInfo envelope key's `title`, when the client sends one. */
    clientTitle?: string | null;
}): string;
