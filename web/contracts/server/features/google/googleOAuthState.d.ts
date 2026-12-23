import type { GoogleLinkProvider } from "@/shared/google-link";
export declare function getCodeVerifier(input: {
    state: string;
    clientSecret: string;
    provider: GoogleLinkProvider;
}): Promise<string>;
export declare function getCodeChallenge(verifier: string): Promise<string>;
/** Persist a fresh state and return the nonce to send to Google. */
export declare function createState(input: {
    provider: GoogleLinkProvider;
    userId: string;
    callbackPath: string;
}): Promise<string>;
/**
 * Atomically delete and return the state's payload, or null when it is
 * unknown, already used, or expired. Two callbacks racing on one state can
 * only have one winner.
 */
export declare function consumeState(input: {
    state: string | null;
    provider: GoogleLinkProvider;
}): Promise<{
    userId: string;
    callbackPath: string;
} | null>;
