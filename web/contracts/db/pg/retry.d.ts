import type postgres from "postgres";
type Sql = ReturnType<typeof postgres>;
/**
 * Wrap a postgres.js client so `sql.unsafe` — the single entrypoint
 * drizzle-orm/postgres-js issues queries through — retries transient
 * connection errors. Everything else on the client passes through untouched.
 */
export declare function withQueryRetries(sql: Sql): Sql;
export {};
