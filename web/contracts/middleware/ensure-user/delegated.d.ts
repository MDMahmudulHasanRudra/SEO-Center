import type { EnsuredUserContext } from "./types";
export declare function ensureUserRecord(userId: string, userEmail: string): Promise<string>;
export declare function resolveSharedWorkspaceContext(userId: string, userEmail: string): Promise<EnsuredUserContext>;
export declare function resolveLocalNoAuthContext(): Promise<EnsuredUserContext>;
