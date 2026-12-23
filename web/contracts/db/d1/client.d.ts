import * as schema from "./schema";
export declare const d1Db: import("drizzle-orm/d1").DrizzleD1Database<typeof schema> & {
    $client: D1Database;
};
