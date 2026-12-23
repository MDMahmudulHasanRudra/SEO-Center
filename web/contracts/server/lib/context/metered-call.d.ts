import { z } from "zod";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type ContextRequest, type ContextResponse } from "@/server/lib/context/client";
import { AppError } from "@/server/lib/errors";
export declare const WEB_RESEARCH_ERROR: {
    readonly unavailable: "Web tools are temporarily unavailable. Try again later.";
    readonly busy: "Web research is busy right now. Retry in a few seconds.";
    readonly timeout: "The request timed out before the results loaded. Retry, or narrow the request.";
    readonly invalidUrl: "Pass a public http or https URL, such as https://example.com/page, without a username or password.";
    readonly invalidDomain: "Enter a valid domain like example.com";
    readonly pageNotFound: "The page was not found on that site.";
    readonly domainNotFound: "That domain could not be found.";
    readonly brandNotFound: "No brand profile was found for that domain or name.";
    readonly newsNotFound: "No news was found for that company.";
    readonly searchNotFound: "No results were found.";
    readonly companyNotFound: "No matching companies were found.";
    readonly personNotFound: "No matching person was found.";
    readonly styleguideNotFound: "No styleguide could be extracted for that site.";
    readonly answerNotFound: "No answer could be found for that research task.";
    readonly workEmailRequired: "Pass a work email address; personal or disposable email providers aren't supported.";
    readonly siteBlocked: "The site blocked the request or could not be reached.";
    readonly pdfImagesOnly: "The page is a PDF made only of images, so there is no text to read.";
    readonly unsupportedContent: "That URL is a file type that can't be read. Pass a web page or a PDF.";
    readonly gatewayNotSetUp: "Web research isn't set up on your Every App gateway yet. An owner or admin sets it with pnpm everyapp secret set CONTEXT_API_KEY.";
    readonly notSetUp: "Web research isn't set up on this deployment. Set CONTEXT_API_KEY in the server environment to turn it on.";
};
/**
 * The tool's answer for a Context response that isn't a result. Context's own
 * copy is never shown: it names Context and can link to its upgrade page.
 */
export declare function contextError(response: Pick<ContextResponse, "status" | "json">, path: string, 
/** What wasn't found: a page, a domain, a brand. */
notFound: string): AppError;
/**
 * A web research call, metered on hosted deployments: holds the estimate,
 * calls Context, and settles on the credits Context reports, whether the
 * call succeeded or not. Self-hosted and Every App deployments pay Context
 * directly and are not metered. Resolves with the response JSON.
 */
export declare function meteredContextCall(customer: BillingCustomerContext, request: ContextRequest, estimatedContextCredits: number, notFound: string): Promise<unknown>;
/** Text clipped to `max` characters, with whether anything was cut. */
export declare function clip(text: string, max: number): {
    text: string;
    truncated: boolean;
};
/**
 * The URL Context will fetch on our account. Context does the fetching, but
 * our key must not send it to private, loopback or metadata addresses.
 */
export declare function publicUrl(input: string): string;
export declare function publicDomain(input: string): string;
export declare function hostOf(url: string): string | null;
/**
 * Validates a Context response without leaking raw ZodError details to agents
 * or dropping schema failure paths from server logs.
 */
export declare function parseContextResponse<T extends z.ZodType>(path: string, schema: T, json: unknown): z.infer<T>;
export declare function deadline(ms: number): {
    timeoutMs: number;
    timeoutOpts: {
        milliseconds: number;
        behavior: string;
    };
};
