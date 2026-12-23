import type { runBatch } from "@/db/runBatch";
/**
 * In-memory SQLite with every production migration applied, so AI visibility
 * services run their real queries, indexes and constraints in tests. Create it
 * inside `vi.hoisted` and serve it from mocked `@/db` and `@/db/runBatch`.
 */
export declare function createAiVisibilityTestDb(): Promise<{
    client: import("@libsql/client").Client;
    db: import("drizzle-orm/libsql").LibSQLDatabase<Record<string, never>> & {
        $client: import("@libsql/client").Client;
    };
    runBatch: typeof runBatch;
    seedProject: () => Promise<void>;
}>;
