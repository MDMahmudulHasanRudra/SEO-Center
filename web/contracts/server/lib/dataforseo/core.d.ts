import { AppError } from "@/server/lib/errors";
import { type DataforseoResponseLike, type DataforseoTaskLike } from "@/server/lib/dataforseo/envelope";
/**
 * Translates a DataForSEO HTTP/task failure into a product-specific AppError
 * (e.g. "billing issue"). Returns null when the failure isn't one this
 * classifier recognises, so the caller can fall back to a generic error. See
 * {@link createDataforseoBillingClassifier}.
 */
export type DataforseoErrorClassifier = (status: number | undefined, details: string, path: string) => AppError | null;
/**
 * A DataForSEO response body as text, inflated first if it is still gzip.
 * The first two bytes decide, not Content-Encoding: runtimes that already
 * decoded the body keep that header, so trusting it would inflate twice.
 */
export declare function readDataforseoText(response: Response): Promise<string>;
type DataforseoRequestOptions = {
    /** Maps a recognised access / billing HTTP failure to a product error. */
    classify?: DataforseoErrorClassifier;
    /**
     * Set 0 for non-idempotent live calls such as Lighthouse. The transport
     * always disables 5xx retries for task_post. Reads retry transient 5xx by default.
     */
    maxServerErrorRetries?: number;
    /** Only individual searches opt in. AI runs supply their own remaining budget. */
    retryLimits?: true | (() => boolean);
    /** The sandbox host validates requests like production at zero cost. */
    baseUrl?: string;
    signal?: AbortSignal;
};
/**
 * POST `tasks` (the standard array-of-task-payloads body) to a DataForSEO
 * endpoint and return the parsed response envelope. The task type parameter is
 * the caller's claim about the payload shape — fields we act on are validated
 * downstream (billing metadata in envelope.ts, items via the section fetchers'
 * Zod schemas). Auth is read per-call from the Worker env.
 */
export declare function dataforseoPost<TTask extends DataforseoTaskLike = DataforseoTaskLike>(path: string, tasks: unknown[], options?: DataforseoRequestOptions): Promise<DataforseoResponseLike<TTask> | null>;
/**
 * POST like {@link dataforseoPost} but return the UN-CONSUMED Response
 * (headers only) — the same auth, retry policy, and HTTP-error ladder apply.
 * For the one endpoint whose body is too big to read eagerly: Lighthouse
 * gates its multi-MB body reads behind a parse lock in the audit worker, and
 * passes its own `signal` so the timeout can be cleared once headers arrive.
 */
export declare function dataforseoPostResponse(path: string, tasks: unknown[], options?: DataforseoRequestOptions & {
    signal?: AbortSignal;
}): Promise<Response>;
/** GET a DataForSEO endpoint (task_get collection, appendix/locations data). */
export declare function dataforseoGet<TTask extends DataforseoTaskLike = DataforseoTaskLike>(path: string, options?: DataforseoRequestOptions): Promise<DataforseoResponseLike<TTask> | null>;
export {};
