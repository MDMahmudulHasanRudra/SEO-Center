import type { TrustpilotConfig } from "./client";
/** The Trustpilot API app from env, or null when it isn't configured. Only
 *  hosted production sets these, so self-hosted installs and previews never
 *  call Trustpilot. Takes the lookup as a parameter so code outside the worker can pass
 *  process.env. */
export declare function getTrustpilotConfig(lookup: (name: string) => Promise<string | undefined> | string | undefined): Promise<TrustpilotConfig | null>;
