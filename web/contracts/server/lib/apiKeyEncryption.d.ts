/** Whether this install can save an API key (BETTER_AUTH_SECRET is set). */
export declare function canStoreApiKeys(): Promise<boolean>;
/** The key encrypted for storage, and its last four characters for display. */
export declare function encryptApiKey(apiKey: string): Promise<{
    encryptedApiKey: string;
    apiKeyHint: string;
}>;
export declare function decryptApiKey(encryptedApiKey: string): Promise<string>;
