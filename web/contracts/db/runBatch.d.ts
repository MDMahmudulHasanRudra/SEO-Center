import type { QueryPromise } from "drizzle-orm";
import type { BatchItem } from "drizzle-orm/batch";
import type { db } from "./index";
export type BatchExecutor = typeof db;
export type BatchStatement = BatchItem<"sqlite"> & QueryPromise<unknown>;
export declare const DB_BATCH_SIZE = 100;
/**
 * Run a set of write statements atomically on either backend.
 *
 * - D1: collected statements run via `db.batch([...])` (one atomic, ordered call).
 * - Postgres: statements run sequentially inside `db.transaction(tx => ...)`
 *   (atomic, and in array order to match D1's batch semantics).
 *
 * Return unawaited Drizzle queries built with the supplied `tx` handle.
 */
export declare function runBatch(build: (tx: BatchExecutor) => readonly BatchStatement[]): Promise<void>;
/**
 * Chunk `items` into D1-safe batches and run each chunk atomically via
 * `runBatch`. Shared by repositories that bulk-insert/update (audit pages,
 * rank snapshots, etc.).
 */
export declare function executeInBatches<T>(items: T[], buildStatement: (tx: BatchExecutor, item: T) => BatchStatement): Promise<void>;
/**
 * The standalone Docker edition's legacy import writes prepared D1 SQL rather
 * than Drizzle statements (its raw SQL builder cannot be batched with bound
 * values in 0.45.2). It lives here because every batch goes through this
 * module, which openseo/no-direct-batch enforces.
 */
export declare function runD1ImportBatch(statements: D1PreparedStatement[]): Promise<void>;
