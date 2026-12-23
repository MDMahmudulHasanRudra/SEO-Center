import { type EveryAppUser } from "@every-app/sdk/server";
import type { EnsuredUserContext } from "./types";
export declare function resolveEveryAppContext(headers: Headers): Promise<EnsuredUserContext>;
/** The OpenSEO user and workspace for a verified gateway identity. */
export declare function resolveEveryAppUserContext(user: EveryAppUser): Promise<EnsuredUserContext>;
