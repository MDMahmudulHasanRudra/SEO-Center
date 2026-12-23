import { d1Db } from "./d1/client";
import { pgDb } from "./pg/client";
export { withPgClient } from "./pg/client";
type SharedDatabase = Pick<typeof d1Db, Exclude<keyof typeof d1Db & keyof typeof pgDb, "$client" | "transaction">>;
export declare const db: SharedDatabase;
