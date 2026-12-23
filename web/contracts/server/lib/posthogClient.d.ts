import { z } from "zod";
import { type AnalyticsKeyAuth } from "@/server/lib/analyticsKeyRequest";
declare const projectSchema: z.ZodObject<{
    id: z.ZodNumber;
    name: z.ZodString;
}, z.core.$strip>;
export type PosthogProject = z.infer<typeof projectSchema>;
export type PosthogQueryRow = Record<string, unknown>;
export declare function isPosthogCloudHost(host: string): boolean;
/**
 * The origin requests go to: a cloud region as is, or a screened self-hosted
 * origin (see screenSelfHostedOrigin).
 */
export declare function normalizePosthogHost(input: string): Promise<string>;
/**
 * Behind an Every App gateway, the gateway's key works on PostHog Cloud only.
 */
export declare function createPosthogClient(input: {
    host: string;
    auth: AnalyticsKeyAuth;
}): {
    /** Projects the key can read, in the key owner's current organization. */
    listProjects(): Promise<PosthogProject[]>;
    getProject(projectId: string): Promise<{
        id: number;
        name: string;
        timezone: string;
    }>;
    /** Runs one HogQL query and returns its rows keyed by column name. */
    query(projectId: string, hogql: string): Promise<PosthogQueryRow[]>;
};
export {};
