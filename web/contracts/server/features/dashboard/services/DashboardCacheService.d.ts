import { z } from "zod";
declare function readThrough<T>(input: {
    namespace: string;
    organizationId: string;
    params: Record<string, unknown>;
    schema: z.ZodType<T>;
    maxAgeMs: number;
    load: () => Promise<T>;
    shouldCache?: (value: T) => boolean;
}): Promise<{
    value: T;
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
} | {
    value: T;
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
}>;
declare function gscNamespace(projectId: string, name: string): string;
declare function deleteGscCache(projectId: string): Promise<number>;
export declare const DashboardCacheService: {
    readThrough: typeof readThrough;
    gscNamespace: typeof gscNamespace;
    deleteGscCache: typeof deleteGscCache;
};
export {};
