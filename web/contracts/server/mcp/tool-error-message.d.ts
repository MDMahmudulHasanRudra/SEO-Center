/**
 * Error text an agent sees for a failed tool call. An unknown area also tells
 * the agent how to find a valid one, and a provider outage gets the same
 * note that it is the provider's problem, not the request's.
 */
export declare function toolErrorMessage(error: unknown): string;
