export declare const isNoAnswerError: (error: unknown) => error is Error;
/**
 * Calls Autumn again, backing off, while it gives no answer: `call` throws a
 * 5xx or network error, or returns a result `noAnswer` flags (the SDK fails
 * `check` open instead of throwing). The last call starts at
 * OUTAGE_RETRY_WINDOW_MS; it returns or throws what that call did.
 */
export declare function untilAutumnAnswers<T>(call: () => Promise<T>, noAnswer?: (result: T) => boolean): Promise<T>;
