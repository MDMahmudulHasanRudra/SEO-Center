/** What OpenSEO asks about: DataForSEO is reached directly or through treg. */
type OpenSeoProvider = "dataforseo" | "context";
/** A fetch that reaches DataForSEO authenticated, for this deployment. */
export declare function getDataforseoFetch(): Promise<typeof fetch>;
/** A fetch that reaches Context.dev authenticated, or null without a key. */
export declare function getContextFetch(): Promise<typeof fetch | null>;
/** A fetch that reaches cloro.dev authenticated, or null without a key. */
export declare function getCloroFetch(): Promise<typeof fetch | null>;
/** Whether cloro.dev is configured for this deployment. */
export declare function hasCloroAccess(): Promise<boolean>;
/**
 * Whether calls to the provider would go through, without making one. On a
 * gateway, DataForSEO is reachable with its own key or with treg's.
 */
export declare function hasProviderAccess(provider: OpenSeoProvider): Promise<boolean>;
export declare function hasDataforseoAccess(): Promise<boolean>;
export {};
